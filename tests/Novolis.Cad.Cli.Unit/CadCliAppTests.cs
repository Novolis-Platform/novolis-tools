using Novolis.Cad.Cli;
using Novolis.Cad.Query;

namespace Novolis.Cad.Cli.Unit;

public sealed class CadCliAppTests
{
    [Test]
    public async Task Describe_And_Export_Fixture()
    {
        var dir = Path.Combine(Path.GetTempPath(), "novolis-cad-cli-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var cad = Path.Combine(dir, "plate.cadjson");
            var stl = Path.Combine(dir, "plate.stl");
            var scene = Path.Combine(dir, "plate.nov3djson");
            var phys = Path.Combine(dir, "plate.cadphys.json");
            var png = Path.Combine(dir, "plate.png");
            var svg = Path.Combine(dir, "plate.svg");
            CadModel.Workplane(CadPlane.Xz).Box(0.08f, 0.01f, 0.06f).Save(cad);

            await Assert.That(CadCliApp.Describe(cad)).IsEqualTo(0);
            await Assert.That(CadCliApp.Export(cad, scene, phys, stl, png, svg)).IsEqualTo(0);
            await Assert.That(File.Exists(stl)).IsTrue();
            await Assert.That(File.Exists(scene)).IsTrue();
            await Assert.That(File.Exists(phys)).IsTrue();
            await Assert.That(File.Exists(png)).IsTrue();
            await Assert.That(File.Exists(svg)).IsTrue();
            await Assert.That(File.ReadAllText(stl)).Contains("facet normal");
            await Assert.That(File.ReadAllText(svg)).Contains("<polygon");
            await Assert.That(CadCliApp.Measure(cad, name: null, fluid: null, json: true)).IsEqualTo(0);
            await Assert.That(CadCliApp.Validate(cad, json: true)).IsEqualTo(0);
            var bom = Path.Combine(dir, "plate.csv");
            await Assert.That(CadCliApp.Export(
                cad, scene: null, phys: null, stl: null, png: null, svg: null, snapshot: null, name: null,
                orbit: null, elevation: null, aim: null, distance: null, size: null, json: false,
                bom: bom)).IsEqualTo(0);
            await Assert.That(File.ReadAllText(bom)).Contains("volumeM3");
            var spec = Path.Combine(dir, "plate.cadspec");
            await Assert.That(CadCliApp.CadSpec(specPath: null, model: null, json: true, emit: cad, output: spec)).IsEqualTo(0);
            await Assert.That(File.Exists(spec)).IsTrue();
            await Assert.That(CadCliApp.CadSpec(spec, model: cad, json: true, emit: null, output: null)).IsEqualTo(0);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Test]
    public async Task Run_GoldenScript()
    {
        var dir = Path.Combine(Path.GetTempPath(), "novolis-cad-cli-run-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var script = Path.Combine(dir, "plate.cs");
            var cad = Path.Combine(dir, "plate.cadjson");
            var stl = Path.Combine(dir, "plate.stl");
            var png = Path.Combine(dir, "plate.png");
            await File.WriteAllTextAsync(Path.Combine(dir, "NuGet.config"), """
                <?xml version="1.0" encoding="utf-8"?>
                <configuration>
                  <packageSources>
                    <clear />
                    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
                    <add key="github" value="https://nuget.pkg.github.com/Novolis-Platform/index.json" />
                  </packageSources>
                  <packageSourceMapping>
                    <packageSource key="github">
                      <package pattern="Novolis.*" />
                    </packageSource>
                    <packageSource key="nuget.org">
                      <package pattern="*" />
                    </packageSource>
                  </packageSourceMapping>
                </configuration>
                """);
            await File.WriteAllTextAsync(script, """
                #:property TargetFramework=net11.0
                #:property PublishAot=false
                #:property PackAsTool=false
                #:property ImplicitUsings=enable
                #:property Nullable=enable
                #:property ManagePackageVersionsCentrally=false
                #:package Novolis.Cad.Query@2027.0.*
                using Novolis.Cad.Query;

                return CadScript.Run(args, Build);

                static CadModel Build() =>
                    CadModel.Workplane(CadPlane.Xz)
                        .Box(0.080f, 0.010f, 0.060f)
                        .Faces(CadFace.PlusY)
                        .Workplane()
                        .Hole(0.008f)
                        .Model;
                """);

            var code = CadCliApp.Run(script, cad, stl, scene: null, phys: null, png, svg: null);
            await Assert.That(code).IsEqualTo(0);
            await Assert.That(File.Exists(cad)).IsTrue();
            await Assert.That(File.Exists(stl)).IsTrue();
            await Assert.That(File.Exists(png)).IsTrue();
            var describe = CadQuery.Describe(CadQuery.Load(cad));
            await Assert.That(describe).Contains("Boolean=1");
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
