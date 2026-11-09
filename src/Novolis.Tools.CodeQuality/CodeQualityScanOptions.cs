using Novolis.Analyzers.ReadabilityComplexity;

namespace Novolis.Tools.CodeQuality;

/// <summary>Options for a solution-wide readability-complexity scan.</summary>
public sealed record CodeQualityScanOptions(
    string Configuration = "Debug",
    string Platform = "AnyCPU",
    string? TargetFramework = null,
    int Threshold = ReadabilityComplexityMeter.DefaultThreshold,
    int Top = 50,
    int MaxDegreeOfParallelism = 4,
    bool IncludeTests = false,
    bool IncludeGenerated = false,
    string? ProjectFilter = null,
    int? MaxProjects = null);
