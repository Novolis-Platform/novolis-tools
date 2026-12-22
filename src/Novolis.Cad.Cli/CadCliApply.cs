using System.Text.Json;
using Novolis.Cad.Primitives;
using Novolis.Cad.Query;

namespace Novolis.Cad.Cli;

internal static class CadCliApply
{
    public static int Apply(string file, string opsPath, string? output, bool json) => CadCliHost.Guard(() =>
    {
        var jsonText = File.ReadAllText(opsPath);
        using var doc = JsonDocument.Parse(jsonText);
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
            throw new ArgumentException("Apply file must be a JSON array of operations.");

        var session = CadCliHost.OpenOrCreate(file, createIfMissing: true);
        string? selected = null;
        foreach (var op in doc.RootElement.EnumerateArray())
            selected = Run(session, op) ?? selected;

        return CadCliHost.SaveAndReport(session, CadCliHost.OutputPath(file, output), selected, json);
    });

    private static string? Run(CadSession session, JsonElement op)
    {
        var kind = Req(op, "op").ToLowerInvariant();
        switch (kind)
        {
            case "add":
            {
                var name = Req(op, "name");
                var body = CadCliHost.ParseShape(
                    Req(op, "shape"),
                    name,
                    Num(op, "width"),
                    Num(op, "depth"),
                    Num(op, "height"),
                    Num(op, "diameter"),
                    Num(op, "outer"),
                    Num(op, "inner"),
                    CadCliHost.ParseRgb(Str(op, "rgb")));
                if (Num(op, "x") is not null || Num(op, "y") is not null || Num(op, "z") is not null)
                    body = body.Move(Num(op, "x") ?? 0f, Num(op, "y") ?? 0f, Num(op, "z") ?? 0f);
                session.Add(body, name);
                return name;
            }
            case "mannequin":
            {
                var name = Req(op, "name");
                if (!CadMannequinPoseNames.TryParse(Str(op, "pose") ?? "stand", out var pose))
                    throw new ArgumentException("Pose must be stand, sit, crouch, or reach.");
                var exists = session.Document.Entities.Any(entity =>
                    string.Equals(entity.Name, name, StringComparison.OrdinalIgnoreCase) && entity.IsMannequin());
                var rig = exists
                    ? session.Rig(name).Pose(pose)
                    : session.Mannequin(name, pose, Num(op, "height") ?? CadMannequin.DefaultHeightMeters, Num(op, "x") ?? 0f, Num(op, "y") ?? 0f, Num(op, "z") ?? 0f, Num(op, "yaw") ?? 0f);
                if (Str(op, "express") is { } express)
                    CadMannequinAuthoring.ApplyText(rig.Entity, express);
                return name;
            }
            case "pose":
            {
                var name = Req(op, "name");
                if (!CadMannequinPoseNames.TryParse(Req(op, "pose"), out var pose))
                    throw new ArgumentException("Pose must be stand, sit, crouch, or reach.");
                var rig = session.Pose(name, pose);
                if (Str(op, "express") is { } express)
                    CadMannequinAuthoring.ApplyText(rig.Entity, express);
                return name;
            }
            case "hole":
            {
                var name = Req(op, "name");
                session.Hole(name, Req(op, "face"), ReqNum(op, "diameter"), Num(op, "depth"), Num(op, "dx") ?? 0f, Num(op, "dy") ?? 0f, Num(op, "degrees"));
                return name;
            }
            case "extrude":
            {
                var name = Req(op, "name");
                var body = session.Solid(name);
                var face = CadCliHost.Face(body, Req(op, "face"), Num(op, "degrees"));
                var sketch = CadCliHost.ParseSketch(
                    Req(op, "sketch"),
                    Num(op, "width"),
                    Num(op, "height"),
                    Num(op, "diameter"),
                    Num(op, "length"),
                    Str(op, "points"));
                var through = Flag(op, "through");
                var cut = Flag(op, "cut") || through;
                var feature = face.Extrude(sketch, Num(op, "amount") ?? 0f, through, face.Center.Move(Num(op, "dx") ?? 0f, Num(op, "dy") ?? 0f));
                session.Replace(name, cut ? body - feature : body + feature);
                return name;
            }
            case "union":
            case "cut":
            case "intersect":
            {
                var name = Req(op, "name");
                var with = Req(op, "with");
                var left = session.Solid(name);
                var right = session.Solid(with);
                var next = kind switch
                {
                    "union" => left + right,
                    "cut" => left - right,
                    _ => left & right,
                };
                session.Remove(with);
                session.Replace(name, next);
                return name;
            }
            case "place":
            {
                var name = Req(op, "name");
                var host = session.Solid(Req(op, "on"));
                var face = CadCliHost.Face(host, Req(op, "face"), Num(op, "degrees"));
                session.Replace(name, Novolis.Cad.Query.Bodies.Body.Place(session.Solid(name), face, face.Center.Move(Num(op, "dx") ?? 0f, Num(op, "dy") ?? 0f)));
                return name;
            }
            case "weld":
            {
                var names = Req(op, "names").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                var fused = Novolis.Cad.Query.Bodies.Body.Weld(names.Select(session.Solid).ToArray());
                for (var i = 1; i < names.Length; i++)
                    session.Remove(names[i]);
                session.Replace(names[0], fused);
                return names[0];
            }
            case "move":
            {
                var name = Req(op, "name");
                session.Replace(name, session.Solid(name).Move(Num(op, "x") ?? 0f, Num(op, "y") ?? 0f, Num(op, "z") ?? 0f));
                return name;
            }
            case "rotate":
            {
                var name = Req(op, "name");
                session.Replace(name, session.Solid(name).Rotate(CadCliHost.ParseAxis(Req(op, "axis")), ReqNum(op, "degrees")));
                return name;
            }
            case "mirror":
            {
                var name = Req(op, "name");
                session.Replace(name, session.Solid(name).Mirror(CadCliHost.ParsePlane(Str(op, "plane") ?? "yz")));
                return name;
            }
            case "rename":
            {
                var name = Req(op, "name");
                var next = Req(op, "to");
                session.Rename(name, next);
                return next;
            }
            case "color":
            {
                var name = Req(op, "name");
                var rgb = CadCliHost.ParseRgb(Req(op, "rgb"))!;
                session.Color(name, rgb[0], rgb[1], rgb[2]);
                return name;
            }
            case "delete":
                session.Remove(Req(op, "name"));
                return null;
            default:
                throw new ArgumentException($"Unknown apply op '{kind}'.");
        }
    }

    private static string Req(JsonElement op, string name) =>
        Str(op, name) ?? throw new ArgumentException($"Apply op needs '{name}'.");

    private static float ReqNum(JsonElement op, string name) =>
        Num(op, name) ?? throw new ArgumentException($"Apply op needs '{name}'.");

    private static string? Str(JsonElement op, string name) =>
        op.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static float? Num(JsonElement op, string name)
    {
        if (!op.TryGetProperty(name, out var value))
            return null;
        return value.ValueKind switch
        {
            JsonValueKind.Number => value.GetSingle(),
            JsonValueKind.String => float.Parse(value.GetString()!, System.Globalization.CultureInfo.InvariantCulture),
            _ => null,
        };
    }

    private static bool Flag(JsonElement op, string name) =>
        op.TryGetProperty(name, out var value) && value.ValueKind is JsonValueKind.True;
}
