using System.Globalization;
using System.Xml.Linq;

namespace Novolis.Tools.Coverage;

internal static class CoberturaDocumentParserAttr
{
    public static double Clamp01(double value) =>
        value < 0 ? 0 : value > 1 ? 1 : value;

    public static double AttrDouble(XElement el, string name) =>
        double.TryParse((string?)el.Attribute(name), NumberStyles.Float, CultureInfo.InvariantCulture, out var v)
            ? v
            : 0;

    public static int AttrInt(XElement el, string name) =>
        int.TryParse((string?)el.Attribute(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v)
            ? v
            : 0;
}