using Novolis.Astro.Catalog.Data;
using Novolis.Astro.Tool.Catalog;
using Novolis.Astro.Tool.Ftl;

namespace Novolis.Astro.Tool.Unit;

public sealed class AstroToolTests
{
    [Test]
    public async Task CatalogPackResolver_ParsesFriendlyNames()
    {
        await Assert.That(CatalogPackResolver.TryParse("hyg-full-150pc", out var pack)).IsTrue();
        await Assert.That(pack).IsEqualTo(CatalogPackId.HygFull150pc);
        await Assert.That(CatalogPackResolver.Name(pack)).IsEqualTo("hyg-full-150pc");
        await Assert.That(CatalogPackResolver.TryParse("not-a-pack", out _)).IsFalse();
        await Assert.That(CatalogPackResolver.All.Count).IsGreaterThan(0);
    }

    [Test]
    public async Task FtlCalculator_ReturnsPositiveTimeForAHop()
    {
        var result = FtlCalculator.Calculate([4.2]);
        await Assert.That(result.TotalHours).IsGreaterThan(0);
        await Assert.That(result.TotalDistanceLy).IsEqualTo(4.2);
    }
}
