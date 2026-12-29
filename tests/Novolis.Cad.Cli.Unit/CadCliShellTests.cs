using Novolis.Cad.Cli;
using Novolis.Cad.Primitives;
using Novolis.Cad.Query;
using Novolis.Cad.Query.Bodies;

namespace Novolis.Cad.Cli.Unit;

public sealed class CadCliShellTests
{
    [Test]
    public async Task ExtendShellRejectsNonShellWithoutWritingOutput()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cad-shell-reject-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var input = Path.Combine(dir, "source.cadjson");
            var output = Path.Combine(dir, "result.cadjson");
            var session = CadSession.Create("not a shell");
            session.Add(Body.Box(4, 4, 4, "body"), "body");
            session.Add(Body.Box(2, 2, 2, "stock"), "stock");
            session.Save(input);
            await Assert.That(CadCliShape.ExtendShell(input, "body", "stock", output, json: true)).IsEqualTo(2);
            await Assert.That(File.Exists(output)).IsFalse();
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Test]
    public async Task ExtendShellLeavesInteriorOpenAndLinksToUnionStock()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cad-shell-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "source.cadjson");
            var result = Path.Combine(dir, "result.cadjson");
            var session = CadSession.Create("shell extension");
            session.Add(Body.Box(4, 4, 4, "body"), "body");
            var shell = CadFeatureAuthoring.AddShell(session.Document, session.RequireRoot("body").Id, 0.1f);
            session.Add(Body.Box(2, 2, 2, "stock").Move(1.8f, 0, 0), "stock");
            session.Save(path);

            await Assert.That(CadCliShape.ExtendShell(path, shell.Name!, "stock", result, json: true)).IsEqualTo(0);
            var actual = CadSession.Open(result);
            var extendedShell = actual.Document.Entities.Single(e => e.Id == shell.Id);
            var union = actual.Document.Entities.Single(e => e.Id == extendedShell.TargetId);
            await Assert.That(union.Kind).IsEqualTo("boolean");
            await Assert.That(extendedShell.SourceId).IsEqualTo(union.Id);
            await Assert.That(actual.Validate().Issues.Any(e => e.Code == "openMesh")).IsFalse();
            actual.Add(Body.Box(0.2f, 0.2f, 0.2f, "interior-probe"), "interior-probe");
            var gap = CadQuery.Joint(actual.Document, "body", "interior-probe");
            await Assert.That(gap.Hits).IsEqualTo(0);
            await Assert.That(gap.DistanceM).IsGreaterThan(1f);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
