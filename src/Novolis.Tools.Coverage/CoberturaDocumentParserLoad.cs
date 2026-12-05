using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Novolis.Tools.Coverage;

internal static class CoberturaDocumentParserLoad
{
    public static CoberturaDocument Parse(string coberturaPath, Regex conditionCoverage)
    {
        var doc = XDocument.Load(coberturaPath);
        var coverage = doc.Root ?? throw new InvalidOperationException($"No root element in {coberturaPath}");
        var packages = new List<CoberturaPackage>();
        var methods = new List<CoberturaMethod>();
        var packagesEl = coverage.Element("packages");
        if (packagesEl is not null)
        {
            foreach (var pkg in packagesEl.Elements("package"))
                CoberturaDocumentParserLoad.ParsePackage(pkg, conditionCoverage, packages, methods);
        }

        return new CoberturaDocument
        {
            Summary = CoberturaSummaryParser.Parse(coberturaPath),
            Packages = packages,
            Methods = methods,
            SourcePath = Path.GetFullPath(coberturaPath),
        };
    }

    private static void ParsePackage(
        XElement pkg,
        Regex conditionCoverage,
        List<CoberturaPackage> packages,
        List<CoberturaMethod> methods)
    {
        var name = (string?)pkg.Attribute("name") ?? "";
        var linesCovered = 0;
        var linesValid = 0;
        var branchesCovered = 0;
        var branchesValid = 0;
        var classes = pkg.Element("classes");
        if (classes is not null)
        {
            foreach (var cls in classes.Elements("class"))
            {
                CoberturaDocumentParserLoad.ParseClass(
                    cls,
                    name,
                    conditionCoverage,
                    methods,
                    ref linesCovered,
                    ref linesValid,
                    ref branchesCovered,
                    ref branchesValid);
            }
        }

        packages.Add(new CoberturaPackage
        {
            Name = name,
            LinesCovered = linesCovered,
            LinesValid = linesValid,
            BranchesCovered = branchesCovered,
            BranchesValid = branchesValid,
        });
    }

    private static void ParseClass(
        XElement cls,
        string packageName,
        Regex conditionCoverage,
        List<CoberturaMethod> methods,
        ref int linesCovered,
        ref int linesValid,
        ref int branchesCovered,
        ref int branchesValid)
    {
        var typeName = (string?)cls.Attribute("name") ?? "";
        var fileName = (string?)cls.Attribute("filename");
        CoberturaDocumentParserLoadMethods.ParseMethods(cls, packageName, typeName, fileName, methods);
        CoberturaDocumentParserLoadLines.Parse(
            cls,
            conditionCoverage,
            ref linesCovered,
            ref linesValid,
            ref branchesCovered,
            ref branchesValid);
    }
}