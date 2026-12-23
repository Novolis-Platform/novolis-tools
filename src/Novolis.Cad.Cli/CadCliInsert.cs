using Novolis.Cad.Query;

namespace Novolis.Cad.Cli;

internal static class CadCliInsert
{
    public static int Insert(
        string file,
        string from,
        string name,
        string? at,
        float? yawDegrees,
        string? output,
        bool json) => CadCliHost.Guard(() =>
    {
        var dest = CadCliHost.OutputPath(file, output);
        var session = CadCliHost.OpenOrCreate(file, createIfMissing: true);
        var point = ParseAt(at);
        session.Insert(dest, Path.GetFullPath(from), name, point.X, point.Y, point.Z, yawDegrees ?? 0f);
        return CadCliHost.SaveAndReport(session, dest, selected: null, json);
    });

    public static int Resolve(string file, string? output, bool json) => CadCliHost.Guard(() =>
    {
        var dest = CadCliHost.OutputPath(file, output);
        var session = CadSession.Open(file);
        session.ResolveInserts(file);
        return CadCliHost.SaveAndReport(session, dest, selected: null, json);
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
