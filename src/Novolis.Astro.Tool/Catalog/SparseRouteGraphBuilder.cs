using Novolis.Astro.Abstractions;
using Novolis.Astro.Catalog;
using Novolis.Astro.Routing;

namespace Novolis.Astro.Tool.Catalog;

/// <summary>
/// Spatially indexed route graph builder for large generated catalogs.
/// </summary>
/// <remarks>
/// The library's reference graph builder is intentionally simple and quadratic.
/// This tool uses cubic cells so a 150/250/500 pc pack can be explored without
/// comparing every star with every other star.
/// </remarks>
public static class SparseRouteGraphBuilder
{
    /// <summary>Builds a bidirectional graph using a cell index.</summary>
    public static RouteGraph Build(
        IReadOnlyList<StarSystem> systems,
        double maxRangeLy,
        IHopCostModel costModel)
    {
        ArgumentNullException.ThrowIfNull(systems);
        ArgumentNullException.ThrowIfNull(costModel);
        if (!double.IsFinite(maxRangeLy) || maxRangeLy <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxRangeLy));

        var cells = new Dictionary<Cell, List<int>>();
        for (var i = 0; i < systems.Count; i++)
        {
            var cell = CellFor(systems[i].Coords, maxRangeLy);
            if (!cells.TryGetValue(cell, out var contents))
            {
                contents = [];
                cells[cell] = contents;
            }
            contents.Add(i);
        }

        var adjacency = systems.ToDictionary(
            system => system.Id.Value,
            _ => new List<RouteEdge>(),
            StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < systems.Count; i++)
        {
            var current = systems[i];
            var cell = CellFor(current.Coords, maxRangeLy);
            for (var dx = -1; dx <= 1; dx++)
            for (var dy = -1; dy <= 1; dy++)
            for (var dz = -1; dz <= 1; dz++)
            {
                if (!cells.TryGetValue(new Cell(cell.X + dx, cell.Y + dy, cell.Z + dz), out var candidates))
                    continue;

                foreach (var j in candidates)
                {
                    if (j <= i)
                        continue;
                    var other = systems[j];
                    var distance = StarCoords.Distance(current.Coords, other.Coords);
                    if (distance <= 0 || distance > maxRangeLy)
                        continue;
                    var evaluation = costModel.Evaluate(current.Id, other.Id, distance);
                    if (!evaluation.Feasible)
                        continue;

                    adjacency[current.Id.Value].Add(new RouteEdge(
                        current.Id, other.Id, distance, evaluation.Cost, evaluation.BandTag));
                    adjacency[other.Id.Value].Add(new RouteEdge(
                        other.Id, current.Id, distance, evaluation.Cost, evaluation.BandTag));
                }
            }
        }

        return new RouteGraph(adjacency.ToDictionary(
            item => item.Key,
            item => (IReadOnlyList<RouteEdge>)item.Value,
            StringComparer.OrdinalIgnoreCase));
    }

    static Cell CellFor(StarCoords coords, double size) => new(
        (int)Math.Floor(coords.X / size),
        (int)Math.Floor(coords.Y / size),
        (int)Math.Floor(coords.Z / size));

    readonly record struct Cell(int X, int Y, int Z);
}
