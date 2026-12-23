using Novolis.Cad.Cli;
using Novolis.Cad.Primitives;
using Novolis.Cad.Query;

namespace Novolis.Cad.Cli.Unit;

public sealed class CadCliInsertTests
{
    [Test]
    public async Task InsertResolveAndMerge_PublishOneCadjson()
    {
        var dir = Path.Combine(Path.GetTempPath(), "novolis-cad-cli-insert-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var unit = Path.Combine(dir, "stall.cadjson");
            var parent = Path.Combine(dir, "cabin.cadjson");
            var merged = Path.Combine(dir, "merged.cadjson");
            CadModel.Workplane(CadPlane.Xz).Box(0.4f, 0.2f, 0.1f).Save(unit);
            await Assert.That(CadCliModel.New(parent, "cabin", json: false)).IsEqualTo(0);
            await Assert.That(CadCliInsert.Insert(parent, unit, "stall", "1,0,2", 90f, output: null, json: true)).IsEqualTo(0);

            var placed = CadQuery.Load(parent);
            await Assert.That(placed.Entities.Count(CadInsert.Is)).IsEqualTo(1);
            await Assert.That(placed.Entities.Single(CadInsert.Is).Source).IsEqualTo("stall.cadjson");

            await Assert.That(CadCliInsert.Resolve(parent, output: null, json: true)).IsEqualTo(0);
            var resolved = CadQuery.Load(parent);
            await Assert.That(resolved.Entities.Any(CadInsert.Is)).IsFalse();
            await Assert.That(resolved.Entities.Any(e => e.Name is not null && e.Name.StartsWith("stall/", StringComparison.Ordinal))).IsTrue();

            await Assert.That(CadCliImport.Import(unit, merged, "stall", json: true, merge: true, at: "0,0,0", yawDegrees: 0f)).IsEqualTo(0);
            var mergedDoc = CadQuery.Load(merged);
            await Assert.That(mergedDoc.Entities.Any(CadInsert.Is)).IsFalse();
            await Assert.That(mergedDoc.Entities.Any(e => e.Name is not null && e.Name.StartsWith("stall/", StringComparison.Ordinal))).IsTrue();
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
