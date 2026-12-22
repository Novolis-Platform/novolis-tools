namespace Novolis.Astro.Tool.Ftl;

/// <summary>
/// Inputs to the setting FTL calculation. Values are deliberately explicit so
/// a result can be reproduced from a JSON record or a command line.
/// </summary>
public sealed record FtlCalculationOptions
{
    /// <summary>Operating profile.</summary>
    public FtlTransitProfile Profile { get; init; } = FtlTransitProfile.StandardCommercial;

    /// <summary>Base underway time in hours per light-year.</summary>
    public double HoursPerLy { get; init; } = 3.0;

    /// <summary>Optional override; otherwise the profile default is used.</summary>
    public double? CruiseFactorOverride { get; init; }

    /// <summary>Hours for each intermediate flythrough/turnaround.</summary>
    public double TurnaroundHours { get; init; } = 6.0;

    /// <summary>Hours spent leaving the origin and arriving at the destination.</summary>
    public double EndpointHours { get; init; } = 4.0;

    /// <summary>Mapped route quality from 0 (poor) to 1 (excellent).</summary>
    public double RouteQuality { get; init; } = 1.0;

    /// <summary>Fuel reserve fraction added to base fuel requirement.</summary>
    public double SafetyReserveFraction { get; init; } = 0.10;

    /// <summary>Optional cargo mass in metric tonnes.</summary>
    public double? CargoMassTonnes { get; init; }

    /// <summary>Optional ship cargo capacity in metric tonnes.</summary>
    public double? ShipCapacityTonnes { get; init; }

    /// <summary>Rated drive life in normalized wear units.</summary>
    public double RatedDriveLife { get; init; } = 9_000.0;

    /// <summary>Normalized fuel units per light-year before profile and load factors.</summary>
    public double FuelUnitsPerLy { get; init; } = 100.0;

    /// <summary>Cost of one planned fuel unit, in caller-defined credits.</summary>
    public double FuelUnitCost { get; init; } = 1.0;

    /// <summary>Cost assigned to one normalized drive-wear unit.</summary>
    public double WearUnitCost { get; init; } = 0.15;

    /// <summary>Crew/operations cost per transit hour.</summary>
    public double CrewHourCost { get; init; }

    /// <summary>Optional opportunity cost of one hour saved or spent.</summary>
    public double TimeValuePerHour { get; init; }

    /// <summary>Validates all numeric inputs before calculation.</summary>
    public void Validate()
    {
        RequirePositive(HoursPerLy, nameof(HoursPerLy));
        if (CruiseFactorOverride is { } cruise)
            RequirePositive(cruise, nameof(CruiseFactorOverride));
        RequireNonNegative(TurnaroundHours, nameof(TurnaroundHours));
        RequireNonNegative(EndpointHours, nameof(EndpointHours));
        RequireRange(RouteQuality, 0, 1, nameof(RouteQuality));
        RequireRange(SafetyReserveFraction, 0, 10, nameof(SafetyReserveFraction));
        RequirePositive(RatedDriveLife, nameof(RatedDriveLife));
        RequirePositive(FuelUnitsPerLy, nameof(FuelUnitsPerLy));
        RequireNonNegative(FuelUnitCost, nameof(FuelUnitCost));
        RequireNonNegative(WearUnitCost, nameof(WearUnitCost));
        RequireNonNegative(CrewHourCost, nameof(CrewHourCost));
        RequireNonNegative(TimeValuePerHour, nameof(TimeValuePerHour));

        if (CargoMassTonnes is { } mass)
            RequireNonNegative(mass, nameof(CargoMassTonnes));
        if (ShipCapacityTonnes is { } capacity)
            RequirePositive(capacity, nameof(ShipCapacityTonnes));
        if (CargoMassTonnes is not null && ShipCapacityTonnes is null)
            throw new ArgumentException("ShipCapacityTonnes is required when CargoMassTonnes is supplied.");
    }

    static void RequirePositive(double value, string name)
    {
        if (!double.IsFinite(value) || value <= 0)
            throw new ArgumentOutOfRangeException(name, value, "Value must be finite and greater than zero.");
    }

    static void RequireNonNegative(double value, string name)
    {
        if (!double.IsFinite(value) || value < 0)
            throw new ArgumentOutOfRangeException(name, value, "Value must be finite and non-negative.");
    }

    static void RequireRange(double value, double min, double max, string name)
    {
        if (!double.IsFinite(value) || value < min || value > max)
            throw new ArgumentOutOfRangeException(name, value, $"Value must be between {min} and {max}.");
    }
}
