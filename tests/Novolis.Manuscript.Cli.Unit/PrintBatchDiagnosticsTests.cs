using Novolis.Manuscript.Cli;

namespace Novolis.Manuscript.Cli.Unit;

public sealed class PrintBatchDiagnosticsTests
{
    [Test]
    public async Task All_exports_recovered_fence_and_tall_code_targets()
    {
        var root = CreateWorkspace();
        var diagnosticsPath = Path.Combine(root, "diagnostics.jsonl");
        try
        {
            var exit = PrintCommands.Run(
            [
                "--workspace", root,
                "--all",
                "--diagnostics", diagnosticsPath,
            ]);

            await Assert.That(exit).IsEqualTo(0);
            await Assert.That(File.Exists(Path.Combine(root, "out", "good-book", "good-book.pdf"))).IsTrue();
            await Assert.That(File.Exists(Path.Combine(root, "out", "bad-fence", "bad-fence.pdf"))).IsTrue();
            await Assert.That(File.Exists(Path.Combine(root, "out", "demo-series", "reference.pdf"))).IsTrue();

            // Recovered unclosed fence is a warning, not a fatal diagnostic file entry.
            if (File.Exists(diagnosticsPath))
            {
                var lines = await File.ReadAllLinesAsync(diagnosticsPath);
                await Assert.That(lines.Any(static line =>
                    line.Contains("\"severity\":true", StringComparison.OrdinalIgnoreCase)
                    || line.Contains("section-too-large", StringComparison.Ordinal))).IsFalse();
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    static string CreateWorkspace()
    {
        var root = Path.Combine(Path.GetTempPath(), $"ms-cli-batch-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);

        var good = Path.Combine(root, "content", "books", "good-book", "chapters");
        Directory.CreateDirectory(good);
        File.WriteAllText(Path.Combine(root, "content", "books", "good-book", "book.yaml"), "title: Good Book\n");
        File.WriteAllText(Path.Combine(good, "001.md"), "# Good\n\nA short valid chapter.\n");

        var bad = Path.Combine(root, "content", "books", "bad-fence", "chapters");
        Directory.CreateDirectory(bad);
        File.WriteAllText(Path.Combine(root, "content", "books", "bad-fence", "book.yaml"), "title: Bad Fence\n");
        File.WriteAllText(
            Path.Combine(bad, "001.md"),
            """
            # Broken Fence

            ```csharp
            var x = 1;
            """);

        var series = Path.Combine(root, "content", "series", "demo-series");
        var seriesBook = Path.Combine(series, "books", "placeholder", "chapters");
        Directory.CreateDirectory(seriesBook);
        File.WriteAllText(Path.Combine(series, "series.yaml"), "id: demo-series\nname: Demo Series\n");
        File.WriteAllText(Path.Combine(series, "books", "placeholder", "book.yaml"), "title: Placeholder\n");
        File.WriteAllText(Path.Combine(seriesBook, "001.md"), "# Placeholder\n\nBody.\n");

        var refs = Path.Combine(series, "References");
        Directory.CreateDirectory(refs);
        var fenceBody = string.Join('\n', Enumerable.Repeat("line of code that will not fit", 400));
        File.WriteAllText(
            Path.Combine(refs, "huge.md"),
            "# Huge\n\n```text\n" + fenceBody + "\n```\n");

        return root;
    }
}
