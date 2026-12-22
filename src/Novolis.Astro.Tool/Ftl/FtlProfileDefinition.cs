namespace Novolis.Astro.Tool.Ftl;

/// <summary>Public, inspectable constants for one FTL operating profile.</summary>
public sealed record FtlProfileDefinition(
    FtlTransitProfile Profile,
    string Name,
    string Use,
    double HoursFactor,
    double FuelFactor,
    double WearFactor,
    double DefaultCruiseFactor)
{
    /// <summary>Returns the documented definition for <paramref name="profile"/>.</summary>
    public static FtlProfileDefinition For(FtlTransitProfile profile) => profile switch
    {
        FtlTransitProfile.SlowEconomic => new(
            profile,
            "slow-economic",
            "bulk, automated freight, and low-margin supply chains",
            HoursFactor: 1.55,
            FuelFactor: 0.72,
            WearFactor: 0.45,
            DefaultCruiseFactor: 1.0),
        FtlTransitProfile.PriorityCommercial => new(
            profile,
            "priority-commercial",
            "high time-value cargo, passengers, and contractual deadlines",
            HoursFactor: 0.62,
            FuelFactor: 1.85,
            WearFactor: 2.40,
            DefaultCruiseFactor: 1.0),
        FtlTransitProfile.StrategicEmergency => new(
            profile,
            "strategic-emergency",
            "military, rescue, medical evacuation, and crisis response",
            HoursFactor: 1.0,
            FuelFactor: 2.75,
            WearFactor: 4.50,
            DefaultCruiseFactor: 2.0),
        _ => new(
            FtlTransitProfile.StandardCommercial,
            "standard-commercial",
            "ordinary crewed commercial shipping",
            HoursFactor: 1.0,
            FuelFactor: 1.0,
            WearFactor: 1.0,
            DefaultCruiseFactor: 1.0),
    };

    /// <summary>All supported profile definitions in operating order.</summary>
    public static IReadOnlyList<FtlProfileDefinition> All { get; } =
        Enum.GetValues<FtlTransitProfile>().Select(For).ToArray();

    /// <summary>Parses common CLI spellings and enum names.</summary>
    public static bool TryParse(string? value, out FtlTransitProfile profile)
    {
        profile = FtlTransitProfile.StandardCommercial;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        var normalized = value.Trim().ToLowerInvariant().Replace('_', '-');
        profile = normalized switch
        {
            "slow" or "slow-economic" or "economic" or "bulk" => FtlTransitProfile.SlowEconomic,
            "standard" or "standard-commercial" or "commercial" => FtlTransitProfile.StandardCommercial,
            "priority" or "priority-commercial" or "urgent" => FtlTransitProfile.PriorityCommercial,
            "strategic" or "emergency" or "strategic-emergency" or "military" => FtlTransitProfile.StrategicEmergency,
            _ => profile,
        };

        return normalized is "slow" or "slow-economic" or "economic" or "bulk"
            or "standard" or "standard-commercial" or "commercial"
            or "priority" or "priority-commercial" or "urgent"
            or "strategic" or "emergency" or "strategic-emergency" or "military";
    }
}
