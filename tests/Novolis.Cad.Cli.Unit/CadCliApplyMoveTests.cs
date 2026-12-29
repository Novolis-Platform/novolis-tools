using Novolis.Cad.Cli;
using Novolis.Cad.Query;
using Novolis.Cad.Query.Bodies;

namespace Novolis.Cad.Cli.Unit;

public sealed class CadCliApplyMoveTests
{
    [Test]
    public async Task BatchMovePreservesIdentityAndClassification()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cad-batch-move-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "model.cadjson");
            var session = CadSession.Create("batch");
            session.Add(Body.Box(1, 1, 1, "mount"), "mount");
            var entity = session.RequireRoot("mount");
            var id = entity.Id;
            entity.Tags = ["collar-part"];
            session.Save(path);
            var ops = Path.Combine(dir, "ops.json");
            await File.WriteAllTextAsync(ops, """[{"op":"move","name":"mount","z":-0.6}]""");
            await Assert.That(CadCliApply.Apply(path, ops, null, json: false)).IsEqualTo(0);
            var updated = CadSession.Open(path).RequireRoot("mount");
            await Assert.That(updated.Id).IsEqualTo(id);
            await Assert.That(updated.Tags!).Contains("collar-part");
            await Assert.That(updated.Center![2]).IsEqualTo(-.6f).Within(1e-5f);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
