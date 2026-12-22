using Novolis.Cad.Dxf;
using Novolis.Cad.Query;

namespace Novolis.Cad.Cli;

internal static class CadCliConvert
{
    public static int Convert(string path, string output, string? name, bool json) => CadCliHost.Guard(() =>
    {
        var dest = Path.GetFullPath(output);
        var ext = Path.GetExtension(dest).ToLowerInvariant();
        if (ext is ".cadjson" or ".json")
        {
            var imported = Load(path, dest, name);
            if (!string.IsNullOrWhiteSpace(name))
                imported.Document.Name = name;
            return CadCliHost.SaveAndReport(imported, dest, selected: null, json);
        }

        var session = Load(path, output: null, name);
        switch (ext)
        {
            case ".stl":
                session.ExportStl(dest, name);
                break;
            case ".obj":
                session.ExportObj(dest, name);
                break;
            case ".step":
            case ".stp":
                session.ExportStep(dest, name);
                break;
            case ".dxf":
                DxfCadExporter.Write(session.Document, dest);
                break;
            default:
                throw new ArgumentException("Convert writes .cadjson, .stl, .obj, .step, .stp, or .dxf.");
        }

        if (json)
            Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { path = dest, from = Path.GetFullPath(path) }, CadCliHost.Json));
        else
            Console.WriteLine($"converted={dest}");
        return 0;
    });

    public static CadSession Load(string path, string? output, string? name)
    {
        var full = Path.GetFullPath(path);
        if (!File.Exists(full))
            throw new FileNotFoundException($"Import file not found: {full}");

        var ext = Path.GetExtension(full).ToLowerInvariant();
        switch (ext)
        {
            case ".cadjson":
            case ".json":
                return CadSession.Open(full);
            case ".dxf":
                return CadSession.FromDocument(DxfCadImporter.ImportFile(full).Document);
            case ".stl":
            case ".obj":
            case ".step":
            case ".stp":
                return LoadMesh(full, ext, output, name);
            default:
                throw new ArgumentException("Import supports .cadjson, .dxf, .stl, .obj, .step, and .stp.");
        }
    }

    private static CadSession LoadMesh(string full, string ext, string? output, string? name)
    {
        var meshName = name ?? Path.GetFileNameWithoutExtension(full);
        CadSession session;
        var dest = string.IsNullOrWhiteSpace(output) ? null : Path.GetFullPath(output);
        if (dest is not null
            && File.Exists(dest)
            && dest.EndsWith(".cadjson", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(dest, full, StringComparison.OrdinalIgnoreCase))
        {
            session = CadSession.Open(dest);
        }
        else
        {
            session = CadSession.Create(name ?? Path.GetFileNameWithoutExtension(full));
        }

        switch (ext)
        {
            case ".stl":
                session.ImportStl(full, meshName);
                break;
            case ".obj":
                session.ImportObj(full, meshName);
                break;
            default:
                session.ImportStep(full, meshName);
                break;
        }

        return session;
    }
}
