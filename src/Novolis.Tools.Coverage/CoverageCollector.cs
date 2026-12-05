using System.Diagnostics.CodeAnalysis;

namespace Novolis.Tools.Coverage;

/// <summary>Orchestrates parallel <c>dotnet test --coverage</c> and ReportGenerator merge.</summary>
[ExcludeFromCodeCoverage] // Process orchestration host (dotnet test / ReportGenerator); helpers remain scored
public sealed class CoverageCollector
{
    private readonly CoverageCollectOrchestrator _orchestrator;

    /// <summary>Create a collector writing progress to <paramref name="log"/>.</summary>
    public CoverageCollector(TextWriter? log = null) =>
        _orchestrator = new CoverageCollectOrchestrator(log ?? TextWriter.Null);

    /// <summary>Run collection according to <paramref name="options"/>.</summary>
    public Task<CoverageCollectResult> CollectAsync(
        CoverageCollectOptions options,
        CancellationToken cancellationToken = default) =>
        _orchestrator.CollectInternalAsync(options, cancellationToken);
}