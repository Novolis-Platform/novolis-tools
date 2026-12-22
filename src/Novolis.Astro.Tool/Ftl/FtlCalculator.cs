namespace Novolis.Astro.Tool.Ftl;

/// <summary>
/// Implements the Novolis setting's transparent FTL equation.
/// </summary>
/// <remarks>
/// The baseline is the existing Books Writer Studio model:
/// <c>time = Σ(3 h/ly × hop distance ÷ cruise) + 6 h × intermediate hops + 4 h × 2</c>.
/// Profile, route-condition, and mass terms are explicit extensions used for
/// resource planning; they are not claims about real-world physics.
/// </remarks>
public static class FtlCalculator
{
    /// <summary>Elective overhaul begins at this fraction of rated life.</summary>
    public const double ElectiveOverhaulFraction = 0.72;

    /// <summary>Calculates time, resources, drive wear, and cost for a route.</summary>
    public static FtlCalculationResult Calculate(
        IEnumerable<double> hopsLy,
        FtlCalculationOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(hopsLy);
        options ??= new FtlCalculationOptions();
        options.Validate();

        var hops = hopsLy.ToArray();
        if (hops.Any(hop => !double.IsFinite(hop) || hop <= 0))
            throw new ArgumentException("Every hop must be finite and greater than zero.", nameof(hopsLy));

        var definition = FtlProfileDefinition.For(options.Profile);
        var cruise = options.CruiseFactorOverride ?? definition.DefaultCruiseFactor;
        var distance = hops.Sum();
        var routeCondition = 1.0 + ((1.0 - options.RouteQuality) * 0.35);
        var load = MassLoad(options);
        var mass = load.HasValue
            ? 0.72 + (0.55 * Math.Clamp(load.Value, 0, 1.5))
            : 1.0;

        // The profile hours factor matches Novolis.Economy.Logistics for the
        // three commercial profiles. Route quality is a transparent planner
        // multiplier: a poor lane takes more field time.
        var underway = hops.Length == 0
            ? 0
            : options.HoursPerLy * distance / cruise * definition.HoursFactor * routeCondition;
        var intermediate = Math.Max(0, hops.Length - 1) * options.TurnaroundHours;
        var endpoints = hops.Length == 0 ? 0 : options.EndpointHours * 2;
        var total = underway + intermediate + endpoints;

        // Fuel is normalized setting fuel, not joules. Keeping it normalized
        // makes the model useful for campaigns while leaving prices tunable.
        var baseFuel = distance
            * options.FuelUnitsPerLy
            * definition.FuelFactor
            * mass
            * routeCondition;
        var reserve = baseFuel * options.SafetyReserveFraction;
        var fuelRequired = baseFuel + reserve;
        var wear = underway * definition.WearFactor * mass * routeCondition;
        var lifeFraction = wear / options.RatedDriveLife;
        var maintenanceBand = lifeFraction >= 1
            ? "burnout-risk"
            : lifeFraction >= ElectiveOverhaulFraction
                ? "overhaul-window"
                : "within-elective-window";

        var fuelCost = fuelRequired * options.FuelUnitCost;
        var wearCost = wear * options.WearUnitCost;
        var crewCost = total * options.CrewHourCost;
        var timeValueCost = total * options.TimeValuePerHour;
        var totalCost = fuelCost + wearCost + crewCost + timeValueCost;

        return new FtlCalculationResult
        {
            HopsLy = hops,
            Profile = definition,
            HoursPerLy = options.HoursPerLy,
            CruiseFactor = cruise,
            TotalDistanceLy = distance,
            HopCount = hops.Length,
            IntermediateStopCount = Math.Max(0, hops.Length - 1),
            MassLoadFraction = load ?? 0,
            MassMultiplier = mass,
            RouteConditionMultiplier = routeCondition,
            UnderwayHours = underway,
            IntermediateHours = intermediate,
            EndpointHours = endpoints,
            TotalHours = total,
            BaseFuelUnits = baseFuel,
            ReserveFuelUnits = reserve,
            FuelRequiredUnits = fuelRequired,
            DriveWearUnits = wear,
            DriveLifeFraction = lifeFraction,
            MaintenanceBand = maintenanceBand,
            Cost = new FtlCostBreakdown(
                fuelCost,
                wearCost,
                crewCost,
                timeValueCost,
                totalCost,
                distance <= 0 ? 0 : totalCost / distance),
        };
    }

    /// <summary>Calculates a direct one-hop transit.</summary>
    public static FtlCalculationResult CalculateDirect(
        double distanceLy,
        FtlCalculationOptions? options = null) =>
        Calculate([distanceLy], options);

    /// <summary>Calculates the load fraction used by the mass model.</summary>
    public static double? MassLoad(FtlCalculationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.CargoMassTonnes is not { } cargo || options.ShipCapacityTonnes is not { } capacity)
            return null;
        return cargo / capacity;
    }
}
