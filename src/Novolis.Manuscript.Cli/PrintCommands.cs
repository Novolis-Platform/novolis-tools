using System.Text;
using Novolis.Manuscript;
using Novolis.Manuscript.Export.Pdf;

namespace Novolis.Manuscript.Cli;

public static class PrintCommands
{
    public static int Run(string[] args)
    {
        var opts = PrintCliOptions.Parse(args);
        if (opts.Help)
        {
            PrintHelp();
            return 0;
        }

        if (!ManuscriptWorkspace.TryOpen(opts.Workspace ?? Directory.GetCurrentDirectory(), out var ws) || ws is null)
            throw new InvalidOperationException("Not a manuscript workspace.");

        var passed = new List<string>();
        var failed = new List<string>();
        var diagnostics = new List<PrintDiagnostic>();
        var printBooks = !opts.Reference || opts.All;
        var printReferences = opts.Reference || opts.All;

        if (printBooks)
            PrintBooks(ws, opts, passed, failed, diagnostics);

        if (printReferences)
            PrintReferences(ws, opts, passed, failed, diagnostics);

        WriteDiagnosticsFile(opts.DiagnosticsPath, diagnostics);
        WriteSummary(passed, failed, diagnostics);

        return failed.Count > 0 ? 1 : 0;
    }

    static void PrintBooks(
        ManuscriptWorkspace ws,
        PrintCliOptions opts,
        List<string> passed,
        List<string> failed,
        List<PrintDiagnostic> diagnostics)
    {
        var books = new List<BookInfo>();
        if (!string.IsNullOrWhiteSpace(opts.Book))
        {
            books.Add(ws.Catalog.FindBook(ws.ContentRoot, opts.Series, opts.Book)
                      ?? throw new FileNotFoundException($"Book not found: {opts.Series}/{opts.Book}"));
        }
        else
        {
            books.AddRange(ws.Catalog.Load(ws.ContentRoot).SelectMany(s => s.Books));
            books.AddRange(ws.Catalog.LoadStandaloneBooks(ws.ContentRoot));
        }

        foreach (var book in books)
        {
            var seriesId = book.SeriesId ?? "books";
            var outDir = string.Equals(seriesId, "books", StringComparison.OrdinalIgnoreCase)
                ? Path.Combine(ws.ContentRoot, "out", book.Id)
                : Path.Combine(ws.ContentRoot, "out", seriesId, book.Id);
            var seriesTitle = opts.Series is null
                ? null
                : ws.Catalog.Load(ws.ContentRoot).FirstOrDefault(s => s.Id == seriesId)?.Title;
            var targetLabel = $"book:{book.Id}";
            var written = new List<string>();
            try
            {
                var paths = BookPrintExporter.ExportBookFolder(
                    book.DirectoryPath,
                    outDir,
                    seriesId,
                    book.Id,
                    new BookPrintOptions
                    {
                        DebugMode = opts.Debug,
                        PrintSettingsPath = opts.PrintSettings,
                        SeriesTitle = seriesTitle,
                        PdfOutput = opts.PdfOutput,
                    });
                RememberBookArtifacts(written, paths, outDir, book.Id, opts.PdfOutput);

                if (opts.PdfOutput is BookPdfOutput.Combine or BookPdfOutput.Both)
                    Console.WriteLine($"PDF: {paths.PdfPath}");
                if (opts.PdfOutput is BookPdfOutput.Chapters or BookPdfOutput.Both)
                    Console.WriteLine($"Chapter PDFs: {Path.Combine(outDir, book.Id + "-chapters")}");

                if (opts.PdfOutput is BookPdfOutput.Combine or BookPdfOutput.Both)
                {
                    var mdPaths = Novolis.Manuscript.Export.Markdown.ManuscriptMarkdownExporter.ExportBook(
                        book,
                        outDir,
                        new Novolis.Manuscript.Export.Markdown.ManuscriptMarkdownExportOptions
                        {
                            AuthorMode = opts.Debug,
                            SeriesTitle = seriesTitle,
                        });
                    written.Add(mdPaths.ReaderMarkdownPath);
                    Console.WriteLine($"Markdown: {mdPaths.ReaderMarkdownPath}");
                }

                passed.Add(targetLabel);
            }
            catch (Exception ex)
            {
                failed.Add(targetLabel);
                var before = diagnostics.Count;
                CollectException(diagnostics, ex, book.Id, "book");
                DeleteArtifacts(written);
                DeleteArtifacts(
                [
                    Path.Combine(outDir, book.Id + ".pdf"),
                    Path.Combine(outDir, book.Id + ".md"),
                    Path.Combine(outDir, book.Id + ".html"),
                    Path.Combine(outDir, book.Id + ".txt"),
                    Path.Combine(outDir, book.Id + "-chapters"),
                ]);
                ReportFailure(targetLabel, diagnostics.Skip(before).ToList());
            }
        }
    }

    static void PrintReferences(
        ManuscriptWorkspace ws,
        PrintCliOptions opts,
        List<string> passed,
        List<string> failed,
        List<PrintDiagnostic> diagnostics)
    {
        var seriesList = string.IsNullOrWhiteSpace(opts.Series)
            ? ws.Catalog.Load(ws.ContentRoot).ToList()
            : [ws.Catalog.Load(ws.ContentRoot)
                .FirstOrDefault(s => s.Id.Equals(opts.Series, StringComparison.OrdinalIgnoreCase))
               ?? throw new FileNotFoundException($"Series not found: {opts.Series}")];

        foreach (var series in seriesList)
        {
            var refsDir = Path.Combine(series.DirectoryPath, "References");
            if (!Directory.Exists(refsDir))
                refsDir = Path.Combine(series.DirectoryPath, "references");
            if (!Directory.Exists(refsDir))
            {
                Console.WriteLine($"Skipping reference (no References/): {series.Id}");
                continue;
            }

            var outDir = Path.Combine(ws.ContentRoot, "out", series.Id);
            ExportReferenceTarget(
                refsDir,
                outDir,
                series.Id,
                series.Title,
                $"reference:{series.Id}",
                passed,
                failed,
                diagnostics);
        }

        foreach (var book in ws.Catalog.LoadStandaloneBooks(ws.ContentRoot))
        {
            var refsDir = Path.Combine(book.DirectoryPath, "References");
            if (!Directory.Exists(refsDir))
                continue;
            var outDir = Path.Combine(ws.ContentRoot, "out", book.Id);
            ExportReferenceTarget(
                refsDir,
                outDir,
                book.Id,
                book.Title + " Reference",
                $"reference:{book.Id}",
                passed,
                failed,
                diagnostics);
        }
    }

    static void ExportReferenceTarget(
        string refsDir,
        string outDir,
        string id,
        string title,
        string targetLabel,
        List<string> passed,
        List<string> failed,
        List<PrintDiagnostic> diagnostics)
    {
        var written = new List<string>();
        try
        {
            var paths = ReferenceManualExporter.Export(refsDir, outDir, id, title);
            written.Add(paths.PdfPath);
            written.Add(paths.MarkdownPath);
            written.Add(paths.HtmlPath);
            written.Add(paths.TextPath);
            Console.WriteLine($"Reference PDF: {paths.PdfPath}");
            passed.Add(targetLabel);
        }
        catch (Exception ex)
        {
            failed.Add(targetLabel);
            var before = diagnostics.Count;
            CollectException(diagnostics, ex, id, "reference");
            DeleteArtifacts(written);
            DeleteArtifacts(
            [
                Path.Combine(outDir, "reference.pdf"),
                Path.Combine(outDir, "reference.md"),
                Path.Combine(outDir, "reference.html"),
                Path.Combine(outDir, "reference.txt"),
                Path.Combine(outDir, id + ".pdf"),
                Path.Combine(outDir, id + ".md"),
                Path.Combine(outDir, id + ".html"),
                Path.Combine(outDir, id + ".txt"),
            ]);
            ReportFailure(targetLabel, diagnostics.Skip(before).ToList());
        }
    }

    static void RememberBookArtifacts(
        List<string> written,
        BookPrintPaths paths,
        string outDir,
        string bookId,
        BookPdfOutput pdfOutput)
    {
        written.Add(paths.MarkdownPath);
        written.Add(paths.HtmlPath);
        written.Add(paths.TextPath);
        written.Add(paths.PdfPath);
        if (pdfOutput is BookPdfOutput.Chapters or BookPdfOutput.Both)
            written.Add(Path.Combine(outDir, bookId + "-chapters"));
    }

    static void CollectException(
        List<PrintDiagnostic> diagnostics,
        Exception ex,
        string targetId,
        string targetKind)
    {
        if (ex is ManuscriptPrintException print)
        {
            diagnostics.AddRange(print.Diagnostics);
            return;
        }

        diagnostics.Add(new PrintDiagnostic(
            "print-failed",
            targetId,
            targetKind,
            ex.Message));
    }

    static void ReportFailure(string targetLabel, IReadOnlyList<PrintDiagnostic> forTarget)
    {
        if (forTarget.Count == 0)
        {
            Console.Error.WriteLine($"ERROR: {targetLabel} failed.");
            return;
        }

        foreach (var d in forTarget)
            Console.Error.WriteLine(FormatHuman(d));
    }

    static string FormatHuman(PrintDiagnostic d)
    {
        var sb = new StringBuilder();
        sb.Append('[').Append(d.Code).Append("] ");
        sb.Append(d.TargetKind).Append(' ').Append(d.TargetId);
        if (!string.IsNullOrWhiteSpace(d.Path))
            sb.Append(' ').Append(d.Path);
        if (d.StartLine is int start)
        {
            sb.Append(' ');
            sb.Append(d.EndLine is int end && end != start ? $"L{start}-{end}" : $"L{start}");
        }
        else if (d.BlockIndex is int index)
            sb.Append(" block#").Append(index);
        if (!string.IsNullOrWhiteSpace(d.Heading))
            sb.Append(" heading=").Append(d.Heading);
        if (!string.IsNullOrWhiteSpace(d.BlockKind))
            sb.Append(' ').Append(d.BlockKind);
        if (d.MeasuredHeightPt is float measured)
            sb.Append(" measured=").Append(measured.ToString("0.##")).Append("pt");
        if (d.PageBodyHeightPt is float pageBody)
            sb.Append(" page-body=").Append(pageBody.ToString("0.##")).Append("pt");
        if (d.RemainingHeightPt is float remaining)
            sb.Append(" remaining=").Append(remaining.ToString("0.##")).Append("pt");
        sb.Append(": ").Append(d.Message);
        return sb.ToString();
    }

    static void WriteDiagnosticsFile(string? path, IReadOnlyList<PrintDiagnostic> diagnostics)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;
        var full = Path.GetFullPath(path);
        var dir = Path.GetDirectoryName(full);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        File.WriteAllLines(full, diagnostics.Select(static d => d.ToJsonLine()));
    }

    static void WriteSummary(
        IReadOnlyList<string> passed,
        IReadOnlyList<string> failed,
        IReadOnlyList<PrintDiagnostic> diagnostics)
    {
        Console.WriteLine();
        Console.WriteLine($"Print summary: {passed.Count} passed, {failed.Count} failed, {diagnostics.Count} error(s).");
        if (passed.Count > 0)
            Console.WriteLine("  passed: " + string.Join(", ", passed));
        if (failed.Count > 0)
            Console.Error.WriteLine("  failed: " + string.Join(", ", failed));
    }

    static void DeleteArtifacts(IEnumerable<string> paths)
    {
        foreach (var path in paths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
                else if (Directory.Exists(path))
                    Directory.Delete(path, recursive: true);
            }
            catch
            {
                // Best-effort cleanup of partial release artifacts.
            }
        }
    }

    static void PrintHelp()
    {
        Console.WriteLine("""
            novolis-manuscript print [options]

              (default) / --combine   One combined PDF per book
              --chapters              Chapter PDFs only ({bookId}-chapters/)
              --both                  Combined PDF and chapter folder
              --combine --chapters    Same as --both
              --series ID --book ID   Print one book
              --reference --series ID Print series reference manual
              --all                   Print books and reference manuals
              --diagnostics PATH      Write JSONL diagnostics for CI
              --print-settings PATH
              --debug
              --workspace PATH
            """);
    }
}
