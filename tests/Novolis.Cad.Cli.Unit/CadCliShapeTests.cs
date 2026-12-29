using Novolis.Cad.Cli;
using Novolis.Cad.Primitives;
using Novolis.Cad.Query;

namespace Novolis.Cad.Cli.Unit;

public sealed class CadCliShapeTests
{
    [Test]
    public async Task LoftUsesOrderedProfilesAndMirrorCanKeepOriginal()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cad-shapes-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "shapes.cadjson");
            await Assert.That(CadCliModel.New(path, "shapes", false)).IsEqualTo(0);
            await Assert.That(CadCliShape.Profile(path, "aft", "-1,-1,0;1,-1,0;1,1,0;-1,1,0", null, false)).IsEqualTo(0);
            await Assert.That(CadCliShape.Profile(path, "bow", "-0.5,-0.5,3;0.5,-0.5,3;0.5,0.5,3;-0.5,0.5,3", null, false)).IsEqualTo(0);
            var empty = CadSession.Open(path);
            empty.Document.Entities.Add(new CadEntity { Name = "empty", Kind = "sketch" });
            empty.Save(path);
            await Assert.That(CadCliModel.Loft(path, "invalid", "aft,empty", null, false)).IsEqualTo(2);
            await Assert.That(CadSession.Open(path).Document.Entities.Any(e => e.Name == "invalid")).IsFalse();
            await Assert.That(CadCliModel.Loft(path, "hull", "aft,bow", null, false)).IsEqualTo(0);
            var doc = CadSession.Open(path);
            await Assert.That(doc.Solid("hull").Volume).IsGreaterThan(0.1f);
            var mesh = CadQuery.Live(doc.Document, "hull");
            var directions = new Dictionary<(int, int), int>();
            for (var i = 0; i < mesh.Indices.Length; i += 3)
            {
                AddEdge(mesh.Indices[i], mesh.Indices[i + 1]);
                AddEdge(mesh.Indices[i + 1], mesh.Indices[i + 2]);
                AddEdge(mesh.Indices[i + 2], mesh.Indices[i]);
            }
            await Assert.That(directions.Values.All(value => value == 0)).IsTrue();
            await Assert.That(CadCliModel.Add(path, "box", "port", 1, 1, 1, null, null, null, -2, 0, 0, null, null, false)).IsEqualTo(0);
            await Assert.That(CadCliModel.Mirror(path, "port", "yz", null, false, "starboard")).IsEqualTo(0);
            doc = CadSession.Open(path);
            await Assert.That(doc.Solid("port").Bounds.Center.X).IsEqualTo(-2f).Within(0.001f);
            await Assert.That(doc.Solid("starboard").Bounds.Center.X).IsEqualTo(2f).Within(0.001f);
            await Assert.That(CadCliModel.Mirror(path, "port", "yz", null, false, "starboard")).IsEqualTo(2);
            void AddEdge(int a, int b)
            {
                var key = a < b ? (a, b) : (b, a);
                directions[key] = directions.GetValueOrDefault(key) + (a < b ? 1 : -1);
            }
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Test]
    public async Task SmoothKeepsBoundaryAndRejectsInvalidTopology()
    {
        var mesh = new CadEntity
        {
            Kind = "mesh", MeshVertices = [[-1, -1, 0], [1, -1, 0], [1, 1, 0], [-1, 1, 0], [0, 0, 0.8f]],
            MeshIndices = [0, 1, 4, 1, 2, 4, 2, 3, 4, 3, 0, 4],
        };
        CadMeshSmoothing.Smooth(mesh, 4, 0.4f);
        await Assert.That(mesh.MeshVertices![0][0]).IsEqualTo(-1f);
        await Assert.That(mesh.MeshVertices[4][2]).IsLessThan(0.8f);
        await Assert.That(mesh.MeshIndices!.Count).IsEqualTo(12);
        CadMeshSubdivision.Subdivide(mesh, 1);
        await Assert.That(mesh.MeshIndices!.Count).IsEqualTo(48);
        await Assert.That(mesh.MeshVertices![0][0]).IsEqualTo(-1f);
        mesh.MeshVertices = [[-1, -1, 0], [1, -1, 0], [1, 1, 0], [-1, 1, 0], [0, 0, 0.4f]];
        mesh.MeshIndices = [0, 1, 4, 1, 2, 4, 2, 3, 4, 3, 0, 4];
        mesh.MeshIndices.AddRange([0, 1, 3]);
        mesh.MeshIndices.AddRange([0, 1, 2]);
        var before = mesh.MeshVertices[4][2];
        await Assert.That(() => CadMeshSmoothing.Smooth(mesh, 1, 0.3f)).Throws<ArgumentException>();
        await Assert.That(mesh.MeshVertices[4][2]).IsEqualTo(before);
    }

    [Test]
    public async Task SubdivisionPreservesSharpCornersWhenRequested()
    {
        var mesh = new CadEntity
        {
            Kind = "mesh", MeshVertices = [[1, 1, 1], [-1, -1, 1], [-1, 1, -1], [1, -1, -1]],
            MeshIndices = [0, 2, 1, 0, 1, 3, 0, 3, 2, 1, 2, 3],
        };
        CadMeshSubdivision.Subdivide(mesh, 1, 60f);
        CadMeshSmoothing.Smooth(mesh, 1, 0.3f, 60f);
        await Assert.That(mesh.MeshIndices!.Count).IsEqualTo(48);
        await Assert.That(mesh.MeshVertices![0][0]).IsEqualTo(1f);
        await Assert.That(mesh.MeshVertices[0][1]).IsEqualTo(1f);
        await Assert.That(mesh.MeshVertices[0][2]).IsEqualTo(1f);
    }

    [Test]
    public async Task WrapEnclosesSelectedSolidsWithClearance()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cad-wrap-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "wrap.cadjson");
            await Assert.That(CadCliModel.Add(path, "box", "equipment", 2, 3, 1, null, null, null, 4, 0, 0, null, null, false)).IsEqualTo(0);
            await Assert.That(CadCliShape.Wrap(path, "envelope", "equipment", 0.25f, 0.10f, null, false)).IsEqualTo(0);
            var session = CadSession.Open(path);
            var equipment = session.Solid("equipment").Bounds;
            var shell = session.Solid("envelope").Bounds;
            await Assert.That(equipment.Min.X - shell.Min.X).IsGreaterThanOrEqualTo(0.35f);
            await Assert.That(shell.Max.Y - equipment.Max.Y).IsGreaterThanOrEqualTo(0.35f);
            await Assert.That(session.Validate().Issues.Any(i => i.Name == "envelope" || i.OtherName == "envelope")).IsFalse();
            await Assert.That(CadQuery.Joint(session.Document, "equipment", "envelope").DistanceM).IsGreaterThanOrEqualTo(0.25f);
            await Assert.That(CadCliShape.Wrap(path, "bad", "equipment", -0.1f, 0.1f, null, false)).IsEqualTo(2);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Test]
    public async Task SmoothDoesNotSaveAProtectedIntersection()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cad-smooth-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "mesh.cadjson");
            var output = Path.Combine(dir, "must-not-exist.cadjson");
            var session = CadSession.Create("mesh");
            session.Document.Entities.Add(new CadEntity
            {
                Name = "skin", Kind = "mesh", MeshVertices = [[-1, -1, 0], [1, -1, 0], [1, 1, 0], [-1, 1, 0], [0, 0, 0.2f]],
                MeshIndices = [0, 1, 4, 1, 2, 4, 2, 3, 4, 3, 0, 4],
            });
            session.Add(Novolis.Cad.Query.Bodies.Body.Box(0.5f, 0.5f, 0.5f, "equipment"), "equipment");
            session.Save(path);
            await Assert.That(CadCliShape.Smooth(path, "skin", 1, 0.1f, 0, 0f, "equipment", 0f, output, false)).IsEqualTo(2);
            await Assert.That(File.Exists(output)).IsFalse();
            await Assert.That(CadSession.Open(path).Document.Entities.Single(e => e.Name == "skin").MeshVertices![4][2]).IsEqualTo(0.2f);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
