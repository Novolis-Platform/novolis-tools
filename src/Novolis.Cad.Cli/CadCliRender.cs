using Novolis.Cad.Query;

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
        Novolis.Cad.Primitives.CadClassificationFilter? classification = null) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(file);
        if (!string.IsNullOrWhiteSpace(name))
            session.RequireRoot(name);
        var folder = Path.GetFullPath(outputDir);
        Directory.CreateDirectory(folder);
        var wanted = CadCliHost.SplitList(views);
        var mode = string.IsNullOrWhiteSpace(engine) ? "cycles" : engine.Trim().ToLowerInvariant();
        IReadOnlyList<string> written;
        try
        {
            written = mode switch
            {
                "cycles" => session.RenderCycles(
                    folder,
                    CadStillRig.ParsePreset(preset),
                    name,
                    classification,
                    wanted.Count == 0 ? null : wanted),
                "software" => WriteSoftware(session, folder, name, classification, wanted),
                _ => throw new ArgumentException("Engine must be cycles or software."),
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
                preset = mode == "cycles" ? CadStillRig.ParsePreset(preset).ToString() : "software",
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
