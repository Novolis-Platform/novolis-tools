using System.Diagnostics;
using System.Text;

namespace Novolis.Tools.Coverage;

internal static class CoverageCollectSummary
{
  internal static Task RegeneratePlatformSlnxAsync(string root, CancellationToken ct)
  {
    ct.ThrowIfCancellationRequested();
    Novolis.Workspaces.DotNet.Slnx.PlatformSlnxGenerator.Generate(root);
    return Task.CompletedTask;
  }

  internal static async Task<(int ExitCode, string Output)> RunDotnetAsync(
    IReadOnlyList<string> args,
    string workingDirectory,
    CancellationToken cancellationToken)
  {
    var psi = new ProcessStartInfo
    {
      FileName = "dotnet",
      WorkingDirectory = workingDirectory,
      RedirectStandardOutput = true,
      RedirectStandardError = true,
      UseShellExecute = false,
      CreateNoWindow = true,
    };
    foreach (var a in args)
      psi.ArgumentList.Add(a);

    using var p = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start dotnet");
    var stdout = await p.StandardOutput.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
    var stderr = await p.StandardError.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
    await p.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
    return (p.ExitCode, stdout + stderr);
  }

  internal static void WriteSummaryMarkdown(
    string path,
    string root,
    string? platformSlnx,
    bool platformMode,
    int throttle,
    double failBelow,
    double elapsed,
    double? aggLine,
    double? aggBranch,
    IReadOnlyList<CoverageRepoResult> repos)
  {
    var sb = new StringBuilder();
    sb.AppendLine("# Novolis coverage report");
    sb.AppendLine();
    sb.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
    var mode = platformMode ? "Platform.slnx ProjectRef" : "NuGet per-repo";
    sb.AppendLine($"Duration: {elapsed:0.0}s  |  Repos: {repos.Count}  |  Throttle: {throttle}  |  Mode: {mode}");
    if (platformSlnx is not null)
      sb.AppendLine($"Solution: {platformSlnx}");
    if (aggLine is not null)
      sb.AppendLine($"**Aggregate line: {aggLine:0.0}%**  |  **branch: {aggBranch:0.0}%**");
    sb.AppendLine();
    sb.AppendLine("| Repo | Status | Line % | Branch % | Lines | Tests | Seconds |");
    sb.AppendLine("|------|--------|--------|----------|-------|-------|---------|");
    foreach (var row in repos.OrderBy(r => r.Repo, StringComparer.OrdinalIgnoreCase))
    {
      var line = row.LinePercent?.ToString("0.0") ?? "—";
      var branch = row.BranchPercent?.ToString("0.0") ?? "—";
      var lines = row.LinesValid > 0 ? $"{row.LinesCovered}/{row.LinesValid}" : "";
      var tests = row.TestsTotal > 0 ? $"{row.TestsPassed}/{row.TestsTotal}" : "";
      sb.AppendLine($"| {row.Repo} | {row.Status} | {line} | {branch} | {lines} | {tests} | {row.Seconds:0.0} |");
    }

    var failed = repos.Where(r => r.Status == "fail").ToList();
    if (failed.Count > 0)
    {
      sb.AppendLine();
      sb.AppendLine("## Failures");
      foreach (var f in failed)
        sb.AppendLine($"- **{f.Repo}**: {f.Error} (log: `logs/{f.Repo}.log`)");
    }

    sb.AppendLine();
    sb.AppendLine("HTML report: [report/index.html](report/index.html)");
    _ = root;
    _ = failBelow;
    File.WriteAllText(path, sb.ToString());
  }

  internal static string BuildSummaryJson(
    bool platformMode,
    string? platformSlnx,
    double failBelow,
    double elapsed,
    int throttle,
    double? aggLine,
    double? aggBranch,
    IReadOnlyList<CoverageRepoResult> repos)
  {
    static string Esc(string? s) =>
      (s ?? "").Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);

    var sb = new StringBuilder();
    sb.Append('{');
    sb.Append($"\"generatedUtc\":\"{DateTime.UtcNow:o}\",");
    sb.Append($"\"durationSeconds\":{elapsed.ToString(System.Globalization.CultureInfo.InvariantCulture)},");
    sb.Append($"\"throttleLimit\":{throttle},");
    sb.Append($"\"mode\":\"{(platformMode ? "Platform.slnx ProjectRef" : "NuGet per-repo")}\",");
    sb.Append($"\"platformSlnx\":\"{Esc(platformSlnx)}\",");
    sb.Append($"\"failBelow\":{failBelow.ToString(System.Globalization.CultureInfo.InvariantCulture)},");
    sb.Append($"\"aggregateLine\":{(aggLine?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "null")},");
    sb.Append($"\"aggregateBranch\":{(aggBranch?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "null")},");
    sb.Append("\"repos\":[");
    for (var i = 0; i < repos.Count; i++)
    {
      var r = repos[i];
      if (i > 0)
        sb.Append(',');
      sb.Append('{');
      sb.Append($"\"repo\":\"{Esc(r.Repo)}\",\"status\":\"{Esc(r.Status)}\",");
      sb.Append($"\"linePercent\":{(r.LinePercent?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "null")},");
      sb.Append($"\"branchPercent\":{(r.BranchPercent?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "null")},");
      sb.Append($"\"seconds\":{r.Seconds.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
      sb.Append('}');
    }

    sb.Append("]}");
    return sb.ToString();
  }
}