using System.Numerics;
using Novolis.Cad.Primitives;
using Novolis.Cad.Query;
using Novolis.Cad.Query.Bodies;

namespace Novolis.Cad.Cli;

internal static class CadCliModel
{
    public static int ScaleUnit(string file, float factor, float x, float y, float z, string output, string? name, bool json) =>
        CadCliHost.Guard(() =>
        {
            if (string.Equals(Path.GetFullPath(file), Path.GetFullPath(output), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Scale-unit writes a size variant; choose an output path different from the input.");
            var session = CadSession.Open(file);
            CadUniformScale.Apply(session.Document, factor, new Vector3(x, y, z));
            if (!string.IsNullOrWhiteSpace(name)) session.Document.Name = name.Trim();
            return CadCliHost.SaveAndReport(session, Path.GetFullPath(output), selected: null, json);
        });

    public static int New(string output, string? name, bool json) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Create(name ?? Path.GetFileNameWithoutExtension(output));
        return CadCliHost.SaveAndReport(session, Path.GetFullPath(output), selected: null, json);
    });

    public static int Add(
        string file,
        string shape,
        string name,
        float? width,
        float? depth,
        float? height,
        float? diameter,
        float? outer,
        float? inner,
        float? x,
        float? y,
        float? z,
        string? rgb,
        string? output,
        bool json) => CadCliHost.Guard(() =>
    {
        var session = CadCliHost.OpenOrCreate(file, createIfMissing: true);
        var body = CadCliHost.ParseShape(shape, name, width, depth, height, diameter, outer, inner, CadCliHost.ParseRgb(rgb));
        if (x is not null || y is not null || z is not null)
            body = body.Move(x ?? 0f, y ?? 0f, z ?? 0f);
        session.Add(body, name);
        return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), name, json);
    });

    public static int Hole(
        string file,
        string name,
        string face,
        float diameter,
        float? depth,
        float dx,
        float dy,
        float? wallDegrees,
        string? output,
        bool json) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(file);
        session.Hole(name, face, diameter, depth, dx, dy, wallDegrees);
        return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), name, json);
    });

    public static int Extrude(
        string file,
        string name,
        string face,
        string sketch,
        float? width,
        float? height,
        float? diameter,
        float? length,
        string? points,
        float? amount,
        bool through,
        bool cut,
        float dx,
        float dy,
        float? wallDegrees,
        string? output,
        bool json) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(file);
        var body = session.Solid(name);
        var profile = CadCliHost.ParseSketch(sketch, width, height, diameter, length, points);
        var faceRef = CadCliHost.Face(body, face, wallDegrees);
        var feature = faceRef.Extrude(profile, amount ?? 0f, through, faceRef.Center.Move(dx, dy));
        session.Replace(name, cut || through ? body - feature : body + feature);
        return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), name, json);
    });

    public static int Boolean(string file, string name, string with, CadBooleanOp op, string? output, bool json) =>
        CadCliHost.Guard(() =>
        {
            var session = CadSession.Open(file);
            var left = session.Solid(name);
            var right = session.Solid(with);
            var next = op switch
            {
                CadBooleanOp.Union => left + right,
                CadBooleanOp.Subtract => left - right,
                CadBooleanOp.Intersect => left & right,
                _ => throw new ArgumentOutOfRangeException(nameof(op), op, null),
            };
            session.Remove(with);
            session.Replace(name, next);
            return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), name, json);
        });

    public static int Place(
        string file,
        string name,
        string on,
        string face,
        float dx,
        float dy,
        float? wallDegrees,
        string? output,
        bool json) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(file);
        var part = session.Solid(name);
        var host = session.Solid(on);
        var faceRef = CadCliHost.Face(host, face, wallDegrees);
        session.Replace(name, Body.Place(part, faceRef, faceRef.Center.Move(dx, dy)));
        return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), name, json);
    });

    public static int Weld(string file, string names, string? output, bool json) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(file);
        var parts = names.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2)
            throw new ArgumentException("Weld needs at least two --names.");
        var bodies = parts.Select(session.Solid).ToArray();
        var fused = Body.Weld(bodies);
        for (var i = 1; i < parts.Length; i++)
            session.Remove(parts[i]);
        session.Replace(parts[0], fused);
        return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), parts[0], json);
    });

    public static int Move(string file, string name, float x, float y, float z, string? output, bool json) =>
        CadCliHost.Guard(() =>
        {
            var session = CadSession.Open(file);
            session.Move(name, x, y, z);
            return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), name, json);
        });

    public static int Rotate(string file, string name, string axis, float degrees, string? output, bool json) =>
        CadCliHost.Guard(() =>
        {
            var session = CadSession.Open(file);
            session.Replace(name, session.Solid(name).Rotate(CadCliHost.ParseAxis(axis), degrees));
            return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), name, json);
        });

    public static int Mirror(string file, string name, string plane, string? output, bool json, string? copyAs = null) =>
        CadCliHost.Guard(() =>
        {
            var session = CadSession.Open(file);
            var mirrored = session.Solid(name).Mirror(CadCliHost.ParsePlane(plane));
            var selected = name;
            if (string.IsNullOrWhiteSpace(copyAs))
                session.Replace(name, mirrored);
            else
            {
                if (session.RootNames().Any(n => string.Equals(n, copyAs, StringComparison.OrdinalIgnoreCase)))
                    throw new ArgumentException($"A root solid named '{copyAs}' already exists.");
                selected = session.Add(mirrored, copyAs);
            }
            return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), selected, json);
        });

    public static int Loft(string file, string name, string profiles, string? output, bool json) =>
        CadCliHost.Guard(() =>
        {
            var session = CadSession.Open(file);
            var names = CadCliHost.SplitList(profiles);
            if (names.Count < 2 || names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != names.Count)
                throw new ArgumentException("Loft needs at least two distinct profile names in order.");
            if (session.Document.Entities.Any(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException($"An entity named '{name}' already exists.");
            var ids = names.Select(profile =>
            {
                var matches = session.Document.Entities.Where(e => string.Equals(e.Name, profile, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (matches.Length != 1)
                    throw new ArgumentException($"Profile '{profile}' must name exactly one entity.");
                var entity = matches[0];
                if (!CadSketchProfile.TryGetClosedRing(session.Document, entity, out _)
                    && !CadSketchProfile.TryRingFromEntity(entity, out _))
                    throw new ArgumentException($"Profile '{profile}' must be a closed, usable ring.");
                return matches[0].Id;
            }).ToArray();
            CadFeatureAuthoring.AddLoft(session.Document, ids, name: name);
            return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), name, json);
        });

    public static int Rename(string file, string name, string next, string? output, bool json) =>
        CadCliHost.Guard(() =>
        {
            var session = CadSession.Open(file);
            session.Rename(name, next);
            return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), next, json);
        });

    public static int Color(string file, string name, string rgb, string? output, bool json) =>
        CadCliHost.Guard(() =>
        {
            var session = CadSession.Open(file);
            var color = CadCliHost.ParseRgb(rgb) ?? throw new ArgumentException("Color must be r,g,b.");
            session.Color(name, color[0], color[1], color[2]);
            return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), name, json);
        });

    public static int Material(string file, string name, string material, string? output, bool json) =>
        CadCliHost.Guard(() =>
        {
            var session = CadSession.Open(file);
            session.Material(name, material);
            return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), name, json);
        });

    public static int Paint(string file, string name, string coating, string? face, string? output, bool json) =>
        CadCliHost.Guard(() =>
        {
            var session = CadSession.Open(file);
            session.Paint(name, coating, face);
            return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), name, json);
        });

    public static int Decal(
        string file,
        string name,
        string face,
        string artwork,
        float u,
        float v,
        float width,
        float height,
        int order,
        string? output,
        bool json) =>
        CadCliHost.Guard(() =>
        {
            var session = CadSession.Open(file);
            session.Decal(name, face, artwork, u, v, width, height, order);
            return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), name, json);
        });

    public static int Looks(string file, string name, bool json) =>
        CadCliHost.Guard(() =>
        {
            var session = CadSession.Open(file);
            CadLook.Validate(session.Document);
            var look = session.Looks(name);
            if (json)
            {
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new
                {
                    name,
                    material = look.Material.Name,
                    density = look.Material.Density,
                    coating = look.Coating,
                    faces = look.Faces.Select(face => new
                    {
                        face.Name,
                        face.Coating,
                        decals = face.Decals.Select(decal => new { decal.Name, decal.Artwork, decal.Order, decal.U, decal.V, decal.Width, decal.Height }),
                    }),
                }, CadCliHost.Json));
                return 0;
            }

            Console.WriteLine($"material={look.Material.Name} density={look.Material.Density:0.###} coating={look.Coating ?? "none"}");
            foreach (var face in look.Faces)
            {
                var decals = face.Decals.Count == 0
                    ? "none"
                    : string.Join(",", face.Decals.Select(decal => $"{decal.Name}@{decal.Order}"));
                Console.WriteLine($"{face.Name} coating={face.Coating ?? "none"} decals={decals}");
            }

            return 0;
        });

    public static int Tag(
        string file,
        string? name,
        string? contains,
        string? kind,
        string? property,
        string? value,
        bool related,
        string? add,
        string? space,
        string? output,
        bool json) =>
        CadCliHost.Guard(() =>
        {
            var session = CadSession.Open(file);
            var pick = CadCliHost.Pick(
                name, contains, kind, property, value, related,
                spaces: null, layers: null, tags: null,
                excludeSpaces: null, excludeLayers: null, excludeTags: null, requireAllTags: false);
            if (pick.IsEmpty)
                throw new ArgumentException("tag needs --name, --contains, --kind, or --property.");
            var tags = CadCliHost.SplitList(add);
            if (tags.Count == 0 && string.IsNullOrWhiteSpace(space))
                throw new ArgumentException("tag needs --add and/or --space.");
            if (tags.Count > 0)
                session.Tag(pick, tags.ToArray());
            if (!string.IsNullOrWhiteSpace(space))
                session.AssignSpace(pick, space);
            var dest = CadCliHost.OutputPath(file, output);
            session.Save(dest);
            var hits = session.Pick(pick);
            if (json)
            {
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new
                {
                    path = dest,
                    entities = hits.Count,
                    tags,
                    space,
                    names = hits.Select(hit => hit.Name).Where(item => !string.IsNullOrWhiteSpace(item)).Distinct().ToArray(),
                }, CadCliHost.Json));
            }
            else
            {
                Console.WriteLine($"tagged {hits.Count} entities -> {dest}");
                foreach (var hit in hits.Select(item => item.Name).Where(item => !string.IsNullOrWhiteSpace(item)).Distinct())
                    Console.WriteLine(hit);
            }

            return 0;
        });

    public static int Mannequin(
        string file,
        string name,
        string? pose,
        float? height,
        float? x,
        float? y,
        float? z,
        float? yaw,
        string? express,
        string? output,
        bool json) => CadCliHost.Guard(() =>
    {
        var session = CadCliHost.OpenOrCreate(file, createIfMissing: true);
        if (!CadMannequinPoseNames.TryParse(pose ?? "stand", out var parsed))
            throw new ArgumentException("Pose must be stand, sit, crouch, or reach.");
        var rig = session.Document.Entities.Any(entity =>
            string.Equals(entity.Name, name, StringComparison.OrdinalIgnoreCase) && entity.IsMannequin())
            ? session.Rig(name)
            : session.Mannequin(name, parsed, height ?? CadMannequin.DefaultHeightMeters, x ?? 0f, y ?? 0f, z ?? 0f, yaw ?? 0f);
        if (pose is not null)
            rig.Pose(parsed);
        if (height is { } stature)
            rig.Height(stature);
        if (x is not null || y is not null || z is not null || yaw is not null)
            rig.Place(x ?? 0f, y ?? 0f, z ?? 0f, yaw ?? 0f);
        if (!string.IsNullOrWhiteSpace(express))
            CadMannequinAuthoring.ApplyText(rig.Entity, express);
        return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), name, json);
    });

    public static int Pose(string file, string name, string pose, string? express, string? output, bool json) =>
        CadCliHost.Guard(() =>
        {
            var session = CadSession.Open(file);
            if (!CadMannequinPoseNames.TryParse(pose, out var parsed))
                throw new ArgumentException("Pose must be stand, sit, crouch, or reach.");
            var rig = session.Pose(name, parsed);
            if (!string.IsNullOrWhiteSpace(express))
                CadMannequinAuthoring.ApplyText(rig.Entity, express);
            return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), name, json);
        });

    public static int Delete(string file, string name, string? output, bool json) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(file);
        session.Remove(name);
        return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), selected: null, json);
    });
}
