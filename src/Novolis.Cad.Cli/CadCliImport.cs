using Novolis.Cad.Query;

namespace Novolis.Cad.Cli;

internal static class CadCliImport
{
    public static int Import(
        string path,
        string output,
        string? name,
        bool json,
        bool merge = false,
        string? at = null,
        float? yawDegrees = null) => CadCliHost.Guard(() =>
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (merge)
        {
            if (ext is not ".cadjson" and not ".json")
                throw new ArgumentException("import --merge accepts a .cadjson unit.");

            var dest = Path.GetFullPath(output);
            var session = File.Exists(dest)
                ? CadSession.Open(dest)
                : CadSession.Create(name ?? Path.GetFileNameWithoutExtension(dest));
            var point = ParseAt(at);
            session.MergeFrom(path, name, point.X, point.Y, point.Z, yawDegrees ?? 0f);
            return CadCliHost.SaveAndReport(session, dest, selected: null, json);
        }

        if (!string.IsNullOrWhiteSpace(at) || yawDegrees is not null)
            throw new ArgumentException("import --at and --yaw require --merge.");

        var imported = CadCliConvert.Load(path, output, name);
        if (!string.IsNullOrWhiteSpace(name) && ext is not ".stl" and not ".obj" and not ".step" and not ".stp")
            imported.Document.Name = name;
        return CadCliHost.SaveAndReport(imported, Path.GetFullPath(output), selected: null, json);
    });

    private static System.Numerics.Vector3 ParseAt(string? at)
    {
        if (string.IsNullOrWhiteSpace(at))
            return System.Numerics.Vector3.Zero;
        var parts = at.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 3)
            throw new ArgumentException("Point must be x,y,z.");
        return new System.Numerics.Vector3(
            float.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture),
            float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture),
            float.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture));
    }
}
