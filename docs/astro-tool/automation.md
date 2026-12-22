# Automation recipes

## JSON pipeline

```powershell
$summary = novolis-astro catalog summary --pack hyg-full-500pc --format json | ConvertFrom-Json
$summary.count
$summary.sol.sector
```

```powershell
novolis-astro ftl calculate `
  --hops 18,11.4,7.2 `
  --profile priority `
  --route-quality .82 `
  --cargo-tonnes 240 `
  --capacity-tonnes 900 `
  --format json `
  --out .\transit.json
```

The JSON record is stable enough to archive beside a chapter, route plan, or simulation seed. It includes every calculated term and the selected profile definition.

## CSV for spreadsheets

```powershell
novolis-astro ftl compare --distance-ly 250 --format csv > .\profiles-250ly.csv
novolis-astro catalog query --pack hyg-full-150pc --sector AZ02 --limit 0 --format csv > .\az02.csv
```

## Render artifacts in CI

```powershell
novolis-astro map render `
  --pack hyg-full-150pc `
  --projection galactic-plane `
  --out artifacts\maps\sol-150pc.svg
```

The renderer writes a standalone SVG with no external fonts, images, or JavaScript. It can be uploaded directly as a CI artifact or embedded in generated documentation.

## Reproducible FTL sweep

```powershell
novolis-astro ftl sweep `
  --distance-ly 1000 `
  --cruise-start .5 `
  --cruise-end 3 `
  --steps 26 `
  --profile standard `
  --fuel-price 1.2 `
  --wear-price .18 `
  --format csv `
  --out artifacts\ftl\cruise-sweep.csv
```

This is useful for exploring where schedule savings stop being worth the extra reserve and drive life.
