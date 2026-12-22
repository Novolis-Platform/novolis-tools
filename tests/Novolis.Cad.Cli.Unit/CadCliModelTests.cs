using Novolis.Cad.Cli;
using Novolis.Cad.Query;

namespace Novolis.Cad.Cli.Unit;

public sealed class CadCliModelTests
{
    [Test]
    public async Task AddHoleDrawAndApply()
    {
        var dir = Path.Combine(Path.GetTempPath(), "novolis-cad-cli-model-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var cad = Path.Combine(dir, "plate.cadjson");
            await Assert.That(CadCliModel.Add(cad, "box", "plate", 0.08f, 0.06f, 0.01f, null, null, null, null, null, null, null, null, json: true)).IsEqualTo(0);
            await Assert.That(CadCliModel.Hole(cad, "plate", "top", 0.008f, null, 0f, 0f, null, null, json: true)).IsEqualTo(0);
            var describe = CadQuery.Describe(CadQuery.Load(cad));
            await Assert.That(describe).Contains("Boolean=1");

            var drawing = Path.Combine(dir, "plate.svg");
            await Assert.That(CadCliDraw.Draw(cad, drawing, "front,top", "plate", "plate", json: false)).IsEqualTo(0);
            var svg = await File.ReadAllTextAsync(drawing);
            await Assert.That(svg).Contains("<svg");
            await Assert.That(svg).Contains("front");
            await Assert.That(svg).Contains("<line");

            var ops = Path.Combine(dir, "ops.json");
            await File.WriteAllTextAsync(ops, """
                [
                  { "op": "add", "shape": "cylinder", "name": "pin", "diameter": 0.012, "height": 0.02, "x": 0.06 },
                  { "op": "move", "name": "pin", "y": 0.01 }
                ]
                """);
            await Assert.That(CadCliApply.Apply(cad, ops, null, json: true)).IsEqualTo(0);
            var session = CadSession.Open(cad);
            await Assert.That(session.RootNames()).Contains("plate");
            await Assert.That(session.RootNames()).Contains("pin");
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Test]
    public async Task ImportStlAndExportSnapshot()
    {
        var dir = Path.Combine(Path.GetTempPath(), "novolis-cad-cli-import-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var source = Path.Combine(dir, "box.cadjson");
            var stl = Path.Combine(dir, "box.stl");
            var imported = Path.Combine(dir, "imported.cadjson");
            await Assert.That(CadCliModel.Add(source, "box", "box", 0.02f, 0.01f, 0.01f, null, null, null, null, null, null, null, null, json: false)).IsEqualTo(0);
            await Assert.That(CadCliApp.Export(source, null, null, stl, null, null)).IsEqualTo(0);
            await Assert.That(CadCliImport.Import(stl, imported, "box", json: false)).IsEqualTo(0);
            var host = Path.Combine(dir, "host.cadjson");
            await Assert.That(CadCliModel.Add(host, "box", "plate", 0.04f, 0.02f, 0.01f, null, null, null, null, null, null, null, null, json: false)).IsEqualTo(0);
            await Assert.That(CadCliImport.Import(stl, host, "scan", json: false)).IsEqualTo(0);
            var merged = CadSession.Open(host);
            await Assert.That(merged.RootNames()).Contains("plate");
            await Assert.That(merged.RootNames()).Contains("scan");
            var snapshot = Path.Combine(dir, "sheet.png");
            await Assert.That(CadCliApp.Export(imported, null, null, null, null, null, snapshot, "box", 45f, 45f, null, null, null, json: false)).IsEqualTo(0);
            await Assert.That(File.Exists(snapshot)).IsTrue();
            await Assert.That(new FileInfo(snapshot).Length).IsGreaterThan(200);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
