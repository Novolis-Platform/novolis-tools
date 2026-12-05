using Novolis.Documents;
using Novolis.Markup.Markdown.Documents;
using Novolis.Math.Measure;

namespace Novolis.Tools.MarkdownPdf;

/// <summary>Inputs that themes combine with their presets.</summary>
public sealed class MarkdownPdfConvertRequest
{
    /// <summary>Document title (falls back to theme / inferred H1).</summary>
    public string? Title { get; init; }

    /// <summary>Author line.</summary>
    public string? Author { get; init; }

    /// <summary>Subtitle.</summary>
    public string? Subtitle { get; init; }

    /// <summary>Series line.</summary>
    public string? Series { get; init; }

    /// <summary>Rights line.</summary>
    public string? Rights { get; init; }

    /// <summary>Emit a first/title page.</summary>
    public bool? IncludeCover { get; init; }

    /// <summary>Emit a TOC from level-1 headings.</summary>
    public bool? IncludeToc { get; init; }
}
