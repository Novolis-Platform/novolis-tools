using Novolis.Documents;
using Novolis.Markup.Markdown.Documents;
using Novolis.Math.Measure;

namespace Novolis.Tools.MarkdownPdf;

/// <summary>Named preset that builds <see cref="MarkdownPagedExportOptions"/>.</summary>
/// <param name="Id">Stable theme id (CLI <c>--theme</c>).</param>
/// <param name="DisplayName">Short label for <c>themes</c> listing.</param>
/// <param name="Description">One-line description.</param>
/// <param name="CreateOptions">Factory from convert request → export options.</param>
public sealed record MarkdownPdfTheme(
    string Id,
    string DisplayName,
    string Description,
    Func<MarkdownPdfConvertRequest, MarkdownPagedExportOptions> CreateOptions);
