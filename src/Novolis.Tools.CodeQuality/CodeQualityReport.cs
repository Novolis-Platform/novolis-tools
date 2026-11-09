namespace Novolis.Tools.CodeQuality;

/// <summary>Complete solution report.</summary>
public sealed record CodeQualityReport(
    string SolutionPath,
    DateTimeOffset GeneratedAtUtc,
    int Threshold,
    CodeQualitySummary Summary,
    IReadOnlyList<CodeQualityProjectResult> Projects,
    IReadOnlyList<CodeQualityFinding> TopFindings,
    IReadOnlyList<CodeQualityDiagnostic> Diagnostics);
