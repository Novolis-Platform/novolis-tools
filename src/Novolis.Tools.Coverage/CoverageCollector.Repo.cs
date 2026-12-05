using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace Novolis.Tools.Coverage;

internal static class CoverageRepoCollector
{
  internal static async Task<CoverageRepoResult> CollectRepoAsync(
    CoverageRepo repo,
    string configuration,
    bool skipBuild,
    string projectRef,
    string repoRawDir,
    string logPath,
    CancellationToken cancellationToken)
  {
    Directory.CreateDirectory(repoRawDir);
    var log = new StringBuilder();
    var sw = Stopwatch.StartNew();
    var cobertura = new List<string>();
    var counters = new CoverageTestCounters();

    try
    {
      await BuildRepoTestsIfNeededAsync(repo, configuration, skipBuild, projectRef, log, cancellationToken)
        .ConfigureAwait(false);
      await RunRepoCoverageTestsAsync(
        repo, configuration, skipBuild, projectRef, repoRawDir, log, cobertura, counters, cancellationToken)
        .ConfigureAwait(false);

      if (cobertura.Count == 0)
        throw new InvalidOperationException("no cobertura files produced");

      await File.WriteAllTextAsync(logPath, log.ToString(), cancellationToken).ConfigureAwait(false);
      return OkRepoResult(repo, sw, cobertura, counters);
    }
    catch (Exception ex)
    {
      log.AppendLine($"[{DateTime.Now:HH:mm:ss}] ERROR: {ex.Message}");
      await File.WriteAllTextAsync(logPath, log.ToString(), cancellationToken).ConfigureAwait(false);
      return FailRepoResult(repo, sw, cobertura, counters, ex.Message);
    }
  }

  private static CoverageRepoResult OkRepoResult(
    CoverageRepo repo,
    Stopwatch sw,
    List<string> cobertura,
    CoverageTestCounters counters) =>
    new()
    {
      Repo = repo.Name,
      Status = "ok",
      Seconds = Math.Round(sw.Elapsed.TotalSeconds, 1),
      CoberturaFiles = cobertura,
      TestsTotal = counters.TestsTotal,
      TestsPassed = counters.TestsPassed,
      TestsFailed = counters.TestsFailed,
    };

  private static CoverageRepoResult FailRepoResult(
    CoverageRepo repo,
    Stopwatch sw,
    List<string> cobertura,
    CoverageTestCounters counters,
    string error) =>
    new()
    {
      Repo = repo.Name,
      Status = "fail",
      Error = error,
      Seconds = Math.Round(sw.Elapsed.TotalSeconds, 1),
      CoberturaFiles = cobertura,
      TestsTotal = counters.TestsTotal,
      TestsPassed = counters.TestsPassed,
      TestsFailed = counters.TestsFailed,
    };

  private static async Task BuildRepoTestsIfNeededAsync(
    CoverageRepo repo,
    string configuration,
    bool skipBuild,
    string projectRef,
    StringBuilder log,
    CancellationToken cancellationToken)
  {
    if (skipBuild)
      return;

    foreach (var proj in repo.TestProjects)
    {
      log.AppendLine($"[{DateTime.Now:HH:mm:ss}] build {Path.GetFileNameWithoutExtension(proj)}");
      var (exit, output) = await CoverageCollectSummary.RunDotnetAsync(
        ["build", proj, "-c", configuration, "--nologo", $"-p:NovolisUseProjectReferences={projectRef}"],
        repo.Path,
        cancellationToken).ConfigureAwait(false);
      log.AppendLine(output);
      if (exit != 0)
        throw new InvalidOperationException($"build failed for {Path.GetFileNameWithoutExtension(proj)} (exit {exit})");
    }
  }

  private static async Task RunRepoCoverageTestsAsync(
    CoverageRepo repo,
    string configuration,
    bool skipBuild,
    string projectRef,
    string repoRawDir,
    StringBuilder log,
    List<string> cobertura,
    CoverageTestCounters counters,
    CancellationToken cancellationToken)
  {
    var index = 0;
    foreach (var proj in repo.TestProjects)
    {
      index++;
      var leaf = Path.GetFileNameWithoutExtension(proj);
      var outFile = Path.Combine(repoRawDir, $"{index:D2}-{leaf}.cobertura.xml");
      log.AppendLine($"[{DateTime.Now:HH:mm:ss}] test+coverage {leaf}");

      var args = BuildTestCoverageArgs(proj, configuration, skipBuild, projectRef, outFile);
      var (exit, output) = await CoverageCollectSummary.RunDotnetAsync(args, repo.Path, cancellationToken).ConfigureAwait(false);
      log.AppendLine(output);
      counters.AccumulateFromOutput(output);

      if (exit != 0)
        throw new InvalidOperationException($"dotnet test failed for {leaf} (exit {exit})");

      TryRegisterCoberturaOutput(log, leaf, outFile, cobertura);
    }
  }

  private static List<string> BuildTestCoverageArgs(
    string proj,
    string configuration,
    bool skipBuild,
    string projectRef,
    string outFile)
  {
    var args = new List<string>
    {
      "test",
      "--project", proj,
      "-c", configuration,
      $"-p:NovolisUseProjectReferences={projectRef}",
    };
    if (skipBuild)
      args.Add("--no-build");
    args.Add("--");
    args.Add("--coverage");
    args.Add("--coverage-output-format");
    args.Add("cobertura");
    args.Add("--coverage-output");
    args.Add(outFile);
    return args;
  }

  private static void TryRegisterCoberturaOutput(StringBuilder log, string leaf, string outFile, List<string> cobertura)
  {
    if (File.Exists(outFile))
    {
      cobertura.Add(outFile);
      return;
    }

    var alt = outFile.Replace(".cobertura.xml", "", StringComparison.Ordinal);
    if (File.Exists(alt))
    {
      File.Move(alt, outFile, overwrite: true);
      cobertura.Add(outFile);
      return;
    }

    log.AppendLine($"[{DateTime.Now:HH:mm:ss}] WARN: coverage file missing for {leaf}");
  }

  private sealed class CoverageTestCounters
  {
    private static readonly Regex TotalRe = new(@"total:\s*(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex SucceededRe = new(@"succeeded:\s*(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex FailedRe = new(@"failed:\s*(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public int TestsTotal { get; private set; }
    public int TestsPassed { get; private set; }
    public int TestsFailed { get; private set; }

    public void AccumulateFromOutput(string output)
    {
      var tm = TotalRe.Match(output);
      if (tm.Success)
        TestsTotal += int.Parse(tm.Groups[1].Value);
      var sm = SucceededRe.Match(output);
      if (sm.Success)
        TestsPassed += int.Parse(sm.Groups[1].Value);
      var fm = FailedRe.Match(output);
      if (fm.Success)
        TestsFailed += int.Parse(fm.Groups[1].Value);
    }
  }
}