namespace Novolis.Astro.Tool.Rendering;

/// <summary>Headless projection used by the SVG map exporter.</summary>
public enum StellarMapProjection
{
    /// <summary>Spinward right, coreward up; matches the cartography workspace.</summary>
    GalacticPlane,

    /// <summary>Coreward right, spinward up.</summary>
    LocalPlane,

    /// <summary>Coreward right, galactic north up.</summary>
    CorewardElevation,

    /// <summary>Spinward right, galactic north up.</summary>
    SpinwardElevation,

    /// <summary>Galactocentric X right, galactocentric Y up.</summary>
    GalactocentricPlane,
}

/// <summary>Projection parser and axis labels.</summary>
public static class StellarMapProjections
{
    /// <summary>Parses a friendly projection name.</summary>
    public static bool TryParse(string? value, out StellarMapProjection projection)
    {
        projection = StellarMapProjection.GalacticPlane;
        if (string.IsNullOrWhiteSpace(value))
            return true;
        var normalized = value.Trim().ToLowerInvariant().Replace('_', '-');
        projection = normalized switch
        {
            "galactic" or "galactic-plane" or "plane" => StellarMapProjection.GalacticPlane,
            "local" or "local-plane" => StellarMapProjection.LocalPlane,
            "coreward" or "coreward-elevation" or "elevation-coreward" => StellarMapProjection.CorewardElevation,
            "spinward" or "spinward-elevation" or "elevation-spinward" => StellarMapProjection.SpinwardElevation,
            "galactocentric" or "galactocentric-plane" or "global" => StellarMapProjection.GalactocentricPlane,
            _ => projection,
        };
        return normalized is "galactic" or "galactic-plane" or "plane"
            or "local" or "local-plane"
            or "coreward" or "coreward-elevation" or "elevation-coreward"
            or "spinward" or "spinward-elevation" or "elevation-spinward"
            or "galactocentric" or "galactocentric-plane" or "global";
    }

    /// <summary>Gets the horizontal-axis label.</summary>
    public static string HorizontalAxis(StellarMapProjection projection) => projection switch
    {
        StellarMapProjection.GalacticPlane => "+spinward · ly",
        StellarMapProjection.LocalPlane or StellarMapProjection.CorewardElevation => "+coreward · ly",
        StellarMapProjection.SpinwardElevation => "+spinward · ly",
        StellarMapProjection.GalactocentricPlane => "+galactic X · ly",
        _ => "x · ly",
    };

    /// <summary>Gets the vertical-axis label.</summary>
    public static string VerticalAxis(StellarMapProjection projection) => projection switch
    {
        StellarMapProjection.GalacticPlane => "+coreward · ly",
        StellarMapProjection.LocalPlane => "+spinward · ly",
        StellarMapProjection.CorewardElevation or StellarMapProjection.SpinwardElevation => "+galactic north · ly",
        StellarMapProjection.GalactocentricPlane => "+galactic Y · ly",
        _ => "y · ly",
    };
}
