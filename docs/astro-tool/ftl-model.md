# FTL model: equation, assumptions, and implications

## What is shared

Books Writer Studio already used this timing model for continuity checks:

```text
hours(hops, cruise) = Σ(3 × hopLy ÷ cruise)
                       + 6 × (hopCount - 1)
                       + 4 × 2
```

The command-line model preserves those constants and makes each term visible. A one-hop route has no intermediate flythrough. A two-hop route has one. A zero-hop route is a no-op and consumes no endpoint time.

## Worked examples

### Direct standard route

```text
hops = [10]
cruise = 1
underway = 3 × 10 ÷ 1 = 30 h
intermediate = 0 h
endpoints = 4 × 2 = 8 h
total = 38 h = 1.583 d
```

### Two-hop standard route

```text
hops = [10, 5]
cruise = 1
underway = 3 × (10 + 5) ÷ 1 = 45 h
intermediate = 6 × (2 - 1) = 6 h
endpoints = 8 h
total = 59 h = 2.458 d
```

### Strategic emergency route

```text
hops = [10]
cruise = 2
underway = 3 × 10 ÷ 2 = 15 h
endpoints = 8 h
total = 23 h
```

The emergency route saves 15 hours over standard, but its profile has a larger fuel and wear factor. The model makes that trade visible instead of hiding it in a single speed number.

## Profile factors

| Profile | Hours | Fuel | Wear | Default cruise |
|---|---:|---:|---:|---:|
| slow-economic | 1.55× | 0.72× | 0.45× | 1× |
| standard-commercial | 1× | 1× | 1× | 1× |
| priority-commercial | 0.62× | 1.85× | 2.4× | 1× |
| strategic-emergency | 1× | 2.75× | 4.5× | 2× |

The first three match the public `Novolis.Economy.Logistics.TransitProfiles` values. Strategic emergency is the CLI's explicit extension of the existing continuity service's `EmergencyCruise = 2` behavior.

## Route conditions

`--route-quality` is a normalized planner input:

```text
route factor = 1 + 0.35 × (1 - route quality)
```

Examples:

| Quality | Factor |
|---:|---:|
| 1.00 mapped lane | 1.000× |
| 0.75 | 1.088× |
| 0.50 | 1.175× |
| 0.00 poorly mapped | 1.350× |

The same factor affects underway time, fuel, and wear. This represents navigation uncertainty, field instability, and conservative margins in one configurable scenario knob.

## Mass loading

When both `--cargo-tonnes` and `--capacity-tonnes` are supplied:

```text
load = cargo / capacity
mass factor = 0.72 + 0.55 × clamp(load, 0, 1.5)
```

That curve is shared with the commercial logistics library's drive-wear model. It is deliberately not used to change the geometric distance: cargo affects what it costs to make the transit, not where the stars are.

Without mass data, the CLI uses a neutral multiplier of `1.0`. This avoids silently pretending that an unmodeled ship is empty.

## Drive life

```text
drive wear = underway hours × profile wear factor × mass factor × route factor
life fraction = drive wear / rated life
```

The default light-hull rated life is 9,000 normalized units. The tool labels:

- below 72%: `within-elective-window`;
- 72% through less than 100%: `overhaul-window`;
- 100% and above: `burnout-risk`.

Use `--rated-life 22000` for the setting's mega/bulk band.

## Cost model

Fuel, wear, crew, and time-value costs are independent inputs:

```text
fuel cost = planned fuel units × fuel price
wear cost = drive wear × wear price
crew cost = total hours × crew-hour cost
time cost = total hours × time-value per hour
total = fuel + wear + crew + time
```

These are campaign credits or accounting units. The point is not to claim a universal currency; it is to make “faster” answerable in the same scenario as “more expensive” and “closer to overhaul.”

## Schedule questions

`--available-hours` produces:

```text
slack = available window - required transit
days short = ceil(-slack / 24) when slack is negative
```

This is the command-line equivalent of the existing book-continuity check, but it can be used against arbitrary route plans and JSON data.

## What the model does not claim

This is not a real-world FTL theory and does not derive a warp metric, exotic matter requirement, or relativistic stress tensor. It is a transparent setting equation. Its value is consistency: the same assumptions can drive prose, cartography, route tables, economics, and simulation tests.
