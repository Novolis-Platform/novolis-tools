namespace Novolis.Tools.CodeQuality;

/// <summary>Aggregate histogram and totals.</summary>
public sealed record CodeQualitySummary(
    int ProjectsScanned,
    int ProjectsFailed,
    int MethodsScored,
    int FindingsAtOrAboveThreshold,
    double AverageScore,
    int MaxScore,
    IReadOnlyDictionary<string, int> ScoreBuckets);
