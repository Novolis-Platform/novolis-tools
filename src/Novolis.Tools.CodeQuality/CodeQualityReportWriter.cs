using System.Text;
using System.Text.Json;

namespace Novolis.Tools.CodeQuality;

/// <summary>Formats <see cref="CodeQualityReport"/> as JSON or Markdown.</summary>
public static class CodeQualityReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    /// <summary>Serialize the full report as indented JSON.</summary>
    public static string ToJson(CodeQualityReport report) =>
        JsonSerializer.Serialize(report, JsonOptions);

    /// <summary>Render a human-readable Markdown report.</summary>
    public static string ToMarkdown(CodeQualityReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Novolis code-quality report");
        sb.AppendLine();
        sb.AppendLine($"- Solution: `{report.SolutionPath}`");
        sb.AppendLine($"- Generated (UTC): {report.GeneratedAtUtc:O}");
        sb.AppendLine($"- Threshold: {report.Threshold}");
        sb.AppendLine();
        sb.AppendLine("## Summary");
        sb.AppendLine();
        sb.AppendLine($"| Metric | Value |");
        sb.AppendLine($"| --- | ---: |");
        sb.AppendLine($"| Projects scanned | {report.Summary.ProjectsScanned} |");
        sb.AppendLine($"| Projects with errors | {report.Summary.ProjectsFailed} |");
        sb.AppendLine($"| Members scored | {report.Summary.MethodsScored} |");
        sb.AppendLine($"| At/above threshold | {report.Summary.FindingsAtOrAboveThreshold} |");
        sb.AppendLine($"| Average score | {report.Summary.AverageScore.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} |");
        sb.AppendLine($"| Max score | {report.Summary.MaxScore} |");
        sb.AppendLine();
        sb.AppendLine("### Score buckets");
        sb.AppendLine();
        sb.AppendLine("| Bucket | Count |");
        sb.AppendLine("| --- | ---: |");
        foreach (var pair in report.Summary.ScoreBuckets)
            sb.AppendLine($"| {pair.Key} | {pair.Value} |");

        sb.AppendLine();
        sb.AppendLine($"## Top {report.TopFindings.Count} findings");
        sb.AppendLine();
        if (report.TopFindings.Count == 0)
        {
            sb.AppendLine("_No scored members._");
        }
        else
        {
            sb.AppendLine("| Score | Project | Member | Location | Primary causes |");
            sb.AppendLine("| ---: | --- | --- | --- | --- |");
            foreach (var finding in report.TopFindings)
            {
                var location = string.IsNullOrWhiteSpace(finding.FilePath)
                    ? "-"
                    : $"{Path.GetFileName(finding.FilePath)}:{finding.Line}";
                sb.AppendLine(
                    $"| {finding.Score} | `{Escape(finding.ProjectName)}` | `{Escape(finding.MemberName)}` | `{Escape(location)}` | {Escape(finding.PrimaryCauses)} |");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## Projects by max score");
        sb.AppendLine();
        sb.AppendLine("| Max | Findings ≥ threshold | Members | Average | Project |");
        sb.AppendLine("| ---: | ---: | ---: | ---: | --- |");
        foreach (var project in report.Projects.Where(project => project.MethodsScored > 0).Take(40))
        {
            sb.AppendLine(
                $"| {project.MaxScore} | {project.FindingsAtOrAboveThreshold} | {project.MethodsScored} | {project.AverageScore.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} | `{Escape(project.ProjectName)}` |");
        }

        var errors = report.Diagnostics
            .Where(diagnostic => string.Equals(diagnostic.Severity, "error", StringComparison.OrdinalIgnoreCase))
            .Take(30)
            .ToArray();
        if (errors.Length > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Scan errors (sample)");
            sb.AppendLine();
            foreach (var error in errors)
                sb.AppendLine($"- `{error.Code}` {error.Message} ({error.Path})");
        }

        sb.AppendLine();
        sb.AppendLine("_Heuristic: Novolis.Analyzers.ReadabilityComplexity (NOV2301). Not cyclomatic complexity._");
        return sb.ToString();
    }

    private static string Escape(string value) =>
        value.Replace("|", "\\|", StringComparison.Ordinal).Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
}
