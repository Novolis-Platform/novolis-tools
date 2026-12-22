using Novolis.Cad.Dxf;
using Novolis.Cad.Query;

namespace Novolis.Cad.Cli;

internal static class CadCliImport
{
    public static int Import(string path, string output, string? name, bool json) => CadCliHost.Guard(() =>
    {
        var full = Path.GetFullPath(path);
        if (!File.Exists(full))
            throw new FileNotFoundException($"Import file not found: {full}");

        var ext = Path.GetExtension(full).ToLowerInvariant();
        CadSession session;
        switch (ext)
        {
            case ".cadjson":
            case ".json":
                session = CadSession.Open(full);
                break;
            case ".dxf":
                var imported = DxfCadImporter.ImportFile(full);
                session = CadSession.FromDocument(imported.Document);
                break;
            case ".stl":
                var meshName = name ?? Path.GetFileNameWithoutExtension(full);
                var dest = Path.GetFullPath(output);
                if (File.Exists(dest) && dest.EndsWith(".cadjson", StringComparison.OrdinalIgnoreCase))
                {
                    session = CadSession.Open(dest);
                    session.ImportStl(full, meshName);
                }
                else
                {
                    session = CadSession.Create(name ?? Path.GetFileNameWithoutExtension(full));
                    session.ImportStl(full, meshName);
                }

                break;
            default:
                throw new ArgumentException("Import supports .cadjson, .dxf, and .stl.");
        }

        if (!string.IsNullOrWhiteSpace(name) && ext is not ".stl")
            session.Document.Name = name;
        return CadCliHost.SaveAndReport(session, Path.GetFullPath(output), selected: null, json);
    });
}
