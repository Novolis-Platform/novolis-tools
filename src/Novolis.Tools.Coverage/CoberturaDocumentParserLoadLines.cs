using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Novolis.Tools.Coverage;

internal static class CoberturaDocumentParserLoadLines
{
    public static void Parse(
        XElement cls,
        Regex conditionCoverage,
        ref int linesCovered,
        ref int linesValid,
        ref int branchesCovered,
        ref int branchesValid)
    {
        var lines = cls.Element("lines");
        if (lines is null)
            return;

        foreach (var line in lines.Elements("line"))
        {
            linesValid++;
            if (CoberturaDocumentParserAttr.AttrInt(line, "hits") > 0)
                linesCovered++;

            CoberturaDocumentParserLoadLines.AddBranchCoverage(line, conditionCoverage, ref branchesCovered, ref branchesValid);
        }
    }

    private static void AddBranchCoverage(
        XElement line,
        Regex conditionCoverage,
        ref int branchesCovered,
        ref int branchesValid)
    {
        if (!string.Equals((string?)line.Attribute("branch"), "true", StringComparison.OrdinalIgnoreCase))
            return;

        var cond = (string?)line.Attribute("condition-coverage") ?? "";
        var m = conditionCoverage.Match(cond);
        if (!m.Success)
            return;

        branchesCovered += int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        branchesValid += int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
    }
}