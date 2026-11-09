namespace Novolis.Tools.CodeQuality;

/// <summary>One scored executable member.</summary>
public sealed record CodeQualityFinding(
    string ProjectName,
    string ProjectPath,
    string MemberName,
    string FilePath,
    int Line,
    int Score,
    string Breakdown,
    string PrimaryCauses,
    bool AtOrAboveThreshold);
