using Novolis.Cad.Query;
using Novolis.Cad.Raylib;
using Novolis.Cad.Rendering;

namespace Novolis.Cad.Cli;

internal static class CadCliRender
{
    public static int Render(
        string file,
        string outputDir,
        string? preset,
        string? engine,
        string? views,
        string? name,
        bool json,
        Novolis.Cad.Primitives.CadClassificationFilter? classification = null,
        string? cameras = null,
        string? ambient = null,
        string? video = null,
        double seconds = 2,
        int fps = 24, string? positions = null) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(file);
        CadCliPosition.Apply(session.Document, positions);
        Guid? solidId = string.IsNullOrWhiteSpace(name) ? null : session.RequireRoot(name).Id;
        var folder = Path.GetFullPath(outputDir);
        Directory.CreateDirectory(folder);
        var wanted = CadCliHost.SplitList(views);
        var mode = string.IsNullOrWhiteSpace(engine) ? "raylib" : engine.Trim().ToLowerInvariant();
        IReadOnlyList<string> written;
        try
        {
            written = mode switch
            {
                "raylib" => WriteRaylib(
                    session,
                    folder,
                    preset,
                    solidId,
                    classification,
                    wanted,
                    cameras,
                    ambient,
                    video,
                    seconds,
                    fps),
                "cycles" => session.RenderCycles(
                    folder,
                    CadStillRig.ParsePreset(preset),
                    name,
                    classification,
                    wanted.Count == 0 ? null : wanted),
                "software" => WriteSoftware(session, folder, name, classification, wanted),
                _ => throw new ArgumentException("Engine must be raylib, cycles, or software."),
            };
        }
        catch (Exception ex) when (ex is not InvalidOperationException and not ArgumentException and not IOException)
        {
            throw new InvalidOperationException(ex.Message, ex);
        }

        foreach (var path in written)
        {
            if (!File.Exists(path))
                throw new InvalidOperationException($"Missing still {path}");
        }

        if (json)
        {
            Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new
            {
                engine = mode,
                preset = mode == "software" ? "software" : CadStillRig.ParsePreset(preset).ToString(),
                outputDir = folder,
                files = written,
            }, CadCliHost.Json));
        }
        else
        {
            Console.WriteLine($"render={folder}");
            foreach (var path in written)
                Console.WriteLine($"  {path}");
        }

        return 0;
    });

    // Inspection lamps are scoped to this unsaved render session.
    static void AddInspectionLights(CadSession session, string path)
    {
        using var input = System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(path));
        var root = input.RootElement;
        if (root.ValueKind != System.Text.Json.JsonValueKind.Object || !root.TryGetProperty("lights", out var lights)) return;
        foreach (var lamp in lights.EnumerateArray())
        {
            var light = System.Text.Json.JsonSerializer.Deserialize<Novolis.Cad.Primitives.CadEntity>(
                lamp, Novolis.Cad.Primitives.CadJson.Options);
            if (light is not { Kind: "light", Center.Length: 3, HalfExtents.Length: 3, Intensity: > 0 })
                throw new InvalidDataException("Expected light with center, halfExtents and intensity");
            session.Document.Entities.Add(light);
        }
    }

    static IReadOnlyList<string> WriteRaylib(
        CadSession session,
        string folder,
        string? preset,
        Guid? solidId,
        Novolis.Cad.Primitives.CadClassificationFilter? classification,
        IReadOnlyList<string> views,
        string? cameras,
        string? ambient,
        string? video,
        double seconds,
        int fps)
    {
        var quality = CadStillRig.ParsePreset(preset);
        var cameraViews = string.IsNullOrWhiteSpace(cameras) ? null : CadRaylib.LoadCameras(cameras);
        var volumes = string.IsNullOrWhiteSpace(ambient) ? null : CadRaylib.LoadVolumes(ambient);
        if (!string.IsNullOrWhiteSpace(ambient) && volumes != null) AddInspectionLights(session, ambient);
        var written = new List<string>();
        if (cameraViews is not null || views.Count > 0 || string.IsNullOrWhiteSpace(video))
        {
            written.AddRange(CadRaylib.RenderDocument(
                folder,
                session.Document,
                quality,
                solidId,
                classification,
                views.Count == 0 ? null : views,
                cameraViews,
                volumes));
        }

        if (!string.IsNullOrWhiteSpace(video))
        {
            var movie = Path.Combine(folder, video.Trim().ToLowerInvariant() + ".mp4");
            written.Add(CadRaylib.EncodeMove(
                movie,
                session.Document,
                video,
                quality,
                solidId,
                classification,
                volumes,
                fps,
                seconds));
        }

        return written;
    }

    private static IReadOnlyList<string> WriteSoftware(
        CadSession session,
        string folder,
        string? name,
        Novolis.Cad.Primitives.CadClassificationFilter? classification,
        IReadOnlyList<string> views)
    {
        var wanted = views.Count == 0 ? ["iso", "front", "top"] : views;
        var written = new List<string>();
        foreach (var view in wanted)
        {
            var (orbit, elevation) = Camera(view);
            var path = Path.Combine(folder, view.Trim().ToLowerInvariant() + ".png");
            session.ExportPng(
                path,
                new CadView().Orbit(orbit).Elevation(elevation).Size(768, 432),
                name,
                classification);
            written.Add(path);
        }

        return written;
    }

    private static (float Orbit, float Elevation) Camera(string view) =>
        view.Trim().ToLowerInvariant() switch
        {
            "iso" => (45f, 45f),
            "front" => (180f, 0f),
            "back" => (0f, 0f),
            "right" => (90f, 0f),
            "left" => (270f, 0f),
            "top" => (0f, 89f),
            "bottom" => (0f, -89f),
            _ => throw new ArgumentException("Views must be iso, front, back, left, right, top, or bottom."),
        };
}
