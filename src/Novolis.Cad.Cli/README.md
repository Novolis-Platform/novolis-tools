<!-- novolis-pkg-brand:start -->
[![Novolis](https://raw.githubusercontent.com/Novolis-Platform/.github/main/brand/logo-icon.png)](https://novolis-platform.github.io/.github/novolis-tools/)

[Novolis](https://github.com/Novolis-Platform) · [Docs](https://novolis-platform.github.io/.github/novolis-tools/) · [Source](https://github.com/Novolis-Platform/novolis-tools)
<!-- novolis-pkg-brand:end -->

# Novolis.Cad.Cli

`novolis-cad` is a conversational CAD host for people and LLMs. It opens an existing `.cadjson`, inspects it, adds or edits named solids, imports `.dxf`, `.stl`, `.obj`, and `.step`, converts among those formats, runs a C# script for the first model, and exports previews, meshes, scenes, and technical drawings.

Full command reference, apply schema, and modeling recipes: [docs/cad-cli.md](../../docs/cad-cli.md).

Units are **meters**. **+Y is up**. Ground is `CadPlane.Xz`. Numbers use a decimal point.

## Install

```powershell
dotnet tool install --global Novolis.Cad.Cli
```

Requires .NET 11 SDK. Restore `Novolis.*` from GitHub Packages (`https://nuget.pkg.github.com/Novolis-Platform/index.json`) when a script uses `Novolis.Cad.Query`.

```powershell
novolis-cad commands --json
novolis-cad formats --json
```

## LLM loop

An LLM can model a part without writing a new script for every change:

1. `novolis-cad commands --json` and `novolis-cad formats --json`
2. Create or import a document
3. `describe --json` and `faces --name <solid> --json`
4. Apply one edit, or a JSON batch with `apply`
5. `export --png` / `--snapshot` and `draw` to check the result
6. Repeat from step 3

Every mutating command writes the document and prints a report. Saves use the CadJson contract: LF, omitted numeric defaults, and compact number arrays. `--json` includes roots, bounds, selected faces, and entity summaries. `--out` is optional; the default is to write back to the input file.

## Create, import, inspect

```powershell
novolis-cad new --out D:\parts\bracket.cadjson --name bracket --json
novolis-cad import D:\parts\plan.dxf --out D:\parts\plan.cadjson --json
novolis-cad import D:\parts\scan.stl --out D:\parts\scan.cadjson --name scan --json
novolis-cad import D:\parts\scan.stl --out D:\parts\bracket.cadjson --name scan --json
novolis-cad describe D:\parts\bracket.cadjson --name plate --json
novolis-cad tree D:\parts\bracket.cadjson --json
novolis-cad find D:\parts\bracket.cadjson --kind Boolean --json
novolis-cad select D:\parts\plan.cadjson --space STAIR --layer L0 --tag opening --json
novolis-cad tag D:\ship\calypso.cadjson --contains captain-chair --add bridge,captain-chair --space BRIDGE --json
novolis-cad isolate D:\ship\calypso.cadjson --name plinth-outfit-BRIDGE-captain-chair --related --local --out D:\work\plinth.cadjson --json
novolis-cad isolate D:\ship\calypso.cadjson --space BRIDGE --local --out D:\work\bridge.cadjson --json
novolis-cad commit D:\ship\calypso.cadjson --from D:\work\plinth.cadjson --json
novolis-cad bounds D:\parts\bracket.cadjson --name plate --json
novolis-cad measure D:\parts\bracket.cadjson --name plate --json
novolis-cad validate D:\parts\bracket.cadjson --json
novolis-cad cadspec --emit D:\parts\bracket.cadjson --out D:\parts\bracket.cadspec --json
novolis-cad cadspec D:\parts\bracket.cadspec --json
novolis-cad faces D:\parts\bracket.cadjson --name plate --json
```

Import accepts `.cadjson`, `.dxf`, `.stl`, `.obj`, `.step`, and `.stp`. A DXF floor plan becomes walls, spaces, and openings. STL, OBJ, and STEP become mesh solids. When `--out` already exists as `.cadjson`, a mesh import adds the mesh to that document. `convert` writes `.cadjson`, `.stl`, `.obj`, `.step`, or `.dxf`.

A self-contained unit stays a separate `.cadjson` while you author it. `insert` places that file by relative path. `resolve` copies it into the parent as ordinary entities. `import --merge` copies immediately. The published file is one `.cadjson`.

```powershell
novolis-cad insert D:\parts\cabin.cadjson --from D:\parts\units\stall.cadjson --name stall --at 1.2,0,0.4 --yaw 90 --json
novolis-cad resolve D:\parts\cabin.cadjson --json
novolis-cad import D:\parts\units\stall.cadjson --out D:\parts\cabin.cadjson --merge --name stall --json
```

## Model and adjust

Add a primitive. The file is created when it does not exist.

```powershell
novolis-cad add D:\parts\bracket.cadjson box --name plate --width 0.100 --depth 0.060 --height 0.010 --json
novolis-cad add D:\parts\bracket.cadjson cylinder --name pin --diameter 0.012 --height 0.020 --x 0.040 --json
novolis-cad add D:\parts\bracket.cadjson tube --name bush --outer 0.024 --inner 0.016 --height 0.020 --json
```

Shapes: `box`, `cylinder`, `sphere`, `cone`, `wedge`, `tube`, `pyramid`. Optional `--rgb 0.7,0.7,0.72` and `--x --y --z`.

Named faces after a save are `top`, `bottom`, `front`, `back`, `left`, `right`, plus `wall` on a cylinder and `surface` on a sphere or cone. `--dx` follows face-right. `--dy` follows face-up. `--degrees` turns `wall`.

```powershell
novolis-cad hole D:\parts\bracket.cadjson --name plate --face top --diameter 0.008 --json
novolis-cad hole D:\parts\bracket.cadjson --name plate --face top --diameter 0.005 --dx 0.040 --dy 0.020 --json
novolis-cad extrude D:\parts\bracket.cadjson --name plate --face top --sketch rect --width 0.030 --height 0.030 --amount 0.020 --json
novolis-cad extrude D:\parts\bracket.cadjson --name plate --face top --sketch circle --diameter 0.012 --through --json
novolis-cad extrude D:\parts\bracket.cadjson --name plate --face top --sketch slot --length 0.030 --diameter 0.010 --amount 0.004 --json
novolis-cad place D:\parts\bracket.cadjson --name pin --on plate --face top --json
novolis-cad weld D:\parts\bracket.cadjson --names plate,pin --json
novolis-cad cut D:\parts\bracket.cadjson --name plate --with pin --json
novolis-cad union D:\parts\bracket.cadjson --name plate --with pin --json
novolis-cad move D:\parts\bracket.cadjson --name plate --x 0.010 --json
novolis-cad rotate D:\parts\bracket.cadjson --name plate --axis y --degrees 90 --json
novolis-cad mirror D:\parts\bracket.cadjson --name plate --plane yz --json
novolis-cad mirror D:\parts\bracket.cadjson --name plate --plane yz --copy-as mirrored-plate --json
novolis-cad rename D:\parts\bracket.cadjson --name plate --to base --json
novolis-cad color D:\parts\bracket.cadjson --name base --rgb 0.62,0.64,0.66 --json
novolis-cad material D:\parts\bracket.cadjson --name base --value Stainless --json
novolis-cad paint D:\parts\bracket.cadjson --name base --value Industrial-yellow --face top --json
novolis-cad decal D:\parts\bracket.cadjson --name base --face top --artwork warning-stripe --u -0.04 --v -0.015 --width 0.08 --height 0.03 --json
novolis-cad looks D:\parts\bracket.cadjson --name base
novolis-cad delete D:\parts\bracket.cadjson --name pin --json
```

`extrude --through` or `--cut` subtracts. A missing `--depth` on `hole` cuts through the solid. `material` is stock. `paint` is a coating and does not change density. `decal --order` defaults to 0. Same-order footprints cannot overlap.

For closed, consistently wound mesh operands, subtraction uses the manifold boolean kernel, including repeated openings in a hollow shell. Non-manifold legacy operands use the existing mesh path. Validate the result and inspect the openings; a successful command alone does not establish pressure integrity.

### Profiles, loft, smoothing, and clearance envelopes

`profile` adds a closed planar sketch from world-space XYZ triples in meters. List the profiles in station order for `loft`; the loft remains a CAD feature linked to those sketches. Resampling can leave collinear triangles in the end caps; validate and inspect the result before using it as a solid boundary.

```powershell
novolis-cad profile D:\parts\fairing.cadjson --name aft --points '-1,-1,0;1,-1,0;1,1,0;-1,1,0'
novolis-cad profile D:\parts\fairing.cadjson --name bow --points '-0.5,-0.5,3;0.5,-0.5,3;0.5,0.5,3;-0.5,0.5,3'
novolis-cad loft D:\parts\fairing.cadjson --name fairing --profiles aft,bow
novolis-cad smooth D:\parts\hull.cadjson --name hull-source --subdivisions 1 --iterations 1 --strength 0.15 --feature-angle 60 --protect equipment --clearance 0.05 --out D:\parts\hull-review.cadjson
novolis-cad extend-shell D:\parts\hull.cadjson --name pressure-shell --with added-stock --out D:\parts\hull-review.cadjson
novolis-cad wrap D:\parts\hull.cadjson --name clearance-envelope --around equipment,passenger-module --clearance 0.10 --thickness 0.02
```

`smooth` changes a uniquely named stored mesh, including a mesh consumed by later features. It uses optional Loop subdivision and Taubin smoothing, preserves boundary vertices, rejects face reversals and refuses to save newly reported mesh-health defects in dependent roots. `--feature-angle` preserves edges at or above the specified angle during both subdivision and smoothing; it is an angle-based rule, not a named-edge selector. `--protect` checks triangle intersections and the measured gap to each listed solid. These checks do not prove full containment, exact minimum clearance, absence of self-intersection, or pressure integrity; inspect and independently validate a result. Use `--out` to review a separate copy.

`extend-shell` adds an independent primitive or mesh to the solid stock **before** the named shell feature hollows it. The shell and its downstream openings stay in the feature chain. Mesh-health validation is not a pressure, clearance, or self-intersection certification. Inspect the result and its interfaces separately.

`wrap` creates a **static, axis-aligned box-shaped shell** around the evaluated meshes of the explicitly named roots. The clearance and thickness are in meters, with a small numerical margin. It is a conservative envelope for planning, not a conformal or styled hull, and does not update automatically as the contents move. Unlisted objects, openings, pressure seals, and structural strength are not assessed. Use additional fit and intersection checks for the finished design.

## Batch apply

Write the operations an LLM already decided, then run them as one step:

```json
[
  { "op": "add", "shape": "box", "name": "plate", "width": 0.100, "depth": 0.060, "height": 0.010 },
  { "op": "hole", "name": "plate", "face": "top", "diameter": 0.008 },
  { "op": "add", "shape": "cylinder", "name": "pin", "diameter": 0.012, "height": 0.020, "x": 0.040 },
  { "op": "place", "name": "pin", "on": "plate", "face": "top" },
  { "op": "weld", "names": "plate,pin" }
]
```

```powershell
novolis-cad apply D:\parts\bracket.cadjson --ops D:\parts\bracket.ops.json --json
```

Apply ops: `add`, `hole`, `extrude`, `cut`, `union`, `intersect`, `place`, `weld`, `move`, `rotate`, `mirror`, `rename`, `color`, `delete`.

## Scripts for the first model

Use a C# file-based app when the first shape is easier as code. After that, edit the saved `.cadjson` with the commands above.

```csharp
#:property TargetFramework=net11.0
#:property PublishAot=false
#:property PackAsTool=false
#:property ImplicitUsings=enable
#:property Nullable=enable
#:property ManagePackageVersionsCentrally=false
#:package Novolis.Cad.Query@2027.0.*
using Novolis.Cad.Query;
using Novolis.Cad.Query.Bodies;

return CadScript.Run(args, Build);

static Body Build()
{
    var plate = Body.Box(0.100f, 0.060f, 0.010f, "plate");
    plate += plate.Top.Extrude(Sketch.Rect(0.030f, 0.030f), amount: 0.020f);
    plate -= plate.Top.Extrude(Sketch.Circle(0.012f), through: true);
    return plate;
}
```

```powershell
novolis-cad run D:\parts\plate.cs --out D:\parts\plate.cadjson --stl D:\parts\plate.stl --png D:\parts\plate.png --svg D:\parts\plate.svg --snapshot D:\parts\plate-sheet.png
```

## Export and technical drawings

```powershell
novolis-cad export D:\parts\bracket.cadjson --stl D:\parts\bracket.stl --bom D:\parts\bracket-bom.csv --scene D:\parts\bracket.nov3djson --phys D:\parts\bracket.cadphys.json --png D:\parts\bracket.png --svg D:\parts\bracket.svg --snapshot D:\parts\bracket-sheet.png --orbit 45 --elevation 45 --json
novolis-cad draw D:\parts\bracket.cadjson --out D:\parts\bracket-drawing.svg --views front,right,top --title bracket
novolis-cad blueprint D:\parts\plan.cadjson --out-dir D:\parts\plan-sheets --context house
novolis-cad render D:\parts\bracket.cadjson --out-dir D:\parts\bracket-stills --preset preview --json
novolis-cad render D:\parts\bracket.cadjson --out-dir D:\parts\bracket-orbit --video orbit --preset preview
novolis-cad draw D:\parts\plan.cadjson --out D:\parts\stair-L0.svg --space STAIR --layer L0 --views top,front
novolis-cad export D:\parts\plan.cadjson --png D:\parts\stair-L0.png --space STAIR --layer L0
```

Preview cameras default to 45° orbit and 45° elevation. `draw` writes an A3 orthographic sheet with overall size. Views: `front`, `back`, `left`, `right`, `top`, `bottom`. `blueprint` is for documents that already contain walls, spaces, and openings. A solids-only document exits `2`. `render` writes remaining-root stills; default engine is Raylib, the same GPU path Calypso uses for publication. `--engine cycles` and `--engine software` stay available. `select`, `draw`, `export`, `blueprint`, and `render` accept `--space`, `--layer`, `--tag`, and the matching `--exclude-*` filters.

## How to model a new part

1. Decide the stock: a box, cylinder, tube, or imported mesh.
2. Name every solid. Later commands select by that name.
3. Put features on named faces. Read `faces --json` before choosing `--dx` and `--dy`.
4. Use `place` and `weld` for assemblies. Use `cut` when one solid is already in the document.
5. Check `bounds --json`, a PNG, and `draw` before calling the part done.
6. Keep a script only when the same generator must run again from parameters.

A face sample that misses the mesh, such as the center of a through-hole, throws. Offset the next hole with `--dx` / `--dy`, or pick another face.

## Related

| Package | Notes |
|---------|-------|
| `Novolis.Cad.Query` | Typed Workplane, Body, and `CadSession` API |
| `Novolis.Cad.Dxf` | DXF import |
| `Novolis.Cad.Blueprint` | Wall / space / opening sheets |
