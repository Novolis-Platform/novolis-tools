using System.Numerics;
using Novolis.Cad.Primitives;

namespace Novolis.Cad.Cli;

/// <summary>Uniformly scale a standalone, unlinked mesh-and-box document about a fixed point.</summary>
internal static class CadUniformScale
{
    public static void Apply(CadDocument document, float factor, Vector3 pivot)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (!float.IsFinite(factor) || factor <= 0 || !Finite(pivot))
            throw new ArgumentOutOfRangeException(nameof(factor), "Scale must be finite and positive, and the pivot finite.");
        if (document.ShapesDocument is not null || document.Shapes is { Count: > 0 }
            || document.Definitions is { Count: > 0 } || document.Instances is { Count: > 0 }
            || document.States is not null || document.Properties is { Count: > 0 })
            throw new InvalidOperationException("Scale requires a standalone document without shape catalogs, instances, states, or document properties.");

        var changes = new List<(CadEntity Entity, float[]? Center, float[]? HalfExtents, List<float[]>? Vertices)>();
        foreach (var entity in document.Entities)
        {
            if (entity.ParentId is not null || entity.ShapeId is not null || entity.SpaceIds is { Count: > 0 }
                || entity.Hooks is { Count: > 0 } || entity.Faces is { Count: > 0 } || entity.Properties is { Count: > 0 }
                || entity.Transform is not null || entity.BaseTransform is not null || entity.SolidKernel is not null
                || entity.SolidOffset is not null || entity.SourceId is not null || entity.InputId is not null
                || entity.LeftId is not null || entity.RightId is not null || entity.TargetId is not null
                || entity.CutterId is not null || entity.PrototypeId is not null || entity.MemberIds is { Count: > 0 }
                || entity.A is not null || entity.B is not null || entity.Min is not null || entity.Max is not null
                || entity.Points is not null || entity.Footprint is not null || entity.Axis is not null || entity.Spacing is not null
                || entity.Normal is not null || entity.PlanePoint is not null || entity.Counts is not null
                || entity.ControlPoints is not null || entity.FitPoints is not null || entity.Knots is not null || entity.Weights is not null
                || entity.Radius != 0 || entity.RadiusTop != 0 || entity.Height != 0 || entity.Thickness != 0 || entity.Value != 0
                || entity.Travel is not null || entity.Leaves is not null || entity.Swing is not null || entity.RotationY != 0
                || entity.TouchEpsilonMeters is not null || entity.StepRadians is not null)
                throw Unsupported(entity);

            if (entity.Kind.Equals("mesh", StringComparison.OrdinalIgnoreCase)
                && entity.MeshVertices is not null && entity.MeshIndices is not null
                && entity.Center is null && entity.HalfExtents is null)
            {
                var vertices = entity.MeshVertices.Select(v => ScalePoint(v, factor, pivot)).ToList();
                changes.Add((entity, null, null, vertices));
            }
            else if (entity.Kind.Equals("box", StringComparison.OrdinalIgnoreCase)
                && entity.Center is { Length: 3 } && entity.HalfExtents is { Length: 3 }
                && entity.MeshVertices is null && entity.MeshIndices is null && entity.RotationY == 0)
            {
                changes.Add((entity, ScalePoint(entity.Center, factor, pivot), ScaleExtent(entity.HalfExtents, factor), null));
            }
            else throw Unsupported(entity);
        }

        foreach (var change in changes)
        {
            if (change.Vertices is not null) change.Entity.MeshVertices = change.Vertices;
            else { change.Entity.Center = change.Center; change.Entity.HalfExtents = change.HalfExtents; }
        }
        document.ModifiedAt = DateTime.UtcNow.ToString("O");
    }

    private static float[] ScalePoint(float[] value, float factor, Vector3 pivot)
    {
        if (value.Length != 3) throw new InvalidOperationException("A scale point must have three coordinates.");
        var point = new Vector3(value[0], value[1], value[2]);
        var scaled = pivot + (point - pivot) * factor;
        if (!Finite(point) || !Finite(scaled)) throw new InvalidOperationException("Scale produced non-finite coordinates.");
        return [scaled.X, scaled.Y, scaled.Z];
    }

    private static float[] ScaleExtent(float[] value, float factor)
    {
        var extent = new Vector3(value[0], value[1], value[2]) * factor;
        if (!Finite(extent) || extent.X <= 0 || extent.Y <= 0 || extent.Z <= 0)
            throw new InvalidOperationException("Scale produced invalid box extents.");
        return [extent.X, extent.Y, extent.Z];
    }

    private static bool Finite(Vector3 value) => float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z);
    private static InvalidOperationException Unsupported(CadEntity entity) =>
        new($"Scale does not support linked or non-mesh/box entity '{entity.Name ?? entity.Id.ToString()}' ({entity.Kind}).");
}
