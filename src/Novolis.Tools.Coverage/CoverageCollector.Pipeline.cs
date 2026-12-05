using System.Diagnostics;

namespace Novolis.Tools.Coverage;

internal sealed class CoverageCollectOrchestrator
{
  private readonly TextWriter _log;

  internal CoverageCollectOrchestrator(TextWriter log) => _log = log;

  private readonly record struct CollectPaths(string Root, string OutputDir, string RawDir, string ReportDir, string LogsDir);

  private sealed record CollectPreparedRun(
    DateTime StartedUtc,
    string Root,
    string OutputDir,
    double FailBelow,
    int Throttle,
    string? PlatformSlnx,
    IReadOnlyList<CoverageRepo> Repos);

  internal async Task<CoverageCollectResult> CollectInternalAsync(
    CoverageCollectOptions options,
    CancellationToken cancellationToken)
  {
    var prepared = await PrepareCollectRunAsync(options, cancellationToken).ConfigureAwait(false);
    LogCollectHeader(
      prepared.Root,
      prepared.OutputDir,
      prepared.Throttle,
      options.PlatformSlnx,
      prepared.PlatformSlnx,
      prepared.FailBelow,
      prepared.Repos.Count);

    if (options.ListOnly)
      return ListOnlyCollectResult(prepared);

    return await ExecuteCollectRunAsync(options, prepared, cancellationToken).ConfigureAwait(false);
  }

  private async Task<CollectPreparedRun> PrepareCollectRunAsync(
    CoverageCollectOptions options,
    CancellationToken cancellationToken)
  {
    var started = DateTime.UtcNow;
    var root = Path.GetFullPath(options.Root);
    var outputDir = Path.GetFullPath(options.OutputDir);
    var failBelow = options.FailBelow;
    if (options.PlatformSlnx && failBelow == 0)
      failBelow = 95;

    var throttle = options.ThrottleLimit > 0
      ? options.ThrottleLimit
      : Math.Max(1, Environment.ProcessorCount - 1);
    string? platformSlnx = options.PlatformSlnx
      ? CoverageWorkspace.ResolvePlatformSlnx(root, options.PlatformSlnxPath)
      : null;
    var repos = await PrepareReposAsync(options, root, cancellationToken).ConfigureAwait(false);
    return new CollectPreparedRun(started, root, outputDir, failBelow, throttle, platformSlnx, repos);
  }

  private CoverageCollectResult ListOnlyCollectResult(CollectPreparedRun prepared)
  {
    foreach (var r in prepared.Repos)
      _log.WriteLine($"{r.Name}\t{r.TestProjects.Count}\t{r.Solution ?? "(none)"}");

    return new CoverageCollectResult
    {
      OutputDir = prepared.OutputDir,
      HtmlIndexPath = null,
      SummaryMarkdownPath = Path.Combine(prepared.OutputDir, "SUMMARY.md"),
      DurationSeconds = (DateTime.UtcNow - prepared.StartedUtc).TotalSeconds,
      Repos = [],
    };
  }

  private async Task<CoverageCollectResult> ExecuteCollectRunAsync(
    CoverageCollectOptions options,
    CollectPreparedRun prepared,
    CancellationToken cancellationToken)
  {
    var paths = CreateOutputPaths(prepared.OutputDir);
    var resultsByName = await CollectAllReposAsync(
      prepared.Repos, options, paths, prepared.Throttle, cancellationToken).ConfigureAwait(false);
    var repoResults = resultsByName.Values.OrderBy(r => r.Repo, StringComparer.OrdinalIgnoreCase).ToList();
    var allCobertura = PreferPersistedCobertura(
      paths.ReportDir,
      BuildPerRepoReportsAndCobertura(repoResults, paths.ReportDir));
    return await FinalizeCollectRunAsync(
      options,
      prepared,
      paths,
      repoResults,
      allCobertura,
      cancellationToken).ConfigureAwait(false);
  }

  private async Task<(string MdPath, string JsonPath)> WriteCollectSummariesAsync(
    CoverageCollectOptions options,
    CollectPreparedRun prepared,
    double elapsed,
    double? aggLine,
    double? aggBranch,
    IReadOnlyList<CoverageRepoResult> repoResults,
    CancellationToken cancellationToken)
  {
    var mdPath = Path.Combine(prepared.OutputDir, "SUMMARY.md");
    CoverageCollectSummary.WriteSummaryMarkdown(
      mdPath,
      prepared.Root,
      prepared.PlatformSlnx,
      options.PlatformSlnx,
      prepared.Throttle,
      prepared.FailBelow,
      elapsed,
      aggLine,
      aggBranch,
      repoResults);

    var jsonPath = Path.Combine(prepared.OutputDir, "summary.json");
    await File.WriteAllTextAsync(jsonPath, CoverageCollectSummary.BuildSummaryJson(
      options.PlatformSlnx,
      prepared.PlatformSlnx,
      prepared.FailBelow,
      elapsed,
      prepared.Throttle,
      aggLine,
      aggBranch,
      repoResults), cancellationToken).ConfigureAwait(false);
    return (mdPath, jsonPath);
  }

  private async Task<IReadOnlyList<CoverageRepo>> PrepareReposAsync(
    CoverageCollectOptions options,
    string root,
    CancellationToken cancellationToken)
  {
    if (options.PlatformSlnx && options.RegenerateSlnx)
      await CoverageCollectSummary.RegeneratePlatformSlnxAsync(root, cancellationToken).ConfigureAwait(false);

    var excludeFile = string.IsNullOrWhiteSpace(options.ExcludeFile)
      ? CoverageWorkspace.DefaultExcludeFile(root)
      : Path.GetFullPath(options.ExcludeFile);
    var excludes = CoverageWorkspace.ReadExcludes(excludeFile, options.Exclude);
    var includes = CoverageWorkspace.ExpandNames(options.Include);
    var includeSet = includes.Count > 0
      ? new HashSet<string>(includes, StringComparer.OrdinalIgnoreCase)
      : null;

    if (!options.PlatformSlnx)
      return TestHostDiscovery.DiscoverRepos(root, excludes, includeSet);

    var platformSlnx = CoverageWorkspace.ResolvePlatformSlnx(root, options.PlatformSlnxPath);
    return TestHostDiscovery.DiscoverFromPlatformSlnx(root, platformSlnx, excludes, includeSet);
  }

  private void LogCollectHeader(
    string root,
    string outputDir,
    int throttle,
    bool platformSlnx,
    string? platformSlnxPath,
    double failBelow,
    int repoCount)
  {
    _log.WriteLine($"Coverage root: {root}");
    _log.WriteLine($"Output:        {outputDir}");
    _log.WriteLine($"Throttle:      {throttle}");
    _log.WriteLine($"Mode:          {(platformSlnx ? "Platform.slnx ProjectRef" : "NuGet per-repo")}");
    if (platformSlnxPath is not null)
      _log.WriteLine($"Solution:      {platformSlnxPath}");
    _log.WriteLine($"ProjectRef:    {(platformSlnx ? "true" : "false")}");
    _log.WriteLine($"FailBelow:     {failBelow}");
    _log.WriteLine($"Repos:         {repoCount}");
    _log.WriteLine();
  }

  private static CollectPaths CreateOutputPaths(string outputDir)
  {
    Directory.CreateDirectory(outputDir);
    var rawDir = Path.Combine(outputDir, "raw");
    var reportDir = Path.Combine(outputDir, "report");
    var logsDir = Path.Combine(outputDir, "logs");
    Directory.CreateDirectory(rawDir);
    Directory.CreateDirectory(reportDir);
    Directory.CreateDirectory(logsDir);
    foreach (var old in Directory.EnumerateFiles(rawDir, "*.cobertura.xml", SearchOption.AllDirectories))
      File.Delete(old);
    return new CollectPaths(string.Empty, outputDir, rawDir, reportDir, logsDir);
  }

  private async Task<Dictionary<string, CoverageRepoResult>> CollectAllReposAsync(
    IReadOnlyList<CoverageRepo> repos,
    CoverageCollectOptions options,
    CollectPaths paths,
    int throttle,
    CancellationToken cancellationToken)
  {
    static bool IsSerialRepo(CoverageRepo r) =>
      r.Name.Equals("novolis-agent", StringComparison.OrdinalIgnoreCase);

    var parallelRepos = repos.Where(r => !IsSerialRepo(r)).ToList();
    var serialRepos = repos.Where(IsSerialRepo).ToList();
    var resultsByName = new Dictionary<string, CoverageRepoResult>(StringComparer.OrdinalIgnoreCase);
    var projectRef = options.PlatformSlnx ? "true" : "false";

    await Parallel.ForEachAsync(
      parallelRepos,
      new ParallelOptions { MaxDegreeOfParallelism = throttle, CancellationToken = cancellationToken },
      async (repo, ct) =>
      {
        var result = await CoverageRepoCollector.CollectRepoAsync(
          repo,
          options.Configuration,
          options.SkipBuild,
          projectRef,
          Path.Combine(paths.RawDir, repo.Name),
          Path.Combine(paths.LogsDir, repo.Name + ".log"),
          ct).ConfigureAwait(false);
        lock (resultsByName)
          resultsByName[repo.Name] = result;
      }).ConfigureAwait(false);

    foreach (var repo in serialRepos)
    {
      cancellationToken.ThrowIfCancellationRequested();
      _log.WriteLine($"Serial coverage (avoid platform hang): {repo.Name}");
      resultsByName[repo.Name] = await CoverageRepoCollector.CollectRepoAsync(
        repo,
        options.Configuration,
        options.SkipBuild,
        projectRef,
        Path.Combine(paths.RawDir, repo.Name),
        Path.Combine(paths.LogsDir, repo.Name + ".log"),
        cancellationToken).ConfigureAwait(false);
    }

    return resultsByName;
  }

  private static List<string> BuildPerRepoReportsAndCobertura(
    IReadOnlyList<CoverageRepoResult> repoResults,
    string reportDir)
  {
    var allCobertura = new List<string>();
    foreach (var r in repoResults)
    {
      if (r.Status != "ok" || r.CoberturaFiles.Count == 0)
        continue;
      allCobertura.AddRange(r.CoberturaFiles);

      var repoReport = Path.Combine(reportDir, r.Repo);
      Directory.CreateDirectory(repoReport);
      ReportGeneratorInvoker.Generate(
        r.CoberturaFiles,
        repoReport,
        r.Repo,
        reportTypes: "Cobertura;TextSummary",
        assemblyFilters: CoverageWorkspace.RepoAssemblyFilter(r.Repo),
        log: TextWriter.Null);
    }

    return allCobertura;
  }

  private static List<string> PreferPersistedCobertura(string reportDir, List<string> runCobertura)
  {
    if (!Directory.Exists(reportDir))
      return runCobertura;

    var persisted = Directory.EnumerateDirectories(reportDir)
      .Where(d => Path.GetFileName(d).StartsWith("novolis-", StringComparison.OrdinalIgnoreCase))
      .Select(d => Path.Combine(d, "Cobertura.xml"))
      .Where(File.Exists)
      .ToList();
    return persisted.Count > 0 ? persisted : runCobertura;
  }

  private static void EnrichRepoPercents(IList<CoverageRepoResult> repoResults, string reportDir)
  {
    for (var i = 0; i < repoResults.Count; i++)
    {
      if (TryEnrichRepoPercent(repoResults[i], reportDir, out var enriched))
        repoResults[i] = enriched;
    }
  }

  private static bool TryEnrichRepoPercent(
    CoverageRepoResult repo,
    string reportDir,
    out CoverageRepoResult enriched)
  {
    enriched = repo;
    if (repo.Status != "ok" || repo.CoberturaFiles.Count == 0)
      return false;

    var merged = Path.Combine(reportDir, repo.Repo, "Cobertura.xml");
    var path = File.Exists(merged) ? merged : repo.CoberturaFiles[0];
    try
    {
      var sum = CoberturaSummaryParser.Parse(path);
      enriched = new CoverageRepoResult
      {
        Repo = repo.Repo,
        Status = repo.Status,
        Error = repo.Error,
        Seconds = repo.Seconds,
        CoberturaFiles = repo.CoberturaFiles,
        TestsTotal = repo.TestsTotal,
        TestsPassed = repo.TestsPassed,
        TestsFailed = repo.TestsFailed,
        LinePercent = sum.LinePercent,
        BranchPercent = sum.BranchPercent,
        LinesCovered = sum.LinesCovered,
        LinesValid = sum.LinesValid,
      };
      return true;
    }
    catch
    {
      return false;
    }
  }

  private (double? AggLine, double? AggBranch, string? HtmlIndex) MergeAggregateReport(
    IReadOnlyList<string> allCobertura,
    string root,
    string outputDir,
    string reportDir)
  {
    if (allCobertura.Count == 0)
      return (null, null, null);

    RunReportGeneratorMerge(allCobertura, outputDir, reportDir);
    var (aggLine, aggBranch) = ReadAggregatePercents(reportDir);
    var htmlIndex = ResolveHtmlIndex(reportDir);
    CopyRootCoverageLanding(root, reportDir);
    return (aggLine, aggBranch, htmlIndex);
  }

  private void RunReportGeneratorMerge(IReadOnlyList<string> allCobertura, string outputDir, string reportDir)
  {
    _log.WriteLine();
    _log.WriteLine($"Merging {allCobertura.Count} cobertura file(s) with ReportGenerator...");
    var historyDir = Path.Combine(outputDir, "history");
    var exit = ReportGeneratorInvoker.Generate(
      allCobertura,
      reportDir,
      "Novolis coverage",
      historyDir: historyDir,
      log: _log);
    if (exit != 0)
      throw new InvalidOperationException($"reportgenerator failed (exit {exit})");
    _log.WriteLine($"HTML risk hotspots + history chart/badges → {historyDir}");
  }

  private static (double? AggLine, double? AggBranch) ReadAggregatePercents(string reportDir)
  {
    var aggCob = Path.Combine(reportDir, "Cobertura.xml");
    if (!File.Exists(aggCob))
      return (null, null);

    var agg = CoberturaSummaryParser.Parse(aggCob);
    return (agg.LinePercent, agg.BranchPercent);
  }

  private static string? ResolveHtmlIndex(string reportDir)
  {
    var htmlIndex = Path.Combine(reportDir, "index.html");
    return File.Exists(htmlIndex) ? htmlIndex : null;
  }

  private void CopyRootCoverageLanding(string root, string reportDir)
  {
    var summaryHtml = Path.Combine(reportDir, "summary.html");
    if (!File.Exists(summaryHtml))
      return;

    var rootCoverageHtml = Path.Combine(root, "COVERAGE.html");
    File.Copy(summaryHtml, rootCoverageHtml, overwrite: true);
    _log.WriteLine($"Wrote {rootCoverageHtml}");
  }

  private static string? FlattenHtmlReportIfRequested(
    bool flattenHtml,
    string? htmlIndex,
    string outputDir,
    string reportDir)
  {
    if (!flattenHtml || htmlIndex is null)
      return htmlIndex;

    foreach (var entry in Directory.EnumerateFileSystemEntries(reportDir))
    {
      var name = Path.GetFileName(entry);
      if (name is "raw" or "logs")
        continue;
      if (Directory.Exists(entry) && name.StartsWith("novolis-", StringComparison.OrdinalIgnoreCase))
        continue;

      var dest = Path.Combine(outputDir, name);
      if (Directory.Exists(dest))
        Directory.Delete(dest, recursive: true);
      if (File.Exists(dest))
        File.Delete(dest);
      if (Directory.Exists(entry))
        Directory.Move(entry, dest);
      else
        File.Move(entry, dest, overwrite: true);
    }

    var flat = Path.Combine(outputDir, "index.html");
    return File.Exists(flat) ? flat : htmlIndex;
  }

  private void LogRepoTableAndSummary(
    IReadOnlyList<CoverageRepoResult> repoResults,
    string mdPath,
    string jsonPath,
    string? htmlIndex,
    double? aggLine,
    double? aggBranch,
    double elapsed)
  {
    _log.WriteLine();
    _log.WriteLine("=== Coverage by repo ===");
    foreach (var row in repoResults.OrderByDescending(r => r.LinePercent ?? -1))
    {
      var line = row.LinePercent?.ToString("0.0") ?? "—";
      var branch = row.BranchPercent?.ToString("0.0") ?? "—";
      var lines = row.LinesValid > 0 ? $"{row.LinesCovered}/{row.LinesValid}" : "";
      var tests = row.TestsTotal > 0 ? $"{row.TestsPassed}/{row.TestsTotal}" : "";
      _log.WriteLine($"{row.Repo,-24} {row.Status,-6} {line,6} {branch,6} {lines,12} {tests,10} {row.Seconds,7:0.0}");
    }

    _log.WriteLine();
    _log.WriteLine($"Summary:  {mdPath}");
    _log.WriteLine($"JSON:     {jsonPath}");
    if (htmlIndex is not null)
      _log.WriteLine($"HTML:     {htmlIndex}");
    if (aggLine is not null)
      _log.WriteLine($"Aggregate line coverage: {aggLine:0.0}%  branch: {aggBranch:0.0}%");
    _log.WriteLine($"Elapsed: {elapsed:0.0}s");
  }

  private static (bool GateFailed, string? GateMessage) EvaluateCoverageGate(double failBelow, double? aggLine, double? aggBranch)
  {
    if (failBelow <= 0 || aggLine is null)
      return (false, null);

    var summary = new CoberturaSummary
    {
      LinePercent = aggLine.Value,
      BranchPercent = aggBranch ?? 100,
      LinesCovered = 0,
      LinesValid = 0,
      BranchesCovered = 0,
      BranchesValid = aggBranch is null ? 0 : 1,
    };
    return CoverageGate.Evaluate(summary, failBelow);
  }

  private void LogFailedRepos(IReadOnlyList<CoverageRepoResult> repoResults)
  {
    var failed = repoResults.Where(r => r.Status == "fail").ToList();
    if (failed.Count == 0)
      return;

    _log.WriteLine();
    _log.WriteLine($"FAILED repos ({failed.Count}):");
    foreach (var f in failed)
      _log.WriteLine($"  - {f.Repo}: {f.Error}");
  }

  private static void OpenReportIfRequested(bool openReport, string? htmlIndex)
  {
    if (!openReport || htmlIndex is null || !OperatingSystem.IsWindows())
      return;

    Process.Start(new ProcessStartInfo
    {
      FileName = htmlIndex,
      UseShellExecute = true,
    });
  }

  private async Task<CoverageCollectResult> FinalizeCollectRunAsync(
    CoverageCollectOptions options,
    CollectPreparedRun prepared,
    CollectPaths paths,
    List<CoverageRepoResult> repoResults,
    IReadOnlyList<string> allCobertura,
    CancellationToken cancellationToken)
  {
    EnrichRepoPercents(repoResults, paths.ReportDir);

    var (aggLine, aggBranch, htmlIndex) = MergeAggregateReport(
      allCobertura, prepared.Root, prepared.OutputDir, paths.ReportDir);
    htmlIndex = FlattenHtmlReportIfRequested(options.FlattenHtml, htmlIndex, prepared.OutputDir, paths.ReportDir);

    var elapsed = (DateTime.UtcNow - prepared.StartedUtc).TotalSeconds;
    var (mdPath, jsonPath) = await WriteCollectSummariesAsync(
      options,
      prepared,
      elapsed,
      aggLine,
      aggBranch,
      repoResults,
      cancellationToken).ConfigureAwait(false);

    LogRepoTableAndSummary(repoResults, mdPath, jsonPath, htmlIndex, aggLine, aggBranch, elapsed);
    var (gateFailed, gateMessage) = EvaluateCoverageGate(prepared.FailBelow, aggLine, aggBranch);
    if (gateFailed && gateMessage is not null)
      _log.WriteLine(gateMessage);
    LogFailedRepos(repoResults);
    OpenReportIfRequested(options.OpenReport, htmlIndex);

    return new CoverageCollectResult
    {
      OutputDir = prepared.OutputDir,
      HtmlIndexPath = htmlIndex,
      SummaryMarkdownPath = mdPath,
      AggregateLinePercent = aggLine,
      AggregateBranchPercent = aggBranch,
      DurationSeconds = elapsed,
      Repos = repoResults,
      GateFailed = gateFailed,
      GateMessage = gateMessage,
    };
  }
}