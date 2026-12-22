using Novolis.Astro.Abstractions;

namespace Novolis.Astro.Tool.Catalog;

/// <summary>Configuration for the zero-based galactocentric sector grid.</summary>
public sealed record SectorConfiguration
{
    /// <summary>Approximate Sol distance from the galactic centre in light-years.</summary>
    public double SolGalactocentricRadiusLy { get; init; } = 26_750;

    /// <summary>Sol's azimuth in the galactocentric reference frame.</summary>
    public double SolGalactocentricAzimuthDegrees { get; init; } = 7.2;

    /// <summary>Prime reference ray angle.</summary>
    public double PrimeReferenceDegrees { get; init; }

    /// <summary>Number of equal azimuth slices around the full circle.</summary>
    public int AngularSlices { get; init; } = 100;

    /// <summary>Width of each radial band in light-years.</summary>
    public double RadialBandLy { get; init; } = 1_000;

    /// <summary>Default galaxy radius used by renderers and documentation.</summary>
    public double GalaxyRadiusLy { get; init; } = 50_000;

    /// <summary>Default sectorization used by the cartography workspace.</summary>
    public static SectorConfiguration Default { get; } = new();
}

/// <summary>Resolved AZ/R sector address and its geometric bounds.</summary>
public sealed record SectorAddress(
    string Code,
    int AngularSlice,
    int RadialBand,
    double AngleStartDegrees,
    double AngleEndDegrees,
    double RadiusStartLy,
    double RadiusEndLy,
    double RadiusLy,
    double AngleDegrees,
    double GalacticX,
    double GalacticY)
{
    /// <summary>Short human-readable description.</summary>
    public string Detail =>
        $"{Code} · {RadiusStartLy:0}-{RadiusEndLy:0} ly from core · "
        + $"{AngleStartDegrees:0.0}-{AngleEndDegrees:0.0}° from prime reference";
}

/// <summary>Converts the Sol-centered galactic catalog frame to sector addresses.</summary>
public static class SectorMath
{
    /// <summary>Sol's zero-based sector under the default configuration.</summary>
    public const string SolSectorCode = "AZ02-R26";

    /// <summary>Converts catalog +X coreward/+Y spinward coordinates to galactocentric X/Y.</summary>
    public static (double X, double Y) ToGalactocentric(
        StarCoords solCentered,
        SectorConfiguration? configuration = null)
    {
        var config = configuration ?? SectorConfiguration.Default;
        var angle = DegreesToRadians(config.SolGalactocentricAzimuthDegrees);
        var radial = config.SolGalactocentricRadiusLy - solCentered.X;
        var cos = Math.Cos(angle);
        var sin = Math.Sin(angle);
        return (
            (radial * cos) - (solCentered.Y * sin),
            (radial * sin) + (solCentered.Y * cos));
    }

    /// <summary>Converts galactocentric X/Y to the Sol-centered coreward/spinward frame.</summary>
    public static StarCoords ToSolCentered(
        double galacticX,
        double galacticY,
        double galacticZ = 0,
        SectorConfiguration? configuration = null)
    {
        var config = configuration ?? SectorConfiguration.Default;
        var angle = DegreesToRadians(config.SolGalactocentricAzimuthDegrees);
        var solX = config.SolGalactocentricRadiusLy * Math.Cos(angle);
        var solY = config.SolGalactocentricRadiusLy * Math.Sin(angle);
        var deltaX = galacticX - solX;
        var deltaY = galacticY - solY;
        var outwardX = Math.Cos(angle);
        var outwardY = Math.Sin(angle);
        var spinwardX = -outwardY;
        var spinwardY = outwardX;
        var coreward = -((deltaX * outwardX) + (deltaY * outwardY));
        var spinward = (deltaX * spinwardX) + (deltaY * spinwardY);
        return new StarCoords(coreward, spinward, galacticZ);
    }

    /// <summary>Describes a generated catalog coordinate in the galactocentric grid.</summary>
    public static SectorAddress DescribeSolCentered(
        StarCoords solCentered,
        SectorConfiguration? configuration = null)
    {
        var global = ToGalactocentric(solCentered, configuration);
        return DescribeGalactocentric(global.X, global.Y, configuration);
    }

    /// <summary>Describes a galactocentric X/Y position.</summary>
    public static SectorAddress DescribeGalactocentric(
        double galacticX,
        double galacticY,
        SectorConfiguration? configuration = null)
    {
        var config = configuration ?? SectorConfiguration.Default;
        if (config.AngularSlices <= 0)
            throw new ArgumentOutOfRangeException(nameof(config), "AngularSlices must be positive.");
        if (config.RadialBandLy <= 0)
            throw new ArgumentOutOfRangeException(nameof(config), "RadialBandLy must be positive.");

        var radius = Math.Sqrt((galacticX * galacticX) + (galacticY * galacticY));
        var theta = NormalizeDegrees(
            RadiansToDegrees(Math.Atan2(galacticY, galacticX)) - config.PrimeReferenceDegrees);
        var width = 360.0 / config.AngularSlices;
        var halfWidth = width / 2.0;
        var shifted = NormalizeDegrees(theta + halfWidth);
        var angular = Math.Min(config.AngularSlices - 1, (int)Math.Floor(shifted / width));
        var radial = Math.Max(0, (int)Math.Floor(radius / config.RadialBandLy));
        var start = config.PrimeReferenceDegrees + (angular * width) - halfWidth;
        var end = start + width;
        return new SectorAddress(
            $"AZ{angular:00}-R{radial:00}",
            angular,
            radial,
            NormalizeDegrees(start),
            NormalizeDegrees(end),
            radial * config.RadialBandLy,
            (radial + 1) * config.RadialBandLy,
            radius,
            theta,
            galacticX,
            galacticY);
    }

    /// <summary>Returns the angular bounds for a zero-based slice.</summary>
    public static (double StartDegrees, double EndDegrees) AngularBounds(
        int angularSlice,
        SectorConfiguration? configuration = null)
    {
        var config = configuration ?? SectorConfiguration.Default;
        var width = 360.0 / config.AngularSlices;
        var index = Math.Clamp(angularSlice, 0, config.AngularSlices - 1);
        var start = config.PrimeReferenceDegrees + (index * width) - (width / 2.0);
        return (NormalizeDegrees(start), NormalizeDegrees(start + width));
    }

    /// <summary>Normalizes an angle to [0, 360).</summary>
    public static double NormalizeDegrees(double degrees)
    {
        var normalized = degrees % 360.0;
        return normalized < 0 ? normalized + 360.0 : normalized;
    }

    static double DegreesToRadians(double degrees) => degrees * Math.PI / 180.0;
    static double RadiansToDegrees(double radians) => radians * 180.0 / Math.PI;
}
