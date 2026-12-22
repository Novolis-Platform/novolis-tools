# `novolis-astro` command guide

`novolis-astro` is the command-line companion for the generated stellar catalog and the setting's FTL transit model.

## Command tree

```text
novolis-astro
├── catalog
│   ├── packs
│   ├── summary
│   ├── query
│   └── export
├── ftl
│   ├── profiles
│   ├── explain
│   ├── calculate
│   ├── compare
│   └── sweep
├── route
│   └── plan
├── sector
│   ├── locate
│   └── explain
└── map
    └── render
```

Every data-producing command supports `--format json`; catalog queries and pack listings also support `csv`. File output uses `--out`. Without `--out`, output goes to stdout so the tool composes naturally with PowerShell, Bash, jq, and CI artifacts.

## Catalog workflow

```powershell
novolis-astro catalog packs
novolis-astro catalog summary --pack hyg-full-500pc --format json > .\full500-summary.json
novolis-astro catalog query --pack hyg-full-500pc --sector AZ02-R26 --limit 0 --format csv > .\sol-sector.csv
novolis-astro catalog export --pack hyg-full-500pc --format ndjson --out .\full500.ndjson
```

`query --limit 0` means unlimited. The default limit is 100 to prevent accidental terminal floods.

Filters are deliberately based on the same coordinate vocabulary as the cartography workspace:

- `--match` searches id and display name;
- `--sector` accepts an exact `AZ##-R##` or an `AZ##` prefix;
- `--max-distance-ly` measures from Sol in the catalog frame;
- `--min-radius-ly` and `--max-radius-ly` measure galactocentric planar radius;
- `--min-north-ly` and `--max-north-ly` filter galactic Z.

## Route workflow

Use the small local pack for fast interactive experiments, then move to a full generated volume when the route needs a wider candidate field:

```powershell
novolis-astro route plan Sol "Proxima Centauri" --pack hyg-local-1901-galactic
novolis-astro route plan Sol "Wolf 359" --pack hyg-full-150pc --max-hop-ly 12 --format json
```

The planner resolves exact catalog ids first, then exact names, then reports name candidates for an unmatched query. A large pack is indexed into cubic cells of `max-hop-ly`; only neighboring cells need distance checks. This avoids the reference builder's all-pairs comparison.

The path cost is currently geometric distance with a configurable maximum hop. That is intentionally separate from FTL transit time: route choice and operating profile are different decisions. The selected path is then passed into the FTL model, which reports the schedule and operating resources.

## Sector workflow

```powershell
novolis-astro sector locate --coreward-ly 0 --spinward-ly 0
novolis-astro sector locate --coreward-ly 500 --spinward-ly -300 --format json
```

The default sector grid is:

```text
angular slices: 100
slice width:    3.6 degrees
radial bands:   1,000 ly
index origin:   zero
prime ray:      0 degrees
Sol:            approximately AZ02-R26
```

The angular slice is centered on its index. This is why Sol is inside `AZ02`, not placed on a meridian or slice boundary.

## Map workflow

```powershell
novolis-astro map render --pack hyg-full-150pc --out .\150pc.svg
novolis-astro map render --pack hyg-full-500pc --sector AZ02-R26 --labels --out .\sol-sector.svg
novolis-astro map render --pack hyg-full-150pc --projection coreward-elevation --out .\elevation.svg
```

The generated SVG is plain and inspectable. It includes a stable data attribute for every point, so downstream tools can attach interactivity without reverse engineering pixel positions.

## Exit behavior

- `0`: command completed;
- `1`: calculation, route, or file error;
- `2`: command-line usage error from System.CommandLine.

Errors are written to stderr by the command host. Progress from large route graph construction is also written to stderr, leaving stdout clean for JSON/CSV pipelines.
