using Novolis.Cad.Dxf;
using Novolis.Cad.Query;

namespace Novolis.Cad.Cli;

internal static class CadCliImport
{
    public static int Import(string path, string output, string? name, bool json) => CadCliHost.Guard(() =>
    {
        var session = CadCliConvert.Load(path, output, name);
        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(name) && ext is not ".stl" and not ".obj" and not ".step" and not ".stp")
            session.Document.Name = name;
        return CadCliHost.SaveAndReport(session, Path.GetFullPath(output), selected: null, json);
    });
}
