namespace Novolis.Astro.Tool.Ftl;

/// <summary>Named operating profile for the setting's FTL transit model.</summary>
public enum FtlTransitProfile : byte
{
    /// <summary>Bulk and automated freight: longer schedule, low fuel and wear.</summary>
    SlowEconomic = 0,

    /// <summary>Default crewed commercial balance.</summary>
    StandardCommercial = 1,

    /// <summary>Urgent commercial cargo: shorter schedule, higher fuel and wear.</summary>
    PriorityCommercial = 2,

    /// <summary>Emergency or strategic movement: uses the established 2× cruise factor.</summary>
    StrategicEmergency = 3,
}
