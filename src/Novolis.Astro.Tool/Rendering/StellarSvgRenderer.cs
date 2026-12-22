using System.Globalization;
using System.Text;
using System.Xml;
using Novolis.Astro.Abstractions;
using Novolis.Astro.Tool.Catalog;

namespace Novolis.Astro.Tool.Rendering;

/// <summary>Headless SVG renderer for generated stellar catalog entries.</summary>
public static class StellarSvgRenderer
{
    /// <summary>Renders a fitted, labeled map with subtle spectral and luminosity encoding.</summary>
    public static string Render(
        IReadOnlyList<CelestialCatalogEntry> entries,
        StellarMapProjection projection = StellarMapProjection.GalacticPlane,
        int width = 1600,
        int height = 1000,
        int margin = 72,
        bool labels = false,
        string title = "Novolis stellar map")
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (width < 200 || height < 200)
            throw new ArgumentOutOfRangeException(nameof(width), "The SVG must be at least 200×200 pixels.");
        if (margin < 0 || margin * 2 >= Math.Min(width, height))
            throw new ArgumentOutOfRangeException(nameof(margin));

        var points = entries.Select(entry =>
        {
            var projected = Project(entry.SolRelativeCartesian, projection);
            return new ProjectedEntry(entry, projected.X, projected.Y);
        }).ToArray();
        var minX = points.Length == 0 ? -1 : points.Min(point => point.X);
        var maxX = points.Length == 0 ? 1 : points.Max(point => point.X);
        var minY = points.Length == 0 ? -1 : points.Min(point => point.Y);
        var maxY = points.Length == 0 ? 1 : points.Max(point => point.Y);
        var spanX = Math.Max(maxX - minX, 1e-9);
        var spanY = Math.Max(maxY - minY, 1e-9);
        var innerWidth = width - (2.0 * margin);
        var innerHeight = height - (2.0 * margin);

        var sb = new StringBuilder(capacity: Math.Max(1024, points.Length * 80));
        sb.Append(CultureInfo.InvariantCulture,
            $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" viewBox=\"0 0 {width} {height}\" role=\"img\" aria-label=\"{XmlEscape(title)}\">");
        sb.Append("<rect width=\"100%\" height=\"100%\" fill=\"#07111f\"/>");
        sb.Append("<style>text{font-family:system-ui,-apple-system,Segoe UI,sans-serif}.axis{stroke:#50647e;stroke-width:1}.grid{stroke:#1a2a3e;stroke-width:1}.star{stroke:#07111f;stroke-width:.25}.sol{stroke:#ffb088;stroke-width:2}.label{fill:#dce7f5;font-size:12px}.muted{fill:#8fa3ba;font-size:12px}</style>");

        for (var i = 0; i <= 10; i++)
        {
            var x = margin + (innerWidth * i / 10.0);
            var y = margin + (innerHeight * i / 10.0);
            sb.Append(CultureInfo.InvariantCulture, $"<line class=\"grid\" x1=\"{x:0.##}\" y1=\"{margin}\" x2=\"{x:0.##}\" y2=\"{height - margin}\"/>");
            sb.Append(CultureInfo.InvariantCulture, $"<line class=\"grid\" x1=\"{margin}\" y1=\"{y:0.##}\" x2=\"{width - margin}\" y2=\"{y:0.##}\"/>");
        }

        var zero = Map(0, 0, minX, spanX, minY, spanY, margin, innerWidth, innerHeight);
        sb.Append(CultureInfo.InvariantCulture, $"<line class=\"axis\" x1=\"{margin}\" y1=\"{zero.Y:0.##}\" x2=\"{width - margin}\" y2=\"{zero.Y:0.##}\"/>");
        sb.Append(CultureInfo.InvariantCulture, $"<line class=\"axis\" x1=\"{zero.X:0.##}\" y1=\"{margin}\" x2=\"{zero.X:0.##}\" y2=\"{height - margin}\"/>");

        foreach (var point in points)
        {
            var mapped = Map(point.X, point.Y, minX, spanX, minY, spanY, margin, innerWidth, innerHeight);
            var sol = IsSol(point.Entry);
            var radius = Radius(point.Entry, sol);
            var color = Color(point.Entry.SpectralClass);
            var name = XmlEscape(string.IsNullOrWhiteSpace(point.Entry.Name) ? point.Entry.Id : point.Entry.Name);
            sb.Append(CultureInfo.InvariantCulture,
                $"<circle class=\"{(sol ? "sol" : "star")}\" cx=\"{mapped.X:0.##}\" cy=\"{mapped.Y:0.##}\" r=\"{radius:0.##}\" fill=\"{color}\" data-id=\"{XmlEscape(point.Entry.Id)}\" data-name=\"{name}\" data-x-ly=\"{point.Entry.SolRelativeCartesian.X.ToString("0.###", CultureInfo.InvariantCulture)}\" data-y-ly=\"{point.Entry.SolRelativeCartesian.Y.ToString("0.###", CultureInfo.InvariantCulture)}\" data-z-ly=\"{point.Entry.SolRelativeCartesian.Z.ToString("0.###", CultureInfo.InvariantCulture)}\"/>");
            if (labels && (sol || point.Entry.AbsoluteMagnitude is not null && point.Entry.AbsoluteMagnitude <= 1.5))
                sb.Append(CultureInfo.InvariantCulture, $"<text class=\"label\" x=\"{mapped.X + radius + 3:0.##}\" y=\"{mapped.Y - radius - 2:0.##}\">{name}</text>");
        }

        sb.Append(CultureInfo.InvariantCulture, $"<text class=\"muted\" x=\"{margin}\" y=\"{height - 25}\">{XmlEscape(StellarMapProjections.HorizontalAxis(projection))}</text>");
        sb.Append(CultureInfo.InvariantCulture, $"<text class=\"muted\" x=\"{width - margin - 150}\" y=\"{margin - 25}\">{XmlEscape(StellarMapProjections.VerticalAxis(projection))}</text>");
        sb.Append(CultureInfo.InvariantCulture, $"<text class=\"label\" x=\"{margin}\" y=\"28\">{XmlEscape(title)}</text>");
        sb.Append(CultureInfo.InvariantCulture, $"<text class=\"muted\" x=\"{margin}\" y=\"47\">{points.Length.ToString("N0", CultureInfo.InvariantCulture)} plotted systems · Sol-centered generated catalog</text>");
        sb.Append("</svg>");
        return sb.ToString();
    }

    static (double X, double Y) Project(StarCoords coords, StellarMapProjection projection) => projection switch
    {
        StellarMapProjection.GalacticPlane => (coords.Y, coords.X),
        StellarMapProjection.LocalPlane => (coords.X, coords.Y),
        StellarMapProjection.CorewardElevation => (coords.X, coords.Z),
        StellarMapProjection.SpinwardElevation => (coords.Y, coords.Z),
        StellarMapProjection.GalactocentricPlane =>
            SectorMath.ToGalactocentric(coords) is var global ? (global.X, global.Y) : (0, 0),
        _ => (coords.Y, coords.X),
    };

    static (double X, double Y) Map(
        double x,
        double y,
        double minX,
        double spanX,
        double minY,
        double spanY,
        double margin,
        double innerWidth,
        double innerHeight) =>
        (margin + ((x - minX) / spanX * innerWidth),
            margin + ((1.0 - ((y - minY) / spanY)) * innerHeight));

    static bool IsSol(CelestialCatalogEntry entry) =>
        entry.Id.Equals("sol", StringComparison.OrdinalIgnoreCase)
        || entry.Id.Equals("0", StringComparison.OrdinalIgnoreCase)
        || entry.Name.Equals("Sol", StringComparison.OrdinalIgnoreCase);

    static double Radius(CelestialCatalogEntry entry, bool sol)
    {
        if (sol)
            return 5.5;
        var luminosity = entry.LuminositySolar is > 0
            ? Math.Clamp(Math.Log10(entry.LuminositySolar.Value + 1) * 0.75, 0, 2.5)
            : 0;
        return Math.Clamp(1.35 + luminosity, 1.35, 4.5);
    }

    static string Color(SpectralClass spectralClass) => spectralClass switch
    {
        SpectralClass.O or SpectralClass.B => "#8ea9d8",
        SpectralClass.A or SpectralClass.F => "#b9c8df",
        SpectralClass.G => "#d7c98b",
        SpectralClass.K => "#d6ad78",
        SpectralClass.M => "#cf8e7d",
        SpectralClass.L or SpectralClass.T or SpectralClass.Y => "#b28fb8",
        SpectralClass.WD => "#adbfdf",
        _ => "#c5c9d1",
    };

    static string XmlEscape(string value) =>
        XmlConvert.EncodeName(value).Replace("_x003A_", ":", StringComparison.Ordinal);

    readonly record struct ProjectedEntry(CelestialCatalogEntry Entry, double X, double Y);
}
