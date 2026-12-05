using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Novolis.Tools.Coverage;

internal static class CoberturaDocumentParserLoadMethods
{
    public static void ParseMethods(
        XElement cls,
        string packageName,
        string typeName,
        string? fileName,
        List<CoberturaMethod> methods)
    {
        var methodsEl = cls.Element("methods");
        if (methodsEl is null)
            return;

        foreach (var method in methodsEl.Elements("method"))
        {
            methods.Add(new CoberturaMethod
            {
                PackageName = packageName,
                TypeName = typeName,
                MethodName = (string?)method.Attribute("name") ?? "",
                Signature = (string?)method.Attribute("signature") ?? "()",
                FileName = fileName,
                Complexity = Math.Max(1, CoberturaDocumentParserAttr.AttrInt(method, "complexity")),
                LineRate = CoberturaDocumentParserAttr.Clamp01(CoberturaDocumentParserAttr.AttrDouble(method, "line-rate")),
                BranchRate = CoberturaDocumentParserAttr.Clamp01(CoberturaDocumentParserAttr.AttrDouble(method, "branch-rate")),
            });
        }
    }
}