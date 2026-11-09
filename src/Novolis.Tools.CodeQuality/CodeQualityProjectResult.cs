namespace Novolis.Tools.CodeQuality;

/// <summary>Per-project rollup.</summary>
public sealed record CodeQualityProjectResult(
    string ProjectName,
    string ProjectPath,
    int MethodsScored,
    int FindingsAtOrAboveThreshold,
    double AverageScore,
    int MaxScore,
    IReadOnlyList<CodeQualityFinding> Findings,
    IReadOnlyList<CodeQualityDiagnostic> Diagnostics);
