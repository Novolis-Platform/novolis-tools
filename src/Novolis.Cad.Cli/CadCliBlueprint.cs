using Novolis.Cad.Blueprint;
using Novolis.Cad.Query;

namespace Novolis.Cad.Cli;

internal static class CadCliBlueprint
{
    public static int Export(
        string file,
        string outputDir,
        string? context,
        bool json,
        Novolis.Cad.Primitives.CadClassificationFilter? classification = null) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(file);
        var document = session.Document;
        if (classification is { IsEmpty: false })
        {
            document = CadQuery.Load(file);
            var keep = Novolis.Cad.Primitives.CadClassificationQuery.SelectIds(document, classification);
            document.Entities.RemoveAll(entity => !keep.Contains(entity.Id));
        }

        var result = CadBlueprintExporter.Export(document, new CadBlueprintExportOptions
        {
            OutputDirectory = Path.GetFullPath(outputDir),
            FileStem = Path.GetFileNameWithoutExtension(file),
            ContextOverride = context,
            CadDocumentHref = Path.GetFileName(file),
            FailOnError = false,
        });
        if (json)
        {
            Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new
            {
                result.Ok,
                outputDir = Path.GetFullPath(outputDir),
                diagnostics = result.Diagnostics.Select(d => d.ToString()),
            }, CadCliHost.Json));
        }
        else
        {
            Console.WriteLine(result.Ok ? $"blueprint={Path.GetFullPath(outputDir)}" : result.FormatDiagnostics());
        }

        return result.Ok ? 0 : 2;
    });
}
