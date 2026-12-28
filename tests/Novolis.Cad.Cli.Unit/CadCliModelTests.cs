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
            var sheets = Path.Combine(dir, "plate-sheets");
            await Assert.That(CadCliBlueprint.Export(cad, sheets, context: null, json: true)).IsEqualTo(2);
            await Assert.That(Directory.Exists(sheets) && Directory.EnumerateFiles(sheets, "*", SearchOption.AllDirectories).Any()).IsFalse();
            var describe = CadQuery.Describe(CadQuery.Load(cad));
            await Assert.That(describe).Contains("Hole=1");
            await Assert.That(CadCliApp.Find(cad, "Hole", "plate", json: true)).IsEqualTo(0);
            await Assert.That(CadCliApp.Validate(cad, json: true)).IsEqualTo(0);
            var opened = CadSession.Open(cad);
            await Assert.That(opened.RootNames()).Contains("plate");
            var report = opened.Validate();
            await Assert.That(report.ColliderCount).IsEqualTo(1);
            await Assert.That(report.Issues.Any(issue => issue.Code == "openMesh")).IsFalse();

            var drawing = Path.Combine(dir, "plate.svg");
            await Assert.That(CadCliDraw.Draw(cad, drawing, "front,top", "plate", "plate", json: false)).IsEqualTo(0);
            var svg = await File.ReadAllTextAsync(drawing);
            await Assert.That(svg).Contains("<svg");
            await Assert.That(svg).Contains("front");
            await Assert.That(svg).Contains("<line");

            var stl = Path.Combine(dir, "plate.stl");
            var png = Path.Combine(dir, "plate.png");
            await Assert.That(CadCliApp.Export(cad, scene: null, phys: null, stl, png, svg: drawing, snapshot: null, name: "plate", orbit: null, elevation: null, aim: null, distance: null, size: null, json: true)).IsEqualTo(0);
            await Assert.That(File.ReadAllText(stl)).Contains("facet normal");
            await Assert.That(File.ReadAllBytes(png)[..8]).IsEquivalentTo(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });

            await Assert.That(CadCliModel.Hole(cad, "plate", "top", 0.005f, null, 0.020f, 0.010f, null, null, json: true)).IsEqualTo(0);
            var twice = CadSession.Open(cad);
            await Assert.That(twice.RootNames()).Contains("plate");
            await Assert.That(twice.Document.Entities.Count(e => e.Kind == "hole")).IsEqualTo(2);
            await Assert.That(twice.Validate().Issues.Any(issue => issue.Code == "openMesh")).IsFalse();
            await Assert.That(CadCliApp.Validate(cad, json: true)).IsEqualTo(0);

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

            await Assert.That(CadCliModel.Mannequin(cad, "Pilot", "stand", 1.8f, 0.2f, 0f, 0f, 0f, null, null, json: true)).IsEqualTo(0);
            await Assert.That(CadCliModel.Pose(cad, "Pilot", "sit", "leftKnee=200", null, json: true)).IsEqualTo(0);
            var posed = CadSession.Open(cad);
            var pilot = posed.Rig("Pilot").Entity;
            await Assert.That(pilot.Kind).IsEqualTo("mannequin");
            await Assert.That(pilot.Mode).IsEqualTo("sit");
            await Assert.That(pilot.Joints!["leftKnee"]).IsEqualTo(140f);
            await Assert.That(posed.Validate().ColliderCount).IsEqualTo(2);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Test]
    public async Task Select_FiltersBySpaceLayerAndTag()
    {
        var dir = Path.Combine(Path.GetTempPath(), "novolis-cad-cli-select-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var cad = Path.Combine(dir, "unit.cadjson");
            await File.WriteAllTextAsync(cad, """
                {
                  "format": "novolis.cad",
                  "schemaVersion": 1,
                  "name": "CLI select",
                  "unitScaleMeters": 1,
                  "linearUnit": "meter",
                  "angleUnit": "radian",
                  "coordinateSystem": { "handedness": "right", "upAxis": "y", "forwardAxis": "z" },
                  "layers": [
                    { "id": "11111111-1111-4111-8111-000000000001", "name": "L1" },
                    { "id": "11111111-1111-4111-8111-000000000002", "name": "L2" }
                  ],
                  "entities": [
                    {
                      "id": "22222222-2222-4222-8222-000000000001",
                      "kind": "space",
                      "name": "UNIT-A",
                      "layerId": "11111111-1111-4111-8111-000000000001",
                      "height": 2.6,
                      "points": [[0, 0, 0], [4, 0, 0], [4, 0, 3], [0, 0, 3]]
                    },
                    {
                      "id": "33333333-3333-4333-8333-000000000001",
                      "kind": "opening",
                      "name": "UNIT-A-DOOR",
                      "layerId": "11111111-1111-4111-8111-000000000001",
                      "openingType": "door",
                      "height": 2.1,
                      "spaceIds": ["22222222-2222-4222-8222-000000000001"],
                      "tags": ["opening", "door", "open"],
                      "footprint": [[4, 0, 1], [4, 0, 2], [4.1, 0, 2], [4.1, 0, 1]]
                    },
                    {
                      "id": "33333333-3333-4333-8333-000000000002",
                      "kind": "opening",
                      "name": "OTHER-DOOR",
                      "layerId": "11111111-1111-4111-8111-000000000002",
                      "openingType": "door",
                      "height": 2.1,
                      "tags": ["opening", "door", "closed"],
                      "footprint": [[0, 3, 1], [0, 3, 2], [0.1, 3, 2], [0.1, 3, 1]]
                    }
                  ]
                }
                """);

            await Assert.That(CadCliApp.Select(cad, "UNIT-A", "L1", "door", null, null, null, false, json: true)).IsEqualTo(0);
            var selected = CadQuery.Select(
                CadQuery.Load(cad),
                new Novolis.Cad.Primitives.CadClassificationFilter
                {
                    IncludeSpaceNames = ["UNIT-A"],
                    IncludeLayerNames = ["L1"],
                    IncludeTags = ["door"],
                });
            await Assert.That(selected.Select(entity => entity.Name!).ToArray()).IsEquivalentTo(["UNIT-A-DOOR"]);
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

    [Test]
    public async Task ConvertObjStepAndDxf()
    {
        var dir = Path.Combine(Path.GetTempPath(), "novolis-cad-cli-convert-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var cad = Path.Combine(dir, "plate.cadjson");
            var obj = Path.Combine(dir, "plate.obj");
            var step = Path.Combine(dir, "plate.step");
            var back = Path.Combine(dir, "from-step.cadjson");
            await Assert.That(CadCliModel.Add(cad, "box", "plate", 0.04f, 0.02f, 0.01f, null, null, null, null, null, null, null, null, json: false)).IsEqualTo(0);
            await Assert.That(CadCliConvert.Convert(cad, obj, "plate", json: false)).IsEqualTo(0);
            await Assert.That(CadCliConvert.Convert(obj, step, "plate", json: false)).IsEqualTo(0);
            await Assert.That(CadCliImport.Import(step, back, "plate", json: false)).IsEqualTo(0);
            var session = CadSession.Open(back);
            await Assert.That(session.RootNames()).Contains("plate");
            await Assert.That(File.ReadAllText(step)).Contains("FACETED_BREP");
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Test]
    public async Task Render_SoftwareStillsFromHoledPlate()
    {
        var dir = Path.Combine(Path.GetTempPath(), "novolis-cad-cli-render-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var cad = Path.Combine(dir, "plate.cadjson");
            await Assert.That(CadCliModel.Add(cad, "box", "plate", 0.08f, 0.06f, 0.01f, null, null, null, null, null, null, null, null, json: true)).IsEqualTo(0);
            await Assert.That(CadCliModel.Hole(cad, "plate", "top", 0.008f, null, 0f, 0f, null, null, json: true)).IsEqualTo(0);
            var stills = Path.Combine(dir, "stills");
            await Assert.That(CadCliRender.Render(cad, stills, "preview", "software", "iso,front,top", "plate", json: true)).IsEqualTo(0);
            foreach (var name in new[] { "iso", "front", "top" })
            {
                var png = Path.Combine(stills, name + ".png");
                await Assert.That(File.Exists(png)).IsTrue();
                await Assert.That(File.ReadAllBytes(png)[..8]).IsEquivalentTo(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            }
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Test]
    public async Task Render_RaylibStillsFromHoledPlate()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var dir = Path.Combine(Path.GetTempPath(), "novolis-cad-cli-raylib-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var cad = Path.Combine(dir, "plate.cadjson");
            await Assert.That(CadCliModel.Add(cad, "box", "plate", 0.08f, 0.06f, 0.01f, null, null, null, null, null, null, null, null, json: true)).IsEqualTo(0);
            await Assert.That(CadCliModel.Hole(cad, "plate", "top", 0.008f, null, 0f, 0f, null, null, json: true)).IsEqualTo(0);
            var stills = Path.Combine(dir, "stills");
            await Assert.That(CadCliRender.Render(cad, stills, "preview", "raylib", "iso,front,top", "plate", json: true)).IsEqualTo(0);
            foreach (var name in new[] { "iso", "front", "top" })
            {
                var png = Path.Combine(stills, name + ".png");
                await Assert.That(File.Exists(png)).IsTrue();
                await Assert.That(File.ReadAllBytes(png)[..8]).IsEquivalentTo(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
                await Assert.That(new FileInfo(png).Length).IsGreaterThan(1000);
            }
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
