using System.Globalization;
using System.Numerics;
using Novolis.Cad.Primitives;
using Novolis.Cad.Query;
using Novolis.Cad.Query.Bodies;

namespace Novolis.Cad.Cli;

internal static class CadCliShape
{
    // Add stock to the solid that a shell consumes, so the shell remains hollow
    // rather than filling the accommodation with the added solid.
    public static int ExtendShell(string file, string name, string toolName, string? output, bool json) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(file);
        var shells = session.Document.Entities.Where(e =>
            string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase)
            && CadFeatureKinds.Normalize(e.Kind) == CadFeatureKinds.Shell).ToArray();
        if (shells.Length != 1) throw new ArgumentException("The shell name must identify exactly one shell feature.");
        var shell = shells[0];
        var sourceId = shell.TargetId ?? shell.LeftId ?? shell.SourceId
            ?? throw new InvalidOperationException("The shell has no source solid.");
        if ((shell.SourceId is not null && shell.SourceId != sourceId)
            || (shell.LeftId is not null && shell.LeftId != sourceId))
            throw new InvalidOperationException("The shell has inconsistent source links.");
        var source = session.Document.Entities.SingleOrDefault(e => e.Id == sourceId)
            ?? throw new InvalidOperationException("The shell source is missing.");
        var tool = session.RequireRoot(toolName);
        if (tool.Id == source.Id || tool.Id == shell.Id || CadFeatureKinds.Normalize(tool.Kind) is not ("mesh" or "box" or "cylinder" or "sphere"))
            throw new ArgumentException("The addition must be a separate primitive or mesh root.");
        if (tool.SourceId is not null || tool.InputId is not null || tool.TargetId is not null
            || tool.LeftId is not null || tool.RightId is not null || tool.CutterId is not null
            || tool.PrototypeId is not null || tool.ShapeId is not null || tool.ParentId is not null
            || tool.MemberIds is { Count: > 0 } || tool.Hooks is { Count: > 0 })
            throw new ArgumentException("The addition must not depend on other entities.");
        var feature = new CadEntity
        {
            Id = Guid.NewGuid(), Name = source.Name + "-extension", Kind = "boolean", Operation = "union", Mode = "solid",
            LeftId = source.Id, TargetId = source.Id, RightId = tool.Id, CutterId = tool.Id, LayerId = source.LayerId,
        };
        session.Document.Entities.Add(feature);
        shell.TargetId = shell.LeftId = shell.SourceId = feature.Id;
        var issues = session.Validate().Issues.Where(IsMeshHealth).ToArray();
        if (issues.Length > 0) throw new InvalidOperationException($"Shell extension failed mesh validation: {issues[0].Message} No file was saved.");
        return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), null, json);
    });

    public static int Profile(string file, string name, string points, string? output, bool json) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(file);
        EnsureUnused(session, name);
        var ring = points.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(ParsePoint).ToList();
        if (ring.Count < 3) throw new ArgumentException("A profile requires at least three points.");
        var origin = ToVector(ring[0]);
        var normal = Vector3.Zero;
        for (var i = 1; i + 1 < ring.Count && normal.LengthSquared() < 1e-12f; i++)
            normal = Vector3.Cross(ToVector(ring[i]) - origin, ToVector(ring[i + 1]) - origin);
        if (normal.LengthSquared() < 1e-12f) throw new ArgumentException("Profile points must not be collinear.");
        normal = Vector3.Normalize(normal);
        if (ring.Any(p => MathF.Abs(Vector3.Dot(ToVector(p) - origin, normal)) > 1e-4f))
            throw new ArgumentException("Profile points must be coplanar within 0.1 mm.");
        CadFeatureAuthoring.AddSketchFromPoints(session.Document, ring, 0f, name);
        return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), null, json);
    });

    public static int Smooth(string file, string name, int iterations, float strength, int subdivisions, float featureAngle, string? protect, float clearance, string? output, bool json) => CadCliHost.Guard(() =>
    {
        if (!float.IsFinite(clearance) || clearance < 0f) throw new ArgumentException("Clearance must be a non-negative finite value.");
        var protectedNames = CadCliHost.SplitList(protect);
        if (clearance > 0f && protectedNames.Count == 0) throw new ArgumentException("A positive clearance requires --protect.");
        var session = CadSession.Open(file);
        var matches = session.Document.Entities.Where(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (matches.Length != 1) throw new ArgumentException($"Mesh '{name}' must name exactly one entity.");
        var pick = CadPick.Named(name);
        var baseline = session.Isolate(pick).Validate().Issues.Where(IsMeshHealth).Select(IssueKey).ToHashSet();
        CadMeshSubdivision.Subdivide(matches[0], subdivisions, featureAngle);
        CadMeshSmoothing.Smooth(matches[0], iterations, strength, featureAngle);
        var affected = session.Isolate(pick);
        var regressions = affected.Validate().Issues.Where(IsMeshHealth).Where(i => !baseline.Contains(IssueKey(i))).ToArray();
        if (regressions.Length > 0)
            throw new InvalidOperationException($"Smoothing introduced a geometry defect: {regressions[0].Message} No file was saved.");
        foreach (var root in affected.RootNames())
        foreach (var item in protectedNames)
        {
            if (root.Equals(item, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("A smoothed solid cannot protect itself.");
            var gap = CadQuery.Joint(session.Document, root, item);
            if (gap.Hits > 0 || gap.DistanceM < clearance)
                throw new InvalidOperationException($"'{root}' fails the requested clearance against '{item}'. No file was saved.");
        }
        return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), null, json);
    });

    public static int Wrap(string file, string name, string around, float clearance, float thickness, string? output, bool json) => CadCliHost.Guard(() =>
    {
        if (!float.IsFinite(clearance) || clearance <= 0f || !float.IsFinite(thickness) || thickness <= 0f)
            throw new ArgumentException("Clearance and thickness must be positive finite values in meters.");
        var session = CadSession.Open(file);
        EnsureUnused(session, name);
        EnsureUnused(session, name + "-stock");
        var names = CadCliHost.SplitList(around);
        if (names.Count == 0) throw new ArgumentException("Wrap needs at least one named root solid in --around.");
        var solids = names.Select(n => CadQuery.Live(session.Document, n)).ToArray();
        var points = solids.SelectMany(s => s.Vertices).ToArray();
        if (solids.Any(s => s.Vertices.Length == 0) || points.Any(v => !float.IsFinite(v.X) || !float.IsFinite(v.Y) || !float.IsFinite(v.Z)))
            throw new ArgumentException("Every wrapped solid must have finite, measurable mesh geometry.");
        var min = points.Aggregate(Vector3.Min);
        var max = points.Aggregate(Vector3.Max);
        var magnitude = MathF.Max(Vector3.Abs(min).Length(), Vector3.Abs(max).Length());
        var margin = new Vector3(clearance + thickness + MathF.Max(1e-5f, magnitude * 1e-6f));
        min -= margin; max += margin;
        var size = max - min; var center = (max + min) / 2f;
        if (!float.IsFinite(size.X) || !float.IsFinite(size.Y) || !float.IsFinite(size.Z))
            throw new ArgumentException("Wrap dimensions overflowed.");
        var stockName = name + "-stock";
        session.Add(Body.Box(size.X, size.Z, size.Y, stockName).Move(center.X, center.Y, center.Z), stockName);
        var shell = CadFeatureAuthoring.AddShell(session.Document, session.RequireRoot(stockName).Id, thickness);
        shell.Name = name;
        var actual = CadQuery.Live(session.Document, name).Vertices;
        if (actual.Length == 0) throw new InvalidOperationException("The envelope shell did not evaluate. No file was saved.");
        var actualMin = actual.Aggregate(Vector3.Min);
        var actualMax = actual.Aggregate(Vector3.Max);
        var tolerance = MathF.Max(1e-5f, magnitude * 1e-6f);
        if (Vector3.Distance(actualMin, min) > tolerance || Vector3.Distance(actualMax, max) > tolerance)
            throw new InvalidOperationException("The envelope shell did not retain its outer boundary. No file was saved.");
        foreach (var item in names)
        {
            var gap = CadQuery.Joint(session.Document, name, item);
            if (gap.Hits > 0 || gap.DistanceM + tolerance < clearance)
                throw new InvalidOperationException($"The envelope does not clear '{item}'. No file was saved.");
        }
        return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), name, json);
    });

    private static void EnsureUnused(CadSession session, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (session.Document.Entities.Any(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException($"An entity named '{name}' already exists.");
    }

    private static float[] ParsePoint(string point)
    {
        var parts = point.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Length != 3) throw new ArgumentException("Points must be x,y,z triples separated by ';'.");
        var result = parts.Select(p => float.Parse(p, CultureInfo.InvariantCulture)).ToArray();
        if (result.Any(p => !float.IsFinite(p))) throw new ArgumentException("Profile coordinates must be finite.");
        return result;
    }

    private static Vector3 ToVector(float[] point) => new(point[0], point[1], point[2]);

    private static bool IsMeshHealth(Novolis.Cad.Evaluation.CadValidationIssue issue) =>
        issue.Code is "missingCollider" or "emptyVolume" or "openMesh" or "degenerateTriangle" or "invertedWinding";

    private static string IssueKey(Novolis.Cad.Evaluation.CadValidationIssue issue) =>
        $"{issue.Name}|{issue.Code}|{issue.Message}";
}
