using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Novolis.Cad.Primitives;
using Novolis.Cad.Query;
using Novolis.Cad.Query.Bodies;

namespace Novolis.Cad.Cli;

internal static class CadCliHost
{
    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public static int Guard(Func<int> action)
    {
        try
        {
            return action();
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or IOException or FormatException or JsonException or InvalidDataException or PlatformNotSupportedException or DllNotFoundException)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }
    }

    public static CadSession OpenOrCreate(string path, bool createIfMissing)
    {
        var full = Path.GetFullPath(path);
        if (File.Exists(full))
            return CadSession.Open(full);
        if (!createIfMissing)
            throw new FileNotFoundException($"CAD document not found: {full}");
        var session = CadSession.Create(Path.GetFileNameWithoutExtension(full));
        return session;
    }

    public static float FluidDensity(string? fluid)
    {
        if (string.IsNullOrWhiteSpace(fluid))
            return Novolis.Cad.Primitives.CadMaterials.FreshWaterDensity;
        var text = fluid.Trim();
        if (text.Equals("freshwater", StringComparison.OrdinalIgnoreCase)
            || text.Equals("water", StringComparison.OrdinalIgnoreCase))
            return Novolis.Cad.Primitives.CadMaterials.FreshWaterDensity;
        if (text.Equals("seawater", StringComparison.OrdinalIgnoreCase)
            || text.Equals("sea", StringComparison.OrdinalIgnoreCase))
            return Novolis.Cad.Primitives.CadMaterials.SeaWaterDensity;
        if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var density) && density > 0f)
            return density;
        throw new ArgumentException("Fluid must be freshwater, seawater, or a positive density in kg/m³.");
    }

    public static List<string> SplitList(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? []
            : text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();

    public static CadPick Pick(
        string? name,
        string? contains,
        string? kind,
        string? property,
        string? value,
        bool related,
        string? spaces,
        string? layers,
        string? tags,
        string? excludeSpaces,
        string? excludeLayers,
        string? excludeTags,
        bool requireAllTags) => new()
    {
        Name = string.IsNullOrWhiteSpace(name) ? null : name,
        NameContains = string.IsNullOrWhiteSpace(contains) ? null : contains,
        Kind = ParseKind(kind),
        Property = string.IsNullOrWhiteSpace(property) ? null : property,
        PropertyValue = string.IsNullOrWhiteSpace(value) ? null : value,
        Related = related,
        Classification = Classification(
            spaces, layers, tags, excludeSpaces, excludeLayers, excludeTags, requireAllTags),
    };

    public static Novolis.Cad.Primitives.CadClassificationFilter Classification(
        string? spaces,
        string? layers,
        string? tags,
        string? excludeSpaces,
        string? excludeLayers,
        string? excludeTags,
        bool requireAllTags) => new()
    {
        IncludeSpaceNames = SplitList(spaces),
        IncludeLayerNames = SplitList(layers),
        IncludeTags = SplitList(tags),
        ExcludeSpaceNames = SplitList(excludeSpaces),
        ExcludeLayerNames = SplitList(excludeLayers),
        ExcludeTags = SplitList(excludeTags),
        RequireAllIncludeTags = requireAllTags,
    };

    public static string OutputPath(string input, string? output) =>
        Path.GetFullPath(string.IsNullOrWhiteSpace(output) ? input : output);

    public static int SaveAndReport(CadSession session, string path, string? selected, bool json)
    {
        session.Save(path);
        WriteReport(session, path, selected, json);
        return 0;
    }

    public static void WriteReport(CadSession session, string? path, string? selected, bool json)
    {
        var report = session.Report(selected);
        if (json)
        {
            Console.WriteLine(JsonSerializer.Serialize(ToDto(report, path), Json));
            return;
        }

        if (!string.IsNullOrWhiteSpace(path))
            Console.WriteLine($"path={path}");
        Console.WriteLine(report.Summary);
        Console.WriteLine("roots=" + string.Join(',', report.Roots));
        if (report.Bounds is { } bounds)
            Console.WriteLine($"bounds={Fmt(bounds.Min)} .. {Fmt(bounds.Max)} size={Fmt(bounds.Size)}");
        if (!string.IsNullOrWhiteSpace(report.Selected))
        {
            Console.WriteLine($"selected={report.Selected}");
            foreach (var face in report.Faces)
                Console.WriteLine($"face {face.Name} origin={Fmt(face.Origin)} normal={Fmt(face.Normal)} size={face.Width:0.###}x{face.Height:0.###}");
        }
    }

    public static object ToDto(CadSessionReport report, string? path) => new
    {
        path,
        report.Name,
        report.Summary,
        report.Roots,
        bounds = report.Bounds is { } bounds
            ? new { min = Vec(bounds.Min), max = Vec(bounds.Max), size = Vec(bounds.Size), center = Vec(bounds.Center) }
            : null,
        report.Selected,
        faces = report.Faces.Select(face => new
        {
            face.Name,
            origin = Vec(face.Origin),
            normal = Vec(face.Normal),
            right = Vec(face.Right),
            up = Vec(face.Up),
            face.Width,
            face.Height,
        }),
        entities = report.Entities.Select(hit => new
        {
            id = hit.Id,
            kind = hit.Kind?.ToString(),
            hit.Name,
            hit.Summary,
        }),
    };

    public static FaceRef Face(Body body, string name, float? wallDegrees)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return name.Trim().ToLowerInvariant() switch
        {
            "top" => body.Top,
            "bottom" => body.Bottom,
            "front" => body.Front,
            "back" => body.Back,
            "left" => body.Left,
            "right" => body.Right,
            "wall" => wallDegrees is { } degrees ? body.WallAt(degrees) : body.Wall,
            "surface" => body.Surface,
            _ => body.Face(name),
        };
    }

    public static Sketch ParseSketch(string kind, float? width, float? height, float? diameter, float? length, string? points)
    {
        return kind.Trim().ToLowerInvariant() switch
        {
            "rect" => Sketch.Rect(Require(width, "width"), Require(height, "height")),
            "circle" => Sketch.Circle(Require(diameter, "diameter")),
            "slot" => Sketch.Slot(Require(length, "length"), Require(diameter, "diameter")),
            "ellipse" => Sketch.Ellipse(Require(width, "width"), Require(height, "height")),
            "polygon" => Sketch.Polygon(ParsePoints(points)),
            _ => throw new ArgumentException($"Unknown sketch '{kind}'. Use rect, circle, slot, ellipse, or polygon."),
        };
    }

    public static Body ParseShape(
        string shape,
        string name,
        float? width,
        float? depth,
        float? height,
        float? diameter,
        float? outer,
        float? inner,
        float[]? color)
    {
        return shape.Trim().ToLowerInvariant() switch
        {
            "box" => Body.Box(Require(width, "width"), Require(depth, "depth"), Require(height, "height"), name, color),
            "cylinder" => Body.Cylinder(Require(diameter, "diameter"), Require(height, "height"), name, color),
            "sphere" => Body.Sphere(Require(diameter, "diameter"), name, color),
            "cone" => Body.Cone(Require(diameter, "diameter"), Require(height, "height"), name, color),
            "wedge" => Body.Wedge(Require(width, "width"), Require(depth, "depth"), Require(height, "height"), name, color),
            "tube" => Body.Tube(Require(outer, "outer"), Require(inner, "inner"), Require(height, "height"), name, color),
            "pyramid" => Body.Pyramid(Require(width, "width"), Require(depth, "depth"), Require(height, "height"), name, color),
            _ => throw new ArgumentException($"Unknown shape '{shape}'. Use box, cylinder, sphere, cone, wedge, tube, or pyramid."),
        };
    }

    public static Vector3 ParseAxis(string axis) => axis.Trim().ToLowerInvariant() switch
    {
        "x" or "+x" => Vector3.UnitX,
        "-x" => -Vector3.UnitX,
        "y" or "+y" => Vector3.UnitY,
        "-y" => -Vector3.UnitY,
        "z" or "+z" => Vector3.UnitZ,
        "-z" => -Vector3.UnitZ,
        _ => throw new ArgumentException("Axis must be x, y, z, -x, -y, or -z."),
    };

    public static CadPlane ParsePlane(string plane) => plane.Trim().ToLowerInvariant() switch
    {
        "yz" => CadPlane.Yz,
        "xz" => CadPlane.Xz,
        "yx" => CadPlane.Yx,
        _ => throw new ArgumentException("Plane must be yz, xz, or yx."),
    };

    public static float[]? ParseRgb(string? rgb)
    {
        if (string.IsNullOrWhiteSpace(rgb))
            return null;
        var parts = rgb.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 3)
            throw new ArgumentException("Color must be r,g,b in 0–1.");
        return [ParseFloat(parts[0]), ParseFloat(parts[1]), ParseFloat(parts[2])];
    }

    public static CadView Camera(float? orbit, float? elevation, string? aim, float? distance, string? size)
    {
        var view = new CadView();
        if (orbit is { } yaw)
            view.Orbit(yaw);
        if (elevation is { } pitch)
            view.Elevation(pitch);
        if (!string.IsNullOrWhiteSpace(aim))
        {
            var point = ParseVec3(aim);
            view.AimAt(point);
        }

        if (distance is { } meters)
            view.Distance(meters);
        if (!string.IsNullOrWhiteSpace(size))
        {
            var parts = size.Split('x', 'X');
            if (parts.Length != 2)
                throw new ArgumentException("Size must be WIDTHxHEIGHT.");
            view.Size(int.Parse(parts[0], CultureInfo.InvariantCulture), int.Parse(parts[1], CultureInfo.InvariantCulture));
        }

        return view;
    }

    public static CadEntityKind? ParseKind(string? kind)
    {
        if (string.IsNullOrWhiteSpace(kind))
            return null;
        if (Enum.TryParse<CadEntityKind>(kind, ignoreCase: true, out var parsed))
            return parsed;
        throw new ArgumentException($"Unknown kind '{kind}'.");
    }

    private static IReadOnlyList<Vector2> ParsePoints(string? points)
    {
        if (string.IsNullOrWhiteSpace(points))
            throw new ArgumentException("Polygon needs --points x,y;x,y;x,y.");
        var ring = new List<Vector2>();
        foreach (var pair in points.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2)
                throw new ArgumentException("Polygon points must be x,y pairs separated by ';'.");
            ring.Add(new Vector2(ParseFloat(parts[0]), ParseFloat(parts[1])));
        }

        return ring;
    }

    private static Vector3 ParseVec3(string text)
    {
        var parts = text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 3)
            throw new ArgumentException("Point must be x,y,z.");
        return new Vector3(ParseFloat(parts[0]), ParseFloat(parts[1]), ParseFloat(parts[2]));
    }

    private static float Require(float? value, string name) =>
        value ?? throw new ArgumentException($"Missing --{name}.");

    private static float ParseFloat(string text) =>
        float.Parse(text, CultureInfo.InvariantCulture);

    private static float[] Vec(Vector3 v) => [v.X, v.Y, v.Z];

    private static string Fmt(Vector3 v) =>
        string.Create(CultureInfo.InvariantCulture, $"{v.X:0.###},{v.Y:0.###},{v.Z:0.###}");
}
