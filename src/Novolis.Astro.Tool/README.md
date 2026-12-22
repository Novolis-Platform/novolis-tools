<!-- novolis-pkg-brand:start -->
[![Novolis](https://raw.githubusercontent.com/Novolis-Platform/.github/main/brand/logo-icon.png)](https://novolis-platform.github.io/.github/novolis-tools/)

[Novolis](https://github.com/Novolis-Platform) · [Docs](https://novolis-platform.github.io/.github/novolis-tools/) · [Source](https://github.com/Novolis-Platform/novolis-tools)
<!-- novolis-pkg-brand:end -->

# Novolis.Astro.Tool

`novolis-astro` is a headless, scriptable astronomy and setting-operations tool. It is a genuine .NET tool package: it can be installed globally or locally and used without opening Book Studio.

It combines:

- generated HYG-derived stellar packs in Sol-centered galactic Cartesian light-year coordinates;
- zero-based galactocentric sector addressing (`AZ##-R##`);
- catalog filtering and JSON/NDJSON/CSV export;
- sparse-grid route planning that can work against the large 150/250/500 pc packs;
- SVG rendering with coreward-up orientation, Sol marking, spectral color, and luminosity size;
- a reproducible fictional FTL equation with profile, route-condition, mass-load, fuel, wear, reserve, cost, and schedule calculations.

## Install

From nuget.org after the package is released:

```powershell
dotnet tool install --global Novolis.Astro.Tool
```

From the Novolis GitHub Packages feed during development:

```powershell
dotnet tool install --global Novolis.Astro.Tool `
  --add-source https://nuget.pkg.github.com/Novolis-Platform/index.json
```

The command is:

```text
novolis-astro
```

## Catalog quick start

```powershell
novolis-astro catalog packs
novolis-astro catalog summary --pack hyg-full-150pc
novolis-astro catalog query --pack hyg-full-500pc --sector AZ02-R26 --limit 50
novolis-astro catalog export --pack hyg-full-150pc --format ndjson --out .\hyg-150pc.ndjson
```

Available packs include:

| Name | Purpose |
|---|---|
| `near-sol-100` | Johnston near-Sol sample |
| `hyg-local-1901` | Local HYG-style source coordinates |
| `hyg-local-1901-galactic` | Same local rows rotated to galactic axes |
| `hyg-full-150pc` | Full generated 150 pc volume |
| `hyg-full-250pc` | Full generated 250 pc volume |
| `hyg-full-500pc` | Full generated 500 pc volume |
| `hyg-coreward-spinward-150pc` | Directional coreward/spinward volume |

Every catalog row is stored in the generated frame:

```text
+X = galactic coreward
+Y = galactic spinward
+Z = galactic north
origin = Sol
units = light-years
```

## Sector addressing

```powershell
novolis-astro sector explain
novolis-astro sector locate --coreward-ly 0 --spinward-ly 0 --north-ly 0
novolis-astro sector locate --coreward-ly 1000 --spinward-ly 200
```

The address is zero-based and deliberately numeric:

- `AZ00` through `AZ99` are 100 equal azimuth slices, 3.6° each;
- `R00`, `R01`, … are 1,000 ly radial bands measured from the galactic core;
- the slice is centered on its index rather than putting Sol on a boundary;
- Sol is approximately 26,750 ly from the core at 7.2°, so its default address is `AZ02-R26`.

The sector code is galactocentric. The catalog coordinates remain Sol-centered so local map rendering and 3D use are straightforward.

## SVG maps

The default projection is the same orientation used by the cartography workspace: spinward is right and coreward is up.

```powershell
novolis-astro map render `
  --pack hyg-full-150pc `
  --projection galactic-plane `
  --labels `
  --out .\sol-sector-field.svg

novolis-astro map render `
  --pack hyg-full-500pc `
  --sector AZ02-R26 `
  --projection galactic-plane `
  --out .\sol-sector.svg
```

Supported projections:

| Projection | Horizontal | Vertical |
|---|---|---|
| `galactic-plane` | spinward | coreward |
| `local-plane` | coreward | spinward |
| `coreward-elevation` | coreward | galactic north |
| `spinward-elevation` | spinward | galactic north |
| `galactocentric-plane` | galactic X | galactic Y |

The SVG contains `data-id`, `data-name`, and coordinate attributes on every dot, which makes it useful as a rendering artifact as well as a picture.

## FTL equation

The baseline is the equation already used by Books Writer Studio:

```text
T = Σ( H × dᵢ ÷ C ) + B × (J - 1) + 2E
```

Where:

| Symbol | Meaning | Default |
|---|---|---:|
| `T` | total transit hours | calculated |
| `H` | underway time per light-year | 3 h/ly |
| `dᵢ` | individual hop distances | supplied |
| `C` | cruise factor | 1× standard, 2× strategic |
| `B` | intermediate flythrough/turnaround | 6 h |
| `J` | number of hops | supplied |
| `E` | endpoint operation time | 4 h |

Therefore:

```text
10 ly direct, standard = 3 × 10 ÷ 1 + 8 = 38 hours
10 ly + 5 ly, standard = 3 × 15 ÷ 1 + 6 + 8 = 59 hours
```

Calculate one route:

```powershell
novolis-astro ftl calculate --distance-ly 10
novolis-astro ftl calculate --hops 10,5 --profile priority
novolis-astro ftl calculate --hops 10,5 --profile strategic --available-hours 48
```

Compare profile tradeoffs:

```powershell
novolis-astro ftl profiles
novolis-astro ftl compare --distance-ly 100 --format csv --out .\ftl-profiles.csv
novolis-astro ftl sweep --distance-ly 100 --cruise-start .5 --cruise-end 3 --steps 11
novolis-astro ftl explain
```

The three commercial profiles use the same hours/fuel/wear factors as `Novolis.Economy.Logistics`. Strategic emergency adds the existing 2× emergency cruise factor and makes its higher resource penalty explicit.

The extended resource model is intentionally normalized and configurable:

```text
base fuel = distance × fuel-units-per-ly × profile fuel factor × mass factor × route factor
drive wear = underway hours × profile wear factor × mass factor × route factor
route factor = 1 + 0.35 × (1 - route quality)
mass factor = 0.72 + 0.55 × clamp(cargo / capacity, 0, 1.5)
```

Without cargo/capacity inputs, the mass factor is neutral (`1.0`). Fuel units, prices, rated life, crew cost, and time value are campaign accounting inputs—not claims about real-world joules or a real FTL mechanism.

All calculation commands support `--format json`. JSON is the preferred interchange format because it includes the profile, equation inputs, time breakdown, fuel reserve, drive-life fraction, maintenance band, and cost components.

## Route planning plus FTL

```powershell
novolis-astro route plan Sol "Proxima Centauri" `
  --pack hyg-local-1901-galactic `
  --max-hop-ly 12 `
  --profile standard
```

Large catalog route planning uses a spatial cell index rather than the quadratic reference graph builder. The route still uses the published Novolis.Astro cost and Dijkstra planner APIs after the sparse graph is built.

The route command accepts the same resource options as `ftl calculate`, including:

```text
--route-quality 0.75
--reserve 0.20
--cargo-tonnes 800
--capacity-tonnes 1200
--rated-life 22000
--fuel-price 1.4
--wear-price .25
--crew-hour-cost 12
--time-value-per-hour 30
```

## Help and documentation

The CLI help is deliberately verbose:

```powershell
novolis-astro --help
novolis-astro catalog --help
novolis-astro ftl calculate --help
novolis-astro route plan --help
novolis-astro map render --help
```

The repository also contains:

- [`docs/astro-tool/README.md`](../../docs/astro-tool/README.md), command guide and data contracts;
- [`docs/astro-tool/ftl-model.md`](../../docs/astro-tool/ftl-model.md), equation derivation and worked examples;
- [`docs/astro-tool/cartography.md`](../../docs/astro-tool/cartography.md), frames, orientation, and sectorization;
- [`docs/astro-tool/automation.md`](../../docs/astro-tool/automation.md), JSON/CSV pipelines and rendering recipes.

## Scope note

This tool is for the Novolis setting's operational model and generated catalog data. The FTL calculation is reproducible fiction: it gives the books, maps, simulations, and route planners one shared equation without presenting fictional constants as real physics.
