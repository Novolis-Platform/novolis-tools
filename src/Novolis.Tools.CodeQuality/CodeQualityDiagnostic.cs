namespace Novolis.Tools.CodeQuality;

/// <summary>Workspace / evaluation diagnostic captured during the scan.</summary>
public sealed record CodeQualityDiagnostic(
    string Code,
    string Message,
    string Severity,
    string? Path);
