namespace Novolis.Astro.Tool.Ftl;

/// <summary>Breakdown of the normalized operating cost.</summary>
public sealed record FtlCostBreakdown(
    double FuelCost,
    double DriveWearCost,
    double CrewCost,
    double TimeValueCost,
    double TotalCost,
    double CostPerLy);

/// <summary>Schedule fit against an available transit window.</summary>
public sealed record FtlScheduleEvaluation(
    double AvailableHours,
    double RequiredHours,
    double SlackHours,
    int DaysShort,
    bool Fits,
    double UtilizationFraction);

/// <summary>Complete result from the setting FTL equation and resource model.</summary>
public sealed class FtlCalculationResult
{
    /// <summary>Individual geometric hop lengths in light-years.</summary>
    public required IReadOnlyList<double> HopsLy { get; init; }

    /// <summary>Selected profile constants.</summary>
    public required FtlProfileDefinition Profile { get; init; }

    /// <summary>Base equation time per light-year.</summary>
    public required double HoursPerLy { get; init; }

    /// <summary>Applied cruise factor.</summary>
    public required double CruiseFactor { get; init; }

    /// <summary>Total geometric route length.</summary>
    public required double TotalDistanceLy { get; init; }

    /// <summary>Number of FTL hops.</summary>
    public required int HopCount { get; init; }

    /// <summary>Intermediate flythrough count.</summary>
    public required int IntermediateStopCount { get; init; }

    /// <summary>Mass load fraction, when cargo and capacity were supplied.</summary>
    public required double MassLoadFraction { get; init; }

    /// <summary>Mass multiplier used by the resource model.</summary>
    public required double MassMultiplier { get; init; }

    /// <summary>Route-condition multiplier derived from route quality.</summary>
    public required double RouteConditionMultiplier { get; init; }

    /// <summary>Underway portion of the equation.</summary>
    public required double UnderwayHours { get; init; }

    /// <summary>Intermediate-stop portion of the equation.</summary>
    public required double IntermediateHours { get; init; }

    /// <summary>Endpoint portion of the equation.</summary>
    public required double EndpointHours { get; init; }

    /// <summary>Total transit time.</summary>
    public required double TotalHours { get; init; }

    /// <summary>Total transit time in days.</summary>
    public double TotalDays => TotalHours / 24.0;

    /// <summary>Average apparent speed in light-years per day including operations.</summary>
    public double EffectiveLyPerDay => TotalHours <= 0 ? 0 : TotalDistanceLy / TotalDays;

    /// <summary>Average apparent speed expressed as a multiple of c.</summary>
    public double ApparentC => TotalHours <= 0 ? 0 : TotalDistanceLy / (TotalHours / 8_766.0);

    /// <summary>Base fuel before reserve.</summary>
    public required double BaseFuelUnits { get; init; }

    /// <summary>Fuel held as safety reserve.</summary>
    public required double ReserveFuelUnits { get; init; }

    /// <summary>Total planned fuel requirement.</summary>
    public required double FuelRequiredUnits { get; init; }

    /// <summary>Normalized drive wear consumed by the route.</summary>
    public required double DriveWearUnits { get; init; }

    /// <summary>Drive-life fraction consumed by this route.</summary>
    public required double DriveLifeFraction { get; init; }

    /// <summary>Human-readable maintenance band.</summary>
    public required string MaintenanceBand { get; init; }

    /// <summary>Cost components and total in caller-defined credits.</summary>
    public required FtlCostBreakdown Cost { get; init; }

    /// <summary>Evaluates whether this transit fits in an available window.</summary>
    public FtlScheduleEvaluation Fit(double availableHours)
    {
        if (!double.IsFinite(availableHours) || availableHours < 0)
            throw new ArgumentOutOfRangeException(nameof(availableHours));
        var slack = availableHours - TotalHours;
        return new FtlScheduleEvaluation(
            availableHours,
            TotalHours,
            slack,
            slack >= 0 ? 0 : (int)Math.Ceiling(-slack / 24.0),
            slack >= 0,
            TotalHours <= 0 ? 0 : availableHours / TotalHours);
    }
}
