using System.Numerics;
using Novolis.Cad.Cli;
using Novolis.Cad.Primitives;

namespace Novolis.Cad.Cli.Unit;

public sealed class CadUniformScaleTests
{
    [Test]
    public async Task ScaleAboutPivotPreservesIndividualPartsAndMetadata()
    {
        var mesh = new CadEntity
        {
            Kind = "mesh", Name = "leaf", Color = [0.2f, 0.3f, 0.4f],
            MeshVertices = [[3, 1, 1], [1, 3, 1], [1, 1, 3]], MeshIndices = [0, 1, 2],
        };
        var box = new CadEntity { Kind = "box", Name = "lock", Center = [3, 5, 7], HalfExtents = [2, 4, 6] };
        var id = mesh.Id;
        var document = new CadDocument { Entities = [mesh, box] };

        CadUniformScale.Apply(document, 0.5f, Vector3.One);

        await Assert.That(document.Entities.Count).IsEqualTo(2);
        await Assert.That(mesh.Id).IsEqualTo(id);
        await Assert.That(mesh.Name).IsEqualTo("leaf");
        await Assert.That(mesh.Color![0]).IsEqualTo(0.2f);
        await Assert.That(mesh.MeshVertices![0][0]).IsEqualTo(2f).Within(1e-6f);
        await Assert.That(mesh.MeshVertices[1][1]).IsEqualTo(2f).Within(1e-6f);
        await Assert.That(box.Center![0]).IsEqualTo(2f).Within(1e-6f);
        await Assert.That(box.Center[1]).IsEqualTo(3f).Within(1e-6f);
        await Assert.That(box.Center[2]).IsEqualTo(4f).Within(1e-6f);
        await Assert.That(box.HalfExtents![2]).IsEqualTo(3f).Within(1e-6f);
    }

    [Test]
    public async Task UnsupportedEntityLeavesAllGeometryUnchanged()
    {
        var mesh = new CadEntity { Kind = "mesh", MeshVertices = [[2, 0, 0]], MeshIndices = [0, 0, 0] };
        var linked = new CadEntity { Kind = "insert", Source = "part.cadjson" };
        var document = new CadDocument { Entities = [mesh, linked] };
        await Assert.That(() => CadUniformScale.Apply(document, 0.5f, Vector3.Zero)).Throws<InvalidOperationException>();
        await Assert.That(mesh.MeshVertices![0][0]).IsEqualTo(2f);
    }

    [Test]
    public async Task InvalidFactorsAndNonFiniteCoordinatesAreRejectedBeforeMutation()
    {
        var box = new CadEntity { Kind = "box", Center = [1, 2, 3], HalfExtents = [1, 1, 1] };
        var invalid = new CadEntity { Kind = "mesh", MeshVertices = [[float.NaN, 0, 0]], MeshIndices = [0, 0, 0] };
        var document = new CadDocument { Entities = [box, invalid] };
        await Assert.That(() => CadUniformScale.Apply(document, 0, Vector3.Zero)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => CadUniformScale.Apply(document, 0.5f, Vector3.Zero)).Throws<InvalidOperationException>();
        await Assert.That(box.Center![0]).IsEqualTo(1f);
    }
}
