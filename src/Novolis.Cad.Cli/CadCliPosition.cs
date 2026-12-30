using System.Globalization;
using System.Text.Json;
using Novolis.Cad.Primitives;
using Novolis.Cad.Query;

namespace Novolis.Cad.Cli;

internal static class CadCliPosition
{
    public static void Apply(CadDocument doc, string? assignments)
    {
        if (assignments == null) return;
        var instances = CadAssembly.Movable(doc).ToArray();
        var changes = new Dictionary<Guid, float>();
        foreach (var assignment in assignments.Split(',', StringSplitOptions.TrimEntries))
        {
            var pair = assignment.Split('=', 2, StringSplitOptions.TrimEntries);
            var matches = instances.Where(i => i.Name == pair[0] || i.Id.ToString() == pair[0]).ToArray();
            if (pair.Length != 2 || matches.Length != 1 ||
                !float.TryParse(pair[1].TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
                !float.IsFinite(value) || value < 0 || value > 100 || !changes.TryAdd(matches[0].Id, value))
                throw new ArgumentException("Expected a unique movable instance name or ID and 0..100 percent: " + assignment);
        }
        CadAssembly.SetPositions(doc, changes);
    }

    public static int Run(string file, string? assignments, bool json) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(file);
        Apply(session.Document, assignments);
        if (assignments != null) session.Save(file);
        var result = CadAssembly.Movable(session.Document).Select(i => new { i.Id, i.Name, Position = i.Position ?? 0 });
        if (json) Console.WriteLine(JsonSerializer.Serialize(result, CadCliHost.Json));
        else foreach (var i in result) Console.WriteLine($"{i.Name}={i.Position}%");
        return 0;
    });
}
