using Novolis.Astro.Abstractions;
using Novolis.Astro.Catalog;
using Novolis.Astro.Catalog.Data;

namespace Novolis.Astro.Tool.Catalog;

/// <summary>Resolves friendly command-line names to generated catalog packs.</summary>
public static class CatalogPackResolver
{
    /// <summary>All generated packs shipped by Novolis.Astro.Catalog.Data.</summary>
    public static IReadOnlyList<CatalogPackId> All { get; } = Enum.GetValues<CatalogPackId>();

    /// <summary>Parses names such as <c>hyg-full-500pc</c>.</summary>
    public static bool TryParse(string? value, out CatalogPackId pack)
    {
        pack = CatalogPackId.HygFull150pc;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        var normalized = Normalize(value);
        foreach (var candidate in All)
        {
            if (Normalize(candidate.ToString()) == normalized)
            {
                pack = candidate;
                return true;
            }
        }

        pack = normalized switch
        {
            "near-sol" or "near-sol-100" or "nearsol100" => CatalogPackId.NearSol100,
            "local" or "local-1901" or "hyg-local" or "hyg-local-1901" => CatalogPackId.HygLocal1901,
            "local-galactic" or "hyg-local-galactic" or "hyg-local-1901-galactic" => CatalogPackId.HygLocal1901Galactic,
            "150pc" or "full-150pc" or "hyg-full-150pc" => CatalogPackId.HygFull150pc,
            "250pc" or "full-250pc" or "hyg-full-250pc" => CatalogPackId.HygFull250pc,
            "500pc" or "full-500pc" or "hyg-full-500pc" => CatalogPackId.HygFull500pc,
            "directional" or "coreward-spinward" or "coreward-spinward-150pc"
                or "hyg-coreward-spinward-150pc" => CatalogPackId.HygCorewardSpinward150pc,
            _ => pack,
        };

        return normalized is "near-sol" or "near-sol-100" or "nearsol100"
            or "local" or "local-1901" or "hyg-local" or "hyg-local-1901"
            or "local-galactic" or "hyg-local-galactic" or "hyg-local-1901-galactic"
            or "150pc" or "full-150pc" or "hyg-full-150pc"
            or "250pc" or "full-250pc" or "hyg-full-250pc"
            or "500pc" or "full-500pc" or "hyg-full-500pc"
            or "directional" or "coreward-spinward" or "coreward-spinward-150pc"
            or "hyg-coreward-spinward-150pc";
    }

    /// <summary>Returns the canonical kebab-case name.</summary>
    public static string Name(CatalogPackId pack) => pack switch
    {
        CatalogPackId.NearSol100 => "near-sol-100",
        CatalogPackId.HygLocal1901 => "hyg-local-1901",
        CatalogPackId.HygLocal1901Galactic => "hyg-local-1901-galactic",
        CatalogPackId.HygFull150pc => "hyg-full-150pc",
        CatalogPackId.HygFull250pc => "hyg-full-250pc",
        CatalogPackId.HygFull500pc => "hyg-full-500pc",
        CatalogPackId.HygCorewardSpinward150pc => "hyg-coreward-spinward-150pc",
        _ => pack.ToString(),
    };

    /// <summary>Loads the enriched generated entries for a pack.</summary>
    public static IReadOnlyList<CelestialCatalogEntry> Entries(CatalogPackId pack) =>
        CatalogPackAccess.GetEntries(pack);

    /// <summary>Loads the runtime catalog systems for a pack.</summary>
    public static IReadOnlyList<StarSystem> Systems(CatalogPackId pack) =>
        CatalogPackAccess.ToCatalog(Entries(pack)).All;

    static string Normalize(string value) =>
        value.Trim().ToLowerInvariant().Replace('_', '-').Replace("--", "-");
}
