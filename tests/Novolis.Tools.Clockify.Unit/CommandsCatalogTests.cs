using Novolis.Tools.Clockify.Cli;

namespace Novolis.Tools.Clockify.Unit;

public sealed class CommandsCatalogTests
{
    [Test]
    public async Task Catalog_ContainsCoreAgentCommands()
    {
        var names = CommandsCatalog.All.Select(c => c.Name).ToHashSet(StringComparer.Ordinal);
        await Assert.That(names.Contains("commands")).IsTrue();
        await Assert.That(names.Contains("doctor")).IsTrue();
        await Assert.That(names.Contains("timer start")).IsTrue();
        await Assert.That(names.Contains("timer stop")).IsTrue();
        await Assert.That(names.Contains("entries list")).IsTrue();
        await Assert.That(CommandsCatalog.All.All(c => !string.IsNullOrWhiteSpace(c.Usage))).IsTrue();
    }
}
