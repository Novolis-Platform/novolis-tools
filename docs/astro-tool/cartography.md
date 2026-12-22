# Cartography frame and sectorization

## Local catalog frame

The generated HYG packs are normalized around Sol:

```text
origin: Sol
+X: coreward
+Y: spinward
+Z: galactic north
units: light-years
```

That frame is suitable for 3D rendering because Sol is exactly `(0, 0, 0)` and local offsets do not require a renderer to guess which way “up” is.

## Galactocentric conversion

The sector system is global, so the tool converts local coordinates using the same reference assumptions as the cartography workspace:

```text
Sol radius: 26,750 ly
Sol azimuth: 7.2°
```

For a local point `(coreward, spinward)`:

1. subtract coreward distance from Sol's radial distance;
2. rotate the resulting radial/tangential offset by Sol's azimuth;
3. describe the resulting global X/Y position in polar bands.

The transformation does not mutate the catalog. `catalog export` includes both local coordinates and derived galactocentric X/Y.

## Orientation

The default SVG map uses the presentation basis:

```text
horizontal = +spinward
vertical   = +coreward
```

This puts the galactic coreward direction up, matching the intended visual convention. The `galactocentric-plane` projection is available when a global X/Y view is desired.

## AZ/R address

```text
AZ00 … AZ99 = 100 equal angular slices
R00 …       = 1,000 ly radial bands
```

The prime reference ray is 0°. Each slice is 3.6° wide and centered on its index. Thus AZ02 covers approximately 5.4° through 9.0°, placing Sol at 7.2° in the middle of its slice. Sol is in radial band R26 because 26,000 ≤ 26,750 < 27,000.

This gives a readable address without using letters as an artificial sequence and without making Sol a meridian.

## Filtering examples

```powershell
# Everything in Sol's sector from the 150 pc generated volume.
novolis-astro catalog query --pack hyg-full-150pc --sector AZ02-R26 --limit 0

# The coreward half of a local render, keeping the same global slice address.
novolis-astro catalog query --pack hyg-full-500pc --min-radius-ly 26000 --max-radius-ly 27000 --limit 0

# Vertical slice for inspection of north/south spread.
novolis-astro catalog query --pack hyg-full-250pc --min-north-ly -100 --max-north-ly 100 --limit 0
```
