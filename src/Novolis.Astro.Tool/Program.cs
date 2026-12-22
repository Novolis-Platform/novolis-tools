using System.Globalization;
using System.Text;
using System.Text.Json;
using System.CommandLine;
using Novolis.Astro.Abstractions;
using Novolis.Astro.Catalog;
using Novolis.Astro.Catalog.Data;
using Novolis.Astro.Routing;
using Novolis.Astro.Tool.Catalog;
using Novolis.Astro.Tool.Ftl;
using Novolis.Astro.Tool.Rendering;

var root = new RootCommand("""
    novolis-astro — stellar catalog, galactic cartography, route planning, and FTL calculations.

    The tool is intentionally headless and scriptable. It uses the generated
    Novolis.Astro catalog packs, emits JSON/CSV where useful, and keeps the
    setting's FTL equation visible through `ftl explain`.
    """);

root.Subcommands.Add(BuildCatalogCommand());
root.Subcommands.Add(BuildFtlCommand());
root.Subcommands.Add(BuildRouteCommand());
root.Subcommands.Add(BuildSectorCommand());
root.Subcommands.Add(BuildMapCommand());

return await root.Parse(args).InvokeAsync().ConfigureAwait(false);

static Command BuildCatalogCommand()
{
    var catalog = new Command("catalog", "Inspect, filter, and export generated stellar catalog packs.");
    catalog.Subcommands.Add(BuildCatalogPacksCommand());
    catalog.Subcommands.Add(BuildCatalogSummaryCommand());
    catalog.Subcommands.Add(BuildCatalogQueryCommand());
    catalog.Subcommands.Add(BuildCatalogExportCommand());
    return catalog;
}

static Command BuildCatalogPacksCommand()
{
    var command = new Command("packs", "List the generated catalog packs shipped with the tool.");
    var format = AddFormatOption(command, "table");
    var output = AddOutputOption(command);
    command.SetAction(parseResult =>
    {
        var rows = CatalogPackResolver.All.Select(pack =>
        {
            var entries = CatalogPackResolver.Entries(pack);
            var provenance = CatalogPackAccess.GetProvenance(pack);
            return new
            {
                pack = CatalogPackResolver.Name(pack),
                count = entries.Count,
                frame = provenance.CartesianFrame.ToString(),
                source = provenance.SourceDescription,
            };
        }).ToArray();
        return WritePayload(FormatRows(rows, parseResult.GetValue(format) ?? "table", ["pack", "count", "frame", "source"]), parseResult.GetValue(output));
    });
    return command;
}

static Command BuildCatalogSummaryCommand()
{
    var command = new Command("summary", "Show bounds, provenance, Sol's sector, and counts for one pack.");
    var pack = AddPackOption(command, "hyg-full-150pc");
    var format = AddFormatOption(command, "table");
    var output = AddOutputOption(command);
    command.SetAction(parseResult =>
    {
        var selected = ParsePack(parseResult.GetValue(pack));
        var entries = CatalogPackResolver.Entries(selected);
        var provenance = CatalogPackAccess.GetProvenance(selected);
        var bounds = Bounds(entries.Select(entry => entry.SolRelativeCartesian));
        var sol = entries.FirstOrDefault(IsSol);
        var sector = sol is null ? null : SectorMath.DescribeSolCentered(sol.SolRelativeCartesian);
        var result = new
        {
            pack = CatalogPackResolver.Name(selected),
            count = entries.Count,
            frame = provenance.CartesianFrame.ToString(),
            source = provenance.SourceFile,
            description = provenance.SourceDescription,
            solSourceId = provenance.SolSourceId,
            sol = sol is null ? null : new
            {
                id = sol.Id,
                name = sol.Name,
                xLy = sol.SolRelativeCartesian.X,
                yLy = sol.SolRelativeCartesian.Y,
                zLy = sol.SolRelativeCartesian.Z,
                sector = sector?.Code,
            },
            bounds,
        };
        var text = parseResult.GetValue(format)!.Equals("table", StringComparison.OrdinalIgnoreCase)
            ? FormatSummary(result, selected, entries.Count, bounds, sector)
            : Json(result);
        return WritePayload(text, parseResult.GetValue(output));
    });
    return command;
}

static Command BuildCatalogQueryCommand()
{
    var command = new Command("query", "Filter catalog systems by name, coordinates, radius, or sector.");
    var pack = AddPackOption(command, "hyg-full-150pc");
    var match = new Option<string?>("--match") { Description = "Case-insensitive substring of catalog id or display name." };
    var sector = new Option<string?>("--sector") { Description = "Exact AZ##-R## sector, or AZ## prefix." };
    var maxDistance = new Option<double?>("--max-distance-ly") { Description = "Maximum Sol-centered distance in light-years." };
    var minRadius = new Option<double?>("--min-radius-ly") { Description = "Minimum galactocentric planar radius in light-years." };
    var maxRadius = new Option<double?>("--max-radius-ly") { Description = "Maximum galactocentric planar radius in light-years." };
    var minNorth = new Option<double?>("--min-north-ly") { Description = "Minimum galactic-north Z coordinate." };
    var maxNorth = new Option<double?>("--max-north-ly") { Description = "Maximum galactic-north Z coordinate." };
    var limit = new Option<int>("--limit") { Description = "Maximum rows to emit; zero means unlimited.", DefaultValueFactory = _ => 100 };
    var format = AddFormatOption(command, "table");
    var output = AddOutputOption(command);
    command.Options.Add(match);
    command.Options.Add(sector);
    command.Options.Add(maxDistance);
    command.Options.Add(minRadius);
    command.Options.Add(maxRadius);
    command.Options.Add(minNorth);
    command.Options.Add(maxNorth);
    command.Options.Add(limit);

    command.SetAction(parseResult =>
    {
        var selected = ParsePack(parseResult.GetValue(pack));
        var entries = CatalogPackResolver.Entries(selected);
        var query = parseResult.GetValue(match)?.Trim() ?? string.Empty;
        var sectorQuery = parseResult.GetValue(sector)?.Trim() ?? string.Empty;
        var maxDistanceValue = parseResult.GetValue(maxDistance);
        var minRadiusValue = parseResult.GetValue(minRadius);
        var maxRadiusValue = parseResult.GetValue(maxRadius);
        var minNorthValue = parseResult.GetValue(minNorth);
        var maxNorthValue = parseResult.GetValue(maxNorth);
        var filtered = entries.Where(entry =>
        {
            var coords = entry.SolRelativeCartesian;
            var radius = Math.Sqrt(SectorMath.ToGalactocentric(coords) is var global
                ? (global.X * global.X) + (global.Y * global.Y)
                : 0);
            var distance = coords.DistanceFromOrigin;
            var address = SectorMath.DescribeSolCentered(coords);
            return (query.Length == 0 || entry.Id.Contains(query, StringComparison.OrdinalIgnoreCase) || entry.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                && (sectorQuery.Length == 0 || address.Code.Equals(sectorQuery, StringComparison.OrdinalIgnoreCase) || address.Code.StartsWith(sectorQuery + "-", StringComparison.OrdinalIgnoreCase))
                && (maxDistanceValue is null || distance <= maxDistanceValue.Value)
                && (minRadiusValue is null || radius >= minRadiusValue.Value)
                && (maxRadiusValue is null || radius <= maxRadiusValue.Value)
                && (minNorthValue is null || coords.Z >= minNorthValue.Value)
                && (maxNorthValue is null || coords.Z <= maxNorthValue.Value);
        });
        var rowLimit = parseResult.GetValue(limit);
        if (rowLimit < 0)
            throw new ArgumentOutOfRangeException(nameof(limit), "Limit cannot be negative.");
        var rows = (rowLimit == 0 ? filtered : filtered.Take(rowLimit)).Select(ToCatalogRow).ToArray();
        var text = FormatRows(rows, parseResult.GetValue(format) ?? "table", ["id", "name", "xLy", "yLy", "zLy", "distanceLy", "sector", "spectralClass", "luminositySolar", "absoluteMagnitude"]);
        return WritePayload(text, parseResult.GetValue(output));
    });
    return command;
}

static Command BuildCatalogExportCommand()
{
    var command = new Command("export", "Export a generated pack as JSON, NDJSON, or CSV.");
    var pack = AddPackOption(command, "hyg-full-150pc");
    var format = new Option<string>("--format") { Description = "json, ndjson, or csv.", DefaultValueFactory = _ => "ndjson" };
    var output = AddOutputOption(command);
    command.Options.Add(format);
    command.SetAction(parseResult =>
    {
        var selected = ParsePack(parseResult.GetValue(pack));
        var entries = CatalogPackResolver.Entries(selected);
        var formatValue = parseResult.GetValue(format) ?? "ndjson";
        var text = formatValue.ToLowerInvariant() switch
        {
            "json" => Json(entries.Select(ToCatalogRow).ToArray()),
            "ndjson" => string.Join(Environment.NewLine, entries.Select(entry => Json(ToCatalogRow(entry)))) + Environment.NewLine,
            "csv" => CatalogCsv(entries),
            _ => throw new ArgumentException("Format must be json, ndjson, or csv.", nameof(format)),
        };
        return WritePayload(text, parseResult.GetValue(output));
    });
    return command;
}

static Command BuildFtlCommand()
{
    var command = new Command("ftl", "Calculate setting FTL transit time, resources, wear, cost, and schedule fit.");
    command.Subcommands.Add(BuildFtlProfilesCommand());
    command.Subcommands.Add(BuildFtlExplainCommand());
    command.Subcommands.Add(BuildFtlCalculateCommand());
    command.Subcommands.Add(BuildFtlCompareCommand());
    command.Subcommands.Add(BuildFtlSweepCommand());
    return command;
}

static Command BuildFtlProfilesCommand()
{
    var command = new Command("profiles", "List the documented FTL operating profiles.");
    var format = AddFormatOption(command, "table");
    var output = AddOutputOption(command);
    command.SetAction(parseResult =>
    {
        var rows = FtlProfileDefinition.All.Select(profile => new
        {
            profile = profile.Name,
            use = profile.Use,
            hoursFactor = profile.HoursFactor,
            fuelFactor = profile.FuelFactor,
            wearFactor = profile.WearFactor,
            defaultCruise = profile.DefaultCruiseFactor,
        }).ToArray();
        return WritePayload(FormatRows(rows, parseResult.GetValue(format) ?? "table", ["profile", "use", "hoursFactor", "fuelFactor", "wearFactor", "defaultCruise"]), parseResult.GetValue(output));
    });
    return command;
}

static Command BuildFtlExplainCommand()
{
    var command = new Command("explain", "Print the equation, terms, defaults, and resource-model assumptions.");
    command.SetAction(_ =>
    {
        Console.WriteLine(FtlExplanation());
        return 0;
    });
    return command;
}

static Command BuildFtlCalculateCommand()
{
    var command = new Command("calculate", "Calculate a direct route from --distance-ly or an explicit --hops list.");
    var distance = new Option<double?>("--distance-ly") { Description = "One-hop distance in light-years." };
    var hops = new Option<string?>("--hops") { Description = "Comma/space-separated hop lengths, for example 8,10.5,4.2." };
    var available = new Option<double?>("--available-hours") { Description = "Optional schedule window to test." };
    var format = AddFormatOption(command, "table");
    var output = AddOutputOption(command);
    command.Options.Add(distance);
    command.Options.Add(hops);
    command.Options.Add(available);
    var ftl = AddFtlOptions(command);
    command.SetAction(parseResult =>
    {
        var routeHops = ResolveHops(parseResult.GetValue(distance), parseResult.GetValue(hops));
        var result = FtlCalculator.Calculate(routeHops, ReadFtlOptions(parseResult, ftl));
        var window = parseResult.GetValue(available) is { } hours ? result.Fit(hours) : null;
        var payload = new { calculation = result, schedule = window };
        var text = parseResult.GetValue(format)!.Equals("table", StringComparison.OrdinalIgnoreCase)
            ? FormatCalculation(result, window)
            : Json(payload);
        return WritePayload(text, parseResult.GetValue(output));
    });
    return command;
}

static Command BuildFtlCompareCommand()
{
    var command = new Command("compare", "Compare all profiles for the same route and show the time/resource tradeoff.");
    var distance = new Option<double?>("--distance-ly") { Description = "One-hop distance in light-years." };
    var hops = new Option<string?>("--hops") { Description = "Comma/space-separated hop lengths." };
    var format = AddFormatOption(command, "table");
    var output = AddOutputOption(command);
    command.Options.Add(distance);
    command.Options.Add(hops);
    var ftl = AddFtlOptions(command, includeProfile: false);
    command.SetAction(parseResult =>
    {
        var routeHops = ResolveHops(parseResult.GetValue(distance), parseResult.GetValue(hops));
        var common = ReadFtlOptions(parseResult, ftl);
        var rows = FtlProfileDefinition.All.Select(definition =>
        {
            var result = FtlCalculator.Calculate(routeHops, common with { Profile = definition.Profile });
            return new
            {
                profile = definition.Name,
                hops = result.HopCount,
                distanceLy = result.TotalDistanceLy,
                hours = result.TotalHours,
                days = result.TotalDays,
                apparentC = result.ApparentC,
                fuel = result.FuelRequiredUnits,
                driveWear = result.DriveWearUnits,
                lifeFraction = result.DriveLifeFraction,
                maintenance = result.MaintenanceBand,
                totalCost = result.Cost.TotalCost,
            };
        }).ToArray();
        return WritePayload(FormatRows(rows, parseResult.GetValue(format) ?? "table", ["profile", "hops", "distanceLy", "hours", "days", "apparentC", "fuel", "driveWear", "lifeFraction", "maintenance", "totalCost"]), parseResult.GetValue(output));
    });
    return command;
}

static Command BuildFtlSweepCommand()
{
    var command = new Command("sweep", "Sweep cruise factors to make speed, fuel, wear, and cost sensitivity visible.");
    var distance = new Option<double>("--distance-ly") { Description = "One-hop distance in light-years." };
    var start = new Option<double>("--cruise-start") { Description = "First cruise factor.", DefaultValueFactory = _ => 0.5 };
    var end = new Option<double>("--cruise-end") { Description = "Last cruise factor.", DefaultValueFactory = _ => 3.0 };
    var steps = new Option<int>("--steps") { Description = "Number of samples, including both endpoints.", DefaultValueFactory = _ => 6 };
    var format = AddFormatOption(command, "table");
    var output = AddOutputOption(command);
    command.Options.Add(distance);
    command.Options.Add(start);
    command.Options.Add(end);
    command.Options.Add(steps);
    var ftl = AddFtlOptions(command, includeCruise: false);
    command.SetAction(parseResult =>
    {
        var first = parseResult.GetValue(start);
        var last = parseResult.GetValue(end);
        var count = parseResult.GetValue(steps);
        if (!double.IsFinite(first) || !double.IsFinite(last) || first <= 0 || last <= 0 || count < 2 || last < first)
            throw new ArgumentException("Cruise range must be positive, ascending, and have at least two steps.");
        var common = ReadFtlOptions(parseResult, ftl);
        var rows = Enumerable.Range(0, count).Select(index =>
        {
            var cruise = first + ((last - first) * index / (count - 1));
            var result = FtlCalculator.CalculateDirect(parseResult.GetValue(distance), common with { CruiseFactorOverride = cruise });
            return new
            {
                cruiseFactor = cruise,
                hours = result.TotalHours,
                days = result.TotalDays,
                apparentC = result.ApparentC,
                fuel = result.FuelRequiredUnits,
                driveWear = result.DriveWearUnits,
                totalCost = result.Cost.TotalCost,
            };
        }).ToArray();
        return WritePayload(FormatRows(rows, parseResult.GetValue(format) ?? "table", ["cruiseFactor", "hours", "days", "apparentC", "fuel", "driveWear", "totalCost"]), parseResult.GetValue(output));
    });
    return command;
}

static Command BuildRouteCommand()
{
    var command = new Command("route", "Plan a sparse-grid route through a generated catalog and price its FTL transit.");
    var plan = new Command("plan", "Find a shortest-distance feasible route and calculate its FTL schedule.");
    var from = new Argument<string>("from") { Description = "Origin catalog id or display name." };
    var to = new Argument<string>("to") { Description = "Destination catalog id or display name." };
    var pack = AddPackOption(plan, "hyg-local-1901-galactic");
    var maxHop = new Option<double>("--max-hop-ly") { Description = "Maximum feasible hop length.", DefaultValueFactory = _ => 12.0 };
    var format = AddFormatOption(plan, "table");
    var output = AddOutputOption(plan);
    plan.Arguments.Add(from);
    plan.Arguments.Add(to);
    plan.Options.Add(maxHop);
    var ftl = AddFtlOptions(plan);
    plan.SetAction(parseResult =>
    {
        var selected = ParsePack(parseResult.GetValue(pack));
        var systems = CatalogPackResolver.Systems(selected);
        var origin = ResolveSystem(systems, parseResult.GetValue(from) ?? string.Empty);
        var destination = ResolveSystem(systems, parseResult.GetValue(to) ?? string.Empty);
        var range = parseResult.GetValue(maxHop);
        if (!double.IsFinite(range) || range <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxHop));
        Console.Error.WriteLine($"Building sparse route graph: {systems.Count.ToString("N0", CultureInfo.InvariantCulture)} systems, {range:0.##} ly hop ceiling…");
        var cost = new RangeBandCostModel([new RangeBand(range, 1.0, "route")]);
        var graph = SparseRouteGraphBuilder.Build(systems, range, cost);
        var route = RoutePlanner.Find(origin.Id, destination.Id, graph);
        if (!route.Found)
            throw new InvalidOperationException($"No route found from '{origin.Name}' to '{destination.Name}' within {range:0.##} ly hops.");

        var byId = systems.ToDictionary(system => system.Id.Value, StringComparer.OrdinalIgnoreCase);
        var hops = route.WaypointIds.Zip(route.WaypointIds.Skip(1), (a, b) => StarCoords.Distance(byId[a].Coords, byId[b].Coords)).ToArray();
        var calculation = FtlCalculator.Calculate(hops, ReadFtlOptions(parseResult, ftl));
        var payload = new
        {
            pack = CatalogPackResolver.Name(selected),
            from = new { id = origin.Id.Value, name = origin.Name },
            to = new { id = destination.Id.Value, name = destination.Name },
            waypoints = route.WaypointIds.Select(id =>
            {
                var system = byId[id];
                var address = SectorMath.DescribeSolCentered(system.Coords);
                return new { id = system.Id.Value, name = system.Name, xLy = system.Coords.X, yLy = system.Coords.Y, zLy = system.Coords.Z, sector = address.Code };
            }).ToArray(),
            hopsLy = hops,
            distanceLy = route.Accumulation.TotalLy,
            calculation,
        };
        var text = parseResult.GetValue(format)!.Equals("table", StringComparison.OrdinalIgnoreCase)
            ? FormatRoute(payload, calculation)
            : Json(payload);
        return WritePayload(text, parseResult.GetValue(output));
    });
    command.Subcommands.Add(plan);
    return command;
}

static Command BuildSectorCommand()
{
    var command = new Command("sector", "Inspect the zero-based AZ##-R## galactocentric address system.");
    var locate = new Command("locate", "Resolve Sol-centered coreward/spinward coordinates to a sector.");
    var coreward = new Option<double>("--coreward-ly") { Description = "+X in the generated catalog frame.", DefaultValueFactory = _ => 0.0 };
    var spinward = new Option<double>("--spinward-ly") { Description = "+Y in the generated catalog frame.", DefaultValueFactory = _ => 0.0 };
    var north = new Option<double>("--north-ly") { Description = "+Z in the generated catalog frame.", DefaultValueFactory = _ => 0.0 };
    var format = AddFormatOption(locate, "table");
    var output = AddOutputOption(locate);
    locate.Options.Add(coreward);
    locate.Options.Add(spinward);
    locate.Options.Add(north);
    locate.SetAction(parseResult =>
    {
        var local = new StarCoords(parseResult.GetValue(coreward), parseResult.GetValue(spinward), parseResult.GetValue(north));
        var global = SectorMath.ToGalactocentric(local);
        var address = SectorMath.DescribeSolCentered(local);
        var result = new
        {
            solCentered = new { xLy = local.X, yLy = local.Y, zLy = local.Z },
            galactocentric = new { xLy = global.X, yLy = global.Y },
            sector = address,
            solSector = SectorMath.SolSectorCode,
        };
        var text = parseResult.GetValue(format)!.Equals("table", StringComparison.OrdinalIgnoreCase)
            ? $"{address.Code}\n{address.Detail}\nSol-centered: coreward {local.X:0.###} ly, spinward {local.Y:0.###} ly, north {local.Z:0.###} ly\nGalactocentric: X {global.X:0.###} ly, Y {global.Y:0.###} ly"
            : Json(result);
        return WritePayload(text, parseResult.GetValue(output));
    });
    var explain = new Command("explain", "Explain the sector grid and Sol's placement.");
    explain.SetAction(_ =>
    {
        Console.WriteLine("AZ##-R## is zero-based: 100 equal 3.6° azimuth slices × 1,000 ly radial bands.");
        Console.WriteLine("AZ00 is centered on the prime reference ray; R00 is the innermost 0–1,000 ly band.");
        Console.WriteLine("Sol is at approximately 26,750 ly from the core and 7.2° azimuth, placing it in AZ02-R26.");
        Console.WriteLine("Generated catalog axes remain Sol-centered: +X coreward, +Y spinward, +Z galactic north.");
        return 0;
    });
    command.Subcommands.Add(locate);
    command.Subcommands.Add(explain);
    return command;
}

static Command BuildMapCommand()
{
    var command = new Command("map", "Render a headless SVG map from a generated catalog pack.");
    var render = new Command("render", "Render dots with spectral color, luminosity size, axes, and a marked Sol.");
    var pack = AddPackOption(render, "hyg-full-150pc");
    var projection = new Option<string>("--projection") { Description = "galactic-plane, local-plane, coreward-elevation, spinward-elevation, or galactocentric-plane.", DefaultValueFactory = _ => "galactic-plane" };
    var sector = new Option<string?>("--sector") { Description = "Optional AZ##-R## filter before rendering." };
    var labels = new Option<bool>("--labels") { Description = "Label Sol and bright catalog entries.", DefaultValueFactory = _ => false };
    var width = new Option<int>("--width") { Description = "SVG width.", DefaultValueFactory = _ => 1600 };
    var height = new Option<int>("--height") { Description = "SVG height.", DefaultValueFactory = _ => 1000 };
    var output = new Option<string?>("--out") { Description = "SVG output path. Without it, SVG is written to stdout." };
    render.Options.Add(projection);
    render.Options.Add(sector);
    render.Options.Add(labels);
    render.Options.Add(width);
    render.Options.Add(height);
    render.Options.Add(output);
    render.SetAction(parseResult =>
    {
        if (!StellarMapProjections.TryParse(parseResult.GetValue(projection), out var selectedProjection))
            throw new ArgumentException("Unknown projection. See map render --help.");
        var selected = ParsePack(parseResult.GetValue(pack));
        var sectorQuery = parseResult.GetValue(sector)?.Trim() ?? string.Empty;
        var entries = CatalogPackResolver.Entries(selected);
        if (sectorQuery.Length > 0)
        {
            entries = entries.Where(entry =>
            {
                var code = SectorMath.DescribeSolCentered(entry.SolRelativeCartesian).Code;
                return code.Equals(sectorQuery, StringComparison.OrdinalIgnoreCase)
                    || code.StartsWith(sectorQuery + "-", StringComparison.OrdinalIgnoreCase);
            }).ToArray();
        }
        var title = $"{CatalogPackResolver.Name(selected)} · {StellarMapProjections.HorizontalAxis(selectedProjection)} / {StellarMapProjections.VerticalAxis(selectedProjection)}";
        var svg = StellarSvgRenderer.Render(entries, selectedProjection, parseResult.GetValue(width), parseResult.GetValue(height), labels: parseResult.GetValue(labels), title: title);
        return WritePayload(svg, parseResult.GetValue(output));
    });
    command.Subcommands.Add(render);
    return command;
}

static FtlCliOptionSet AddFtlOptions(Command command, bool includeProfile = true, bool includeCruise = true)
{
    var profile = new Option<string>("--profile") { Description = "slow, standard, priority, or strategic.", DefaultValueFactory = _ => "standard" };
    var cruise = new Option<double?>("--cruise-factor") { Description = "Override the profile cruise factor (standard=1, strategic=2)." };
    var routeQuality = new Option<double>("--route-quality") { Description = "Mapped route quality, 0 poor to 1 excellent.", DefaultValueFactory = _ => 1.0 };
    var reserve = new Option<double>("--reserve") { Description = "Fuel safety reserve fraction.", DefaultValueFactory = _ => 0.10 };
    var cargo = new Option<double?>("--cargo-tonnes") { Description = "Optional cargo mass in metric tonnes." };
    var capacity = new Option<double?>("--capacity-tonnes") { Description = "Ship cargo capacity in metric tonnes." };
    var ratedLife = new Option<double>("--rated-life") { Description = "Rated drive life in normalized wear units.", DefaultValueFactory = _ => 9_000.0 };
    var fuelPerLy = new Option<double>("--fuel-units-per-ly") { Description = "Baseline normalized fuel units per light-year.", DefaultValueFactory = _ => 100.0 };
    var fuelPrice = new Option<double>("--fuel-price") { Description = "Cost per planned fuel unit.", DefaultValueFactory = _ => 1.0 };
    var wearPrice = new Option<double>("--wear-price") { Description = "Cost per normalized drive-wear unit.", DefaultValueFactory = _ => 0.15 };
    var crewCost = new Option<double>("--crew-hour-cost") { Description = "Crew and operations cost per transit hour.", DefaultValueFactory = _ => 0.0 };
    var timeValue = new Option<double>("--time-value-per-hour") { Description = "Opportunity cost per transit hour.", DefaultValueFactory = _ => 0.0 };

    if (includeProfile)
        command.Options.Add(profile);
    if (includeCruise)
        command.Options.Add(cruise);
    command.Options.Add(routeQuality);
    command.Options.Add(reserve);
    command.Options.Add(cargo);
    command.Options.Add(capacity);
    command.Options.Add(ratedLife);
    command.Options.Add(fuelPerLy);
    command.Options.Add(fuelPrice);
    command.Options.Add(wearPrice);
    command.Options.Add(crewCost);
    command.Options.Add(timeValue);
    return new FtlCliOptionSet(profile, cruise, routeQuality, reserve, cargo, capacity, ratedLife, fuelPerLy, fuelPrice, wearPrice, crewCost, timeValue, includeProfile, includeCruise);
}

static FtlCalculationOptions ReadFtlOptions(System.CommandLine.ParseResult parseResult, FtlCliOptionSet set)
{
    var profileText = set.IncludeProfile ? parseResult.GetValue(set.Profile) : "standard";
    if (!FtlProfileDefinition.TryParse(profileText, out var profile))
        throw new ArgumentException($"Unknown FTL profile '{profileText}'.");
    return new FtlCalculationOptions
    {
        Profile = profile,
        CruiseFactorOverride = set.IncludeCruise ? parseResult.GetValue(set.Cruise) : null,
        RouteQuality = parseResult.GetValue(set.RouteQuality),
        SafetyReserveFraction = parseResult.GetValue(set.Reserve),
        CargoMassTonnes = parseResult.GetValue(set.Cargo),
        ShipCapacityTonnes = parseResult.GetValue(set.Capacity),
        RatedDriveLife = parseResult.GetValue(set.RatedLife),
        FuelUnitsPerLy = parseResult.GetValue(set.FuelPerLy),
        FuelUnitCost = parseResult.GetValue(set.FuelPrice),
        WearUnitCost = parseResult.GetValue(set.WearPrice),
        CrewHourCost = parseResult.GetValue(set.CrewCost),
        TimeValuePerHour = parseResult.GetValue(set.TimeValue),
    };
}

static IReadOnlyList<double> ResolveHops(double? distance, string? hopsText)
{
    if (distance is not null && !string.IsNullOrWhiteSpace(hopsText))
        throw new ArgumentException("Use either --distance-ly or --hops, not both.");
    if (distance is { } direct)
        return [direct];
    if (string.IsNullOrWhiteSpace(hopsText))
        throw new ArgumentException("One of --distance-ly or --hops is required.");
    var values = hopsText.Split([',', ';', ' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
        .Select(value => double.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture))
        .ToArray();
    if (values.Length == 0)
        throw new ArgumentException("--hops must contain at least one positive distance.");
    return values;
}

static CatalogPackId ParsePack(string? value)
{
    if (!CatalogPackResolver.TryParse(value, out var pack))
        throw new ArgumentException($"Unknown catalog pack '{value}'. Use `catalog packs` to list choices.");
    return pack;
}

static StarSystem ResolveSystem(IReadOnlyList<StarSystem> systems, string query)
{
    var exactId = systems.FirstOrDefault(system => system.Id.Value.Equals(query, StringComparison.OrdinalIgnoreCase));
    if (exactId is not null)
        return exactId;
    var exactNames = systems.Where(system => system.Name.Equals(query, StringComparison.OrdinalIgnoreCase)).ToArray();
    if (exactNames.Length == 1)
        return exactNames[0];
    if (exactNames.Length > 1)
        throw new InvalidOperationException($"'{query}' matches multiple systems by name; use a catalog id.");
    var contains = systems.Where(system => system.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).Take(6).ToArray();
    var hint = contains.Length == 0 ? string.Empty : " Candidates: " + string.Join(", ", contains.Select(system => $"{system.Name} [{system.Id.Value}]"));
    throw new InvalidOperationException($"System '{query}' was not found.{hint}");
}

static bool IsSol(CelestialCatalogEntry entry) =>
    entry.Id.Equals("sol", StringComparison.OrdinalIgnoreCase)
    || entry.Id.Equals("0", StringComparison.OrdinalIgnoreCase)
    || entry.Name.Equals("Sol", StringComparison.OrdinalIgnoreCase);

static object ToCatalogRow(CelestialCatalogEntry entry)
{
    var global = SectorMath.ToGalactocentric(entry.SolRelativeCartesian);
    var sector = SectorMath.DescribeSolCentered(entry.SolRelativeCartesian);
    return new
    {
        id = entry.Id,
        name = entry.Name,
        xLy = entry.SolRelativeCartesian.X,
        yLy = entry.SolRelativeCartesian.Y,
        zLy = entry.SolRelativeCartesian.Z,
        galacticXLy = global.X,
        galacticYLy = global.Y,
        distanceLy = entry.SolRelativeCartesian.DistanceFromOrigin,
        sector = sector.Code,
        spectralClass = entry.SpectralClass.ToString(),
        spectralDesignation = entry.SpectralDesignation,
        luminositySolar = entry.LuminositySolar,
        absoluteMagnitude = entry.AbsoluteMagnitude,
        tags = entry.Tags,
    };
}

static object Bounds(IEnumerable<StarCoords> coordinates)
{
    var values = coordinates.ToArray();
    return new
    {
        xLy = new { min = values.Min(value => value.X), max = values.Max(value => value.X) },
        yLy = new { min = values.Min(value => value.Y), max = values.Max(value => value.Y) },
        zLy = new { min = values.Min(value => value.Z), max = values.Max(value => value.Z) },
        maxSolDistanceLy = values.Max(value => value.DistanceFromOrigin),
    };
}

static string FormatSummary(object result, CatalogPackId pack, int count, object bounds, SectorAddress? sector)
{
    var provenance = CatalogPackAccess.GetProvenance(pack);
    var sb = new StringBuilder();
    sb.AppendLine($"Pack:       {CatalogPackResolver.Name(pack)}");
    sb.AppendLine($"Systems:    {count.ToString("N0", CultureInfo.InvariantCulture)}");
    sb.AppendLine($"Frame:      {provenance.CartesianFrame}");
    sb.AppendLine($"Source:     {provenance.SourceFile}");
    sb.AppendLine($"Description:{provenance.SourceDescription}");
    if (sector is not null)
        sb.AppendLine($"Sol sector: {sector.Code} ({sector.Detail})");
    sb.AppendLine("Bounds:     see --format json for structured min/max values");
    return sb.ToString();
}

static string FormatCalculation(FtlCalculationResult result, FtlScheduleEvaluation? schedule)
{
    var sb = new StringBuilder();
    sb.AppendLine($"Profile:          {result.Profile.Name}");
    sb.AppendLine($"Hops:             {result.HopCount} · {string.Join(" → ", result.HopsLy.Select(value => value.ToString("0.###", CultureInfo.InvariantCulture)))} ly");
    sb.AppendLine($"Distance:         {result.TotalDistanceLy:0.###} ly");
    sb.AppendLine($"Cruise factor:    {result.CruiseFactor:0.###}×");
    sb.AppendLine($"Underway:         {result.UnderwayHours:0.###} h");
    sb.AppendLine($"Intermediate:     {result.IntermediateHours:0.###} h");
    sb.AppendLine($"Endpoints:        {result.EndpointHours:0.###} h");
    sb.AppendLine($"Total:            {result.TotalHours:0.###} h · {result.TotalDays:0.###} d");
    sb.AppendLine($"Apparent speed:   {result.EffectiveLyPerDay:0.###} ly/day · {result.ApparentC:0.###} c");
    sb.AppendLine($"Mass multiplier:  {result.MassMultiplier:0.###}× · route condition {result.RouteConditionMultiplier:0.###}×");
    sb.AppendLine($"Fuel:             {result.FuelRequiredUnits:0.###} units ({result.BaseFuelUnits:0.###} base + {result.ReserveFuelUnits:0.###} reserve)");
    sb.AppendLine($"Drive wear:       {result.DriveWearUnits:0.###} · {result.DriveLifeFraction:P1} rated life · {result.MaintenanceBand}");
    sb.AppendLine($"Cost:             {result.Cost.TotalCost:0.###} credits · {result.Cost.CostPerLy:0.###}/ly");
    if (schedule is not null)
        sb.AppendLine($"Window:           {(schedule.Fits ? "fits" : $"short by {schedule.DaysShort} day(s)")} · slack {schedule.SlackHours:0.###} h");
    return sb.ToString();
}

static string FormatRoute(dynamic payload, FtlCalculationResult calculation)
{
    var sb = new StringBuilder();
    sb.AppendLine($"Route: {payload.from.name} → {payload.to.name}");
    sb.AppendLine($"Pack:  {payload.pack}");
    sb.AppendLine($"Hops:  {payload.hopsLy.Length} · {payload.distanceLy:0.###} ly");
    sb.AppendLine("Waypoints:");
    foreach (var point in payload.waypoints)
        sb.AppendLine($"  {point.name} [{point.id}] · {point.sector} · ({point.xLy:0.###}, {point.yLy:0.###}, {point.zLy:0.###}) ly");
    sb.AppendLine();
    sb.Append(FormatCalculation(calculation, null));
    return sb.ToString();
}

static string CatalogCsv(IReadOnlyList<CelestialCatalogEntry> entries)
{
    var sb = new StringBuilder();
    sb.AppendLine("id,name,x_ly,y_ly,z_ly,galactic_x_ly,galactic_y_ly,distance_ly,sector,spectral_class,spectral_designation,luminosity_solar,absolute_magnitude,tags");
    foreach (var entry in entries)
    {
        var row = ToCatalogRow(entry);
        var global = SectorMath.ToGalactocentric(entry.SolRelativeCartesian);
        var sector = SectorMath.DescribeSolCentered(entry.SolRelativeCartesian).Code;
        sb.AppendLine(string.Join(",", [
            Csv(entry.Id), Csv(entry.Name), Number(entry.SolRelativeCartesian.X), Number(entry.SolRelativeCartesian.Y), Number(entry.SolRelativeCartesian.Z),
            Number(global.X), Number(global.Y), Number(entry.SolRelativeCartesian.DistanceFromOrigin), Csv(sector), Csv(entry.SpectralClass.ToString()),
            Csv(entry.SpectralDesignation), Number(entry.LuminositySolar), Number(entry.AbsoluteMagnitude), Csv(string.Join(";", entry.Tags))]));
    }
    return sb.ToString();
}

static string FormatRows<T>(IReadOnlyList<T> rows, string format, IReadOnlyList<string> columns)
{
    if (format.Equals("json", StringComparison.OrdinalIgnoreCase))
        return Json(rows);
    if (format.Equals("csv", StringComparison.OrdinalIgnoreCase))
        return CsvObjects(rows, columns);
    if (rows.Count == 0)
        return "No rows.\n";
    var properties = typeof(T).GetProperties();
    var selected = columns.Select(column => properties.FirstOrDefault(property => property.Name.Equals(column, StringComparison.OrdinalIgnoreCase))).Where(property => property is not null).ToArray();
    var widths = selected.Select(property => Math.Min(32, Math.Max(property!.Name.Length, rows.Max(row => (property.GetValue(row)?.ToString() ?? "").Length)))).ToArray();
    var sb = new StringBuilder();
    sb.AppendLine(string.Join(" | ", selected.Select((property, index) => property!.Name.PadRight(widths[index]))));
    sb.AppendLine(string.Join("-+-", widths.Select(width => new string('-', width))));
    foreach (var row in rows)
        sb.AppendLine(string.Join(" | ", selected.Select((property, index) => TrimCell(property!.GetValue(row)?.ToString() ?? "", widths[index]).PadRight(widths[index]))));
    return sb.ToString();
}

static string CsvObjects<T>(IReadOnlyList<T> rows, IReadOnlyList<string> columns)
{
    var properties = typeof(T).GetProperties();
    var selected = columns.Select(column => properties.FirstOrDefault(property => property.Name.Equals(column, StringComparison.OrdinalIgnoreCase))).Where(property => property is not null).ToArray();
    var sb = new StringBuilder();
    sb.AppendLine(string.Join(",", selected.Select(property => Csv(property!.Name))));
    foreach (var row in rows)
        sb.AppendLine(string.Join(",", selected.Select(property => Csv(property!.GetValue(row)?.ToString()))));
    return sb.ToString();
}

static string TrimCell(string value, int width) => value.Length <= width ? value : value[..Math.Max(0, width - 1)] + "…";
static string Number(double? value) => value is null ? "" : value.Value.ToString("0.############", CultureInfo.InvariantCulture);
static string Csv(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
static string Json(object value) => JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

static int WritePayload(string payload, string? output)
{
    if (string.IsNullOrWhiteSpace(output))
    {
        Console.Write(payload);
        if (!payload.EndsWith(Environment.NewLine, StringComparison.Ordinal))
            Console.WriteLine();
        return 0;
    }
    var fullPath = Path.GetFullPath(output);
    Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
    File.WriteAllText(fullPath, payload, new UTF8Encoding(false));
    Console.WriteLine($"Wrote {fullPath}");
    return 0;
}

static Option<string> AddPackOption(Command command, string defaultValue)
{
    var option = new Option<string>("--pack") { Description = "Generated pack name; see `catalog packs`.", DefaultValueFactory = _ => defaultValue };
    command.Options.Add(option);
    return option;
}

static Option<string> AddFormatOption(Command command, string defaultValue)
{
    var option = new Option<string>("--format") { Description = "table, json, or csv.", DefaultValueFactory = _ => defaultValue };
    command.Options.Add(option);
    return option;
}

static Option<string?> AddOutputOption(Command command)
{
    var option = new Option<string?>("--out") { Description = "Optional output file; otherwise write to stdout." };
    command.Options.Add(option);
    return option;
}

static string FtlExplanation() => """
    Novolis setting FTL model
    =========================

    Baseline equation
    -----------------
    T = Σ(H × d_i ÷ C) + B × (J - 1) + 2E

      T   total transit time in hours
      H   base underway time, default 3 h/ly
      d_i hop distances in light-years
      C   cruise factor; standard is 1× and strategic emergency is 2×
      B   intermediate flythrough/turnaround time, default 6 h
      J   number of hops
      E   endpoint operation time, default 4 h at each end

    A direct 10 ly standard hop is therefore 3 × 10 / 1 + 8 = 38 hours.
    A 10 ly + 5 ly route is 3 × 15 / 1 + 6 + 8 = 59 hours.

    Profile extension
    -----------------
    Commercial profiles multiply the underway term by a documented hours
    factor and multiply resource use by fuel/wear factors. The first three
    profiles match Novolis.Economy.Logistics.TransitProfiles. Strategic
    emergency keeps the existing 2× emergency cruise factor and makes the
    resource penalty explicit.

    Resource extension
    ------------------
    Fuel units are normalized campaign units, not joules. Base fuel is:

      distance × fuel-units-per-ly × profile fuel factor × mass factor × route factor

    A supplied cargo/capacity pair uses the established mass curve
    0.72 + 0.55 × clamp(load fraction, 0, 1.5). Without mass data the
    neutral multiplier is 1.0. Route quality 0..1 maps to a condition factor
    1 + 0.35 × (1 - quality). Reserve, fuel price, wear price, crew cost,
    and time value are all command-line inputs.

    Drive wear and speed
    --------------------
    Drive wear is underway hours × profile wear factor × mass factor × route
    factor. Rated life defaults to 9,000 normalized units; 72% opens the
    elective overhaul window and 100% is burnout-risk. These are setting
    bookkeeping units, intended for reproducible stories and simulations.

    This is a fictional operational model, not a claim about real-world FTL
    physics. Use `--format json` to preserve every input and output field.
    """;

internal sealed record FtlCliOptionSet(
    Option<string> Profile,
    Option<double?> Cruise,
    Option<double> RouteQuality,
    Option<double> Reserve,
    Option<double?> Cargo,
    Option<double?> Capacity,
    Option<double> RatedLife,
    Option<double> FuelPerLy,
    Option<double> FuelPrice,
    Option<double> WearPrice,
    Option<double> CrewCost,
    Option<double> TimeValue,
    bool IncludeProfile,
    bool IncludeCruise);
