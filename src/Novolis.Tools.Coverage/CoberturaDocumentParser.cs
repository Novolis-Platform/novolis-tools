using System.Text.RegularExpressions;

namespace Novolis.Tools.Coverage;

/// <summary>Parse Cobertura XML into summaries and package tables.</summary>
public static class CoberturaDocumentParser
{
    private static readonly Regex ConditionCoverage = new(
        @"\((\d+)/(\d+)\)",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Load a Cobertura file.</summary>
    public static CoberturaDocument Load(string coberturaPath) =>
        CoberturaDocumentParserLoad.Parse(coberturaPath, ConditionCoverage);
}
