# novolis-cad

`novolis-cad` is the conversational CAD host for people and LLMs. The tool package is `Novolis.Cad.Cli`. The library is `Novolis.Cad.Query`.

Use a C# script when the first model is easier as code. After that, keep the saved `.cadjson` and talk to it with inspect, edit, import, export, and drawing commands. Every mutating command writes the document and prints a report the next command can use. Saves use the CadJson contract: LF, omitted numeric defaults, and compact number arrays.

Package README: [src/Novolis.Cad.Cli/README.md](../src/Novolis.Cad.Cli/README.md). Library session API: [novolis-cad cli.md](https://github.com/Novolis-Platform/novolis-cad/blob/main/docs/cli.md).

## Install

```powershell
dotnet tool install --global Novolis.Cad.Cli
```

Requires the .NET 11 SDK. File-based scripts restore `Novolis.Cad.Query` from GitHub Packages:

```text
https://nuget.pkg.github.com/Novolis-Platform/index.json
```

```powershell
novolis-cad commands --json
novolis-cad formats --json
novolis-cad --help
```

Exit code `0` is success. Exit code `2` is a modeling or file error; the message is on stderr.

## Frame

| Item | Value |
| --- | --- |
| Units | meters |
| Up | +Y |
| Ground | XZ (`CadPlane.Xz`) |
| Front | −Z |
| Right | +X |
| Numbers | decimal point, invariant culture |
| Preview camera | 45° orbit, 45° elevation |

A box uses `--width` on X, `--depth` on Z, and `--height` on Y. A cylinder stands on +Y.

On a named face, `--dx` follows face-right and `--dy` follows face-up. The face frame is right-handed: right × up is the outward normal.

| Face | Normal | Right | Up |
| --- | --- | --- | --- |
| `top` | +Y | +X | −Z |
| `bottom` | −Y | +X | +Z |
| `right` | +X | −Z | +Y |
| `left` | −X | +Z | +Y |
| `back` | +Z | +X | +Y |
| `front` | −Z | −X | +Y |

After a save, CLI faces are the current bounds faces `top`, `bottom`, `front`, `back`, `left`, and `right`. A cylinder also offers `wall`. A sphere or cone offers `surface`. `--degrees` on `wall` is 0 at +X and increases toward +Z.

Do not invent face names. Read `faces --name <solid> --json` after each save. A stored extrude cap named `end` does not survive save and reload; pick the matching bounds face instead.

## LLM loop

An LLM can model a part without writing a new script for every change:

1. `novolis-cad commands --json` and `novolis-cad formats --json`
2. Create, import, or open a document
3. `describe --json`, `tree --json`, and `faces --name <solid> --json`
4. Apply one edit, or a JSON batch with `apply`
5. `export --png` / `--snapshot` and `draw` to check the result
6. `validate --json` to catch intersecting or empty colliders
7. Repeat from step 3

Prefer `--json`. The report names the file, roots, bounds, selected faces, and entity summaries. `--out` is optional on edit commands; the default is to write back to the input file.

Keep one root name per solid. Later commands select by that name. Operand solids consumed by a boolean stay in the file; `tree` lists only the roots an edit can select.

## Formats

| Direction | Formats |
| --- | --- |
| Document | `.cadjson` |
| Import | `.cadjson`, `.json`, `.dxf`, `.stl`, `.obj`, `.step`, `.stp` |
| Export | `.stl`, `.obj`, `.step`, `.dxf`, BOM `.json` / `.csv`, `.nov3djson`, `.cadphys.json`, `.png`, `.svg`, contact-sheet `.png` |
| Convert | any import format to `.cadjson`, `.stl`, `.obj`, `.step`, `.stp`, or `.dxf` |
| Drawing | orthographic `.svg` |
| Blueprint | companion JSON plus HTML / SVG / PDF sheets for wall documents |

`.cadjson` is the working document. Import a foreign file into `.cadjson`, then edit. Export when the next tool needs a mesh, scene, preview, or sheet. `convert` loads the source and writes the destination format in one step.

STEP import reads tessellated and faceted solids. STEP export tessellates the document first. IGES and native vendor files stay outside this tool.

## Create, import, inspect

```powershell
novolis-cad new --out D:\parts\bracket.cadjson --name bracket --json
novolis-cad import D:\parts\plan.dxf --out D:\parts\plan.cadjson --json
novolis-cad import D:\parts\scan.stl --out D:\parts\scan.cadjson --name scan --json
novolis-cad import D:\parts\scan.stl --out D:\parts\bracket.cadjson --name scan --json
novolis-cad import D:\parts\scan.obj --out D:\parts\scan.cadjson --name scan --json
novolis-cad import D:\parts\part.step --out D:\parts\part.cadjson --name part --json
novolis-cad insert D:\parts\cabin.cadjson --from D:\parts\units\stall.cadjson --name stall --at 1.2,0,0.4 --yaw 90 --json
novolis-cad resolve D:\parts\cabin.cadjson --json
novolis-cad import D:\parts\units\stall.cadjson --out D:\parts\cabin.cadjson --merge --name stall --at 1.2,0,0.4 --yaw 90 --json
novolis-cad convert D:\parts\part.step --out D:\parts\part.obj
novolis-cad convert D:\parts\bracket.cadjson --out D:\parts\bracket.dxf
novolis-cad describe D:\parts\bracket.cadjson --name plate --json
novolis-cad tree D:\parts\bracket.cadjson --json
novolis-cad find D:\parts\bracket.cadjson --kind Boolean --json
novolis-cad bounds D:\parts\bracket.cadjson --name plate --json
novolis-cad measure D:\parts\bracket.cadjson --name plate --fluid freshwater --json
novolis-cad validate D:\parts\bracket.cadjson --json
novolis-cad cadspec --emit D:\parts\bracket.cadjson --out D:\parts\bracket.cadspec --json
novolis-cad cadspec D:\parts\bracket.cadspec --json
novolis-cad faces D:\parts\bracket.cadjson --name plate --json
novolis-cad select D:\parts\plan.cadjson --space STAIR --layer L0 --tag opening --json
novolis-cad select D:\ship\calypso.cadjson --name plinth-outfit-BRIDGE-captain-chair --json
novolis-cad tag D:\ship\calypso.cadjson --name plinth-outfit-BRIDGE-captain-chair --add bridge,captain-chair,plinth --space BRIDGE --json
novolis-cad isolate D:\ship\calypso.cadjson --tag captain-chair --out D:\work\chair.cadjson --json
novolis-cad isolate D:\ship\calypso.cadjson --name plinth-outfit-BRIDGE-captain-chair --related --local --out D:\work\plinth.cadjson --json
novolis-cad isolate D:\ship\calypso.cadjson --space BRIDGE --local --out D:\work\bridge.cadjson --json
novolis-cad hole D:\work\plinth.cadjson --name plinth-outfit-BRIDGE-captain-chair --face top --diameter 0.020 --depth 0.020 --json
novolis-cad commit D:\ship\calypso.cadjson --from D:\work\plinth.cadjson --out D:\work\calypso-plinth.cadjson --json
```

`new` writes an empty document. `add` also creates the file when it is missing.

`import` of `.cadjson` copies the document to `--out`. `import --merge` copies a unit `.cadjson` into `--out` as ordinary entities. `--name` prefixes those names. `--at x,y,z` and `--yaw` degrees place the unit. Nested inserts in the unit resolve first. `insert <parent> --from <unit> --name <name>` stores the relative path and placement without flattening. `resolve` copies every insert into the parent and writes one self-contained `.cadjson`. Scale stays 1.

`import` of `.dxf` builds walls, spaces, and openings. `import` of `.stl`, `.obj`, `.step`, or `.stp` stores mesh solids. When `--out` already exists as `.cadjson`, a mesh import **adds** the mesh to that document instead of replacing it. `--name` is the mesh solid name. `convert` writes `.cadjson`, `.stl`, `.obj`, `.step`, or `.dxf` from any import format.

`describe` prints the compact summary. Pass `--name` to scope the report to that solid and list its faces. `find --kind` accepts a `CadEntityKind` name such as `Box`, `Boolean`, or `Mesh`. `select --name` picks one exact name. `isolate` writes that working set as its own `.cadjson`. `--local` rebases the working set to the assembly or space origin. Edit the isolated file, then `commit` writes it back by entity ID and maps local coordinates to document space. `bounds` without `--name` measures the whole document, including cutters. Pass `--name` for one solid. `cadspec --emit` writes a measured `.cadspec`. `cadspec <file.cadspec>` checks envelopes, levels, spaces, openings, and stations. The spec does not generate geometry. `move` translates the named solid in place and keeps its ID, layer, material, and properties.

### JSON report

Mutating commands and inspect commands with `--json` write:

```json
{
  "path": "D:\\parts\\bracket.cadjson",
  "name": "bracket",
  "summary": "…",
  "roots": ["plate"],
  "bounds": {
    "min": [-0.05, -0.005, -0.03],
    "max": [0.05, 0.005, 0.03],
    "size": [0.1, 0.01, 0.06],
    "center": [0, 0, 0]
  },
  "selected": "plate",
  "faces": [
    {
      "name": "top",
      "origin": [0, 0.005, 0],
      "normal": [0, 1, 0],
      "right": [1, 0, 0],
      "up": [0, 0, -1],
      "width": 0.1,
      "height": 0.06
    }
  ],
  "entities": [
    { "id": "…", "kind": "Boolean", "name": "plate", "summary": "…" }
  ]
}
```

Use `faces[].origin` as the face center. Offset the next hole with `--dx` / `--dy` from that center. If the center sits in a through-hole, the sample misses the mesh and the command fails; move the sample or pick another face.

## Add primitives

```powershell
novolis-cad add D:\parts\bracket.cadjson box --name plate --width 0.100 --depth 0.060 --height 0.010 --json
novolis-cad add D:\parts\bracket.cadjson cylinder --name pin --diameter 0.012 --height 0.020 --x 0.040 --json
novolis-cad add D:\parts\bracket.cadjson sphere --name ball --diameter 0.020 --json
novolis-cad add D:\parts\bracket.cadjson cone --name tip --diameter 0.020 --height 0.030 --json
novolis-cad add D:\parts\bracket.cadjson wedge --name ramp --width 0.040 --depth 0.030 --height 0.020 --json
novolis-cad add D:\parts\bracket.cadjson tube --name bush --outer 0.024 --inner 0.016 --height 0.020 --json
novolis-cad add D:\parts\bracket.cadjson pyramid --name cap --width 0.030 --depth 0.030 --height 0.020 --json
```

| Shape | Required sizes |
| --- | --- |
| `box` | `--width --depth --height` |
| `cylinder` | `--diameter --height` |
| `sphere` | `--diameter` |
| `cone` | `--diameter --height` |
| `wedge` | `--width --depth --height` |
| `tube` | `--outer --inner --height` |
| `pyramid` | `--width --depth --height` |

Optional: `--x --y --z` to place the solid, `--rgb 0.7,0.7,0.72` for color in 0–1, `--out` to write a copy.

A duplicate root name fails. Rename or delete the existing solid first.

## Features on a named face

```powershell
novolis-cad hole D:\parts\bracket.cadjson --name plate --face top --diameter 0.008 --json
novolis-cad hole D:\parts\bracket.cadjson --name plate --face top --diameter 0.005 --dx 0.040 --dy 0.020 --json
novolis-cad hole D:\parts\bracket.cadjson --name plate --face top --diameter 0.006 --depth 0.004 --json
novolis-cad extrude D:\parts\bracket.cadjson --name plate --face top --sketch rect --width 0.030 --height 0.030 --amount 0.020 --json
novolis-cad extrude D:\parts\bracket.cadjson --name plate --face top --sketch circle --diameter 0.012 --through --json
novolis-cad extrude D:\parts\bracket.cadjson --name plate --face top --sketch slot --length 0.030 --diameter 0.010 --amount 0.004 --json
novolis-cad extrude D:\parts\bracket.cadjson --name plate --face front --sketch ellipse --width 0.024 --height 0.012 --amount 0.004 --json
novolis-cad extrude D:\parts\bracket.cadjson --name plate --face top --sketch polygon --points "-0.010,-0.008;0.010,-0.008;0,0.010" --amount 0.006 --json
novolis-cad hole D:\parts\bracket.cadjson --name pin --face wall --degrees 90 --diameter 0.004 --json
```

`hole` without `--depth` cuts through the solid and stores a rebuildable `hole` feature on the named root. Change `radius` or `height` on that feature to rebuild. `extrude --through` or `--cut` subtracts. A missing `--amount` on a join extrude is zero and will fail; pass the height of the boss.

| Sketch | Required |
| --- | --- |
| `rect` | `--width --height` |
| `circle` | `--diameter` |
| `slot` | `--length --diameter` |
| `ellipse` | `--width --height` |
| `polygon` | `--points x,y;x,y;x,y` (convex outline) |

## Assemblies and transforms

```powershell
novolis-cad place D:\parts\bracket.cadjson --name pin --on plate --face top --json
novolis-cad weld D:\parts\bracket.cadjson --names plate,pin --json
novolis-cad cut D:\parts\bracket.cadjson --name plate --with pin --json
novolis-cad union D:\parts\bracket.cadjson --name plate --with pin --json
novolis-cad intersect D:\parts\bracket.cadjson --name plate --with pin --json
novolis-cad move D:\parts\bracket.cadjson --name plate --x 0.010 --json
novolis-cad rotate D:\parts\bracket.cadjson --name plate --axis y --degrees 90 --json
novolis-cad mirror D:\parts\bracket.cadjson --name plate --plane yz --json
novolis-cad rename D:\parts\bracket.cadjson --name plate --to base --json
novolis-cad color D:\parts\bracket.cadjson --name base --rgb 0.62,0.64,0.66 --json
novolis-cad material D:\parts\bracket.cadjson --name base --value steel --json
novolis-cad paint D:\parts\bracket.cadjson --name base --value Industrial-yellow --face top --json
novolis-cad decal D:\parts\bracket.cadjson --name base --face top --artwork warning-stripe --u -0.04 --v -0.015 --width 0.08 --height 0.03 --json
novolis-cad looks D:\parts\bracket.cadjson --name base
novolis-cad delete D:\parts\bracket.cadjson --name pin --json
```

`place` sits `--name` on `--on` / `--face`. `weld` unions a contacting selection and keeps the first name. Bounds may meet within 0.2 mm. A gap throws.

`material` sets stock. `paint` sets a coating on the whole solid, or on one named face with `--face`. Paint does not change density. `decal` places artwork on a face. `--u` and `--v` are the unrotated lower-left in face metres. Default `--order` is 0. Same-order footprints cannot overlap. A higher order may sit on a lower order. `looks` reports stock, coating, and ordered face decals.

`cut`, `union`, and `intersect` consume `--with` and keep `--name`. `rotate` turns the solid around its bounds center. `--axis` is `x`, `y`, `z`, `-x`, `-y`, or `-z`. `mirror --plane` is `yz`, `xz`, or `yx` (default `yz`).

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

`apply` creates the document when the file is missing. Numbers may be JSON numbers or invariant strings. Boolean flags are JSON `true`.

| `op` | Fields |
| --- | --- |
| `add` | `shape`, `name`, shape sizes, optional `x` `y` `z` `rgb` |
| `hole` | `name`, `face`, `diameter`, optional `depth` `dx` `dy` `degrees` |
| `extrude` | `name`, `face`, `sketch`, sketch sizes, optional `amount` `through` `cut` `dx` `dy` `degrees` `points` |
| `cut` / `union` / `intersect` | `name`, `with` |
| `place` | `name`, `on`, `face`, optional `dx` `dy` `degrees` |
| `weld` | `names` (comma-separated) |
| `move` | `name`, optional `x` `y` `z` |
| `rotate` | `name`, `axis`, `degrees` |
| `mirror` | `name`, optional `plane` |
| `rename` | `name`, `to` |
| `color` | `name`, `rgb` |
| `delete` | `name` |

If one op fails, the document is not saved. Fix the batch and run it again.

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

`run` forwards `--out`, `--stl`, `--scene`, `--phys`, `--png`, `--svg`, and `--snapshot` to the script. Scripts use the typed library API (`CadPlane`, `CadFace`, `Body`, `Sketch`). They do not take public string selectors.

A script can also open an existing document with `CadSession`:

```csharp
#:property TargetFramework=net11.0
#:property PublishAot=false
#:property PackAsTool=false
#:property ImplicitUsings=enable
#:property Nullable=enable
#:property ManagePackageVersionsCentrally=false
#:package Novolis.Cad.Query@2027.0.*
using Novolis.Cad.Query;

var session = CadSession.Open(@"D:\parts\plate.cadjson");
var plate = session.Solid("plate");
session.Replace("plate", plate.Top.Hole(0.008f));
session.Save(@"D:\parts\plate.cadjson");
return 0;
```

Prefer CLI commands for one-off edits. Prefer a script when the same generator must run again from parameters.

## Export and technical drawings

```powershell
novolis-cad export D:\parts\bracket.cadjson --stl D:\parts\bracket.stl --obj D:\parts\bracket.obj --step D:\parts\bracket.step --dxf D:\parts\bracket.dxf --bom D:\parts\bracket-bom.csv --scene D:\parts\bracket.nov3djson --phys D:\parts\bracket.cadphys.json --png D:\parts\bracket.png --svg D:\parts\bracket.svg --snapshot D:\parts\bracket-sheet.png --orbit 45 --elevation 45 --json
novolis-cad export D:\parts\bracket.cadjson --name plate --stl D:\parts\plate.stl --png D:\parts\plate.png --size 800x600
novolis-cad draw D:\parts\bracket.cadjson --out D:\parts\bracket-drawing.svg --views front,right,top --title bracket
novolis-cad blueprint D:\parts\plan.cadjson --out-dir D:\parts\plan-sheets --context house
novolis-cad render D:\parts\bracket.cadjson --out-dir D:\parts\bracket-stills --preset preview --json
novolis-cad render D:\parts\bracket.cadjson --out-dir D:\parts\bracket-hero --preset standard --views iso,front,top,right --json
novolis-cad render D:\parts\bracket.cadjson --out-dir D:\parts\bracket-shot --cameras D:\parts\bracket-cameras.json --json
novolis-cad render D:\parts\bracket.cadjson --out-dir D:\parts\bracket-orbit --video orbit --seconds 2 --preset preview
novolis-cad render D:\parts\bracket.cadjson --out-dir D:\parts\bracket-preview --engine software --views iso,front,top
novolis-cad render D:\parts\bracket.cadjson --out-dir D:\parts\bracket-cycles --engine cycles --preset preview --json
novolis-cad draw D:\parts\plan.cadjson --out D:\parts\stair-L0.svg --space STAIR --layer L0 --views top,front
novolis-cad export D:\parts\plan.cadjson --png D:\parts\stair-L0.png --space STAIR --layer L0
```

`export` needs at least one of `--stl`, `--obj`, `--step`, `--dxf`, `--bom`, `--scene`, `--phys`, `--png`, `--svg`, or `--snapshot`. `--name` limits STL, OBJ, STEP, and previews to one solid. `--bom` writes JSON or CSV from the path extension. `--phys` writes primitive colliders for an intact box, sphere, or cylinder, and `triangleMesh` colliders for cuts, stored meshes, cones, and wedges. `measure` reports volume, area, mass, weight, centroid, and buoyancy. `--fluid` is `freshwater`, `seawater`, or a density in kg/m³. Set density with `material --value steel` or `properties.density`. Camera options: `--orbit`, `--elevation`, `--aim x,y,z`, `--distance`, `--size WIDTHxHEIGHT`.

`draw` writes an A3 orthographic sheet. Default views are `front,right,top`. Other views: `back`, `left`, `bottom`. Each view keeps boundary, crease, and silhouette edges and prints the projected size in meters. The title block prints the drawn mesh size. `--name` draws one solid. `--space`, `--layer`, and `--tag` keep only the classified entities.

`blueprint` is for documents that already contain walls, spaces, and openings, typically after a DXF import. `--space`, `--layer`, `--tag`, and the matching `--exclude-*` filters keep only the classified walls, spaces, and openings. A solid plate fails with `BP070`, writes no empty sheet, and exits `2`.

`render` tessellates remaining roots, including holes, welds, and fillets, then writes stills. When `<model-name>.cameras.json` sits beside the document and lists cameras, `render` loads the scene once and writes one still per camera. `--cameras` overrides that sibling. `--group` keeps one camera group. `--views` filters camera names. `--views all` writes every sibling camera. If the sibling is missing, default stills are `iso`, `front`, and `top`. An empty sibling camera list writes nothing. Repeated camera names in one batch become `<group>-<name>`. Default `--engine raylib` is the Calypso publication renderer: GPU materials, shadows, bounce, and supersampled edges. `--preset` sets the still size (`preview` 768×432, `standard` 1600×900, `cinematic` 1920×1080, `hero` 3840×2160). Camera JSON stores `eye`, `target`, `fovDeg` or `lensMm`, optional `aspect`, `near`, `far`, `up`, and `fillWatts`. `--ambient` loads bounce volumes. Documents with spaces get one bounce volume when `--ambient` is omitted. `--video orbit|flyby|walk` writes an MP4 and needs FFmpeg on PATH. `--engine cycles` uses Blender 5. `--engine software` writes the same named cameras with the CAD software raster. `--name` renders one solid. Classification filters apply to every engine. Raylib capture is Windows-only. Blueprints and drawings stay on `blueprint` and `draw`.

## How to model a new part

1. Decide the stock: a box, cylinder, tube, imported mesh, or a script.
2. Name every solid. Later commands select by that name.
3. Put features on named faces. Read `faces --json` before choosing `--dx` and `--dy`.
4. Use `place` and `weld` for assemblies. Use `cut` when one solid is already in the document.
5. Check `bounds --json`, a PNG, and `draw` before calling the part done.
6. Keep a script only when the same generator must run again from parameters.

### Plate with holes

```powershell
novolis-cad add D:\parts\plate.cadjson box --name plate --width 0.080 --depth 0.060 --height 0.010 --json
novolis-cad hole D:\parts\plate.cadjson --name plate --face top --diameter 0.008 --json
novolis-cad hole D:\parts\plate.cadjson --name plate --face top --diameter 0.005 --dx 0.030 --dy 0.020 --json
novolis-cad export D:\parts\plate.cadjson --png D:\parts\plate.png --snapshot D:\parts\plate-sheet.png
novolis-cad draw D:\parts\plate.cadjson --out D:\parts\plate-drawing.svg --views front,right,top --title plate
```

### Boss, then a pin

```powershell
novolis-cad extrude D:\parts\bracket.cadjson --name plate --face top --sketch rect --width 0.030 --height 0.030 --amount 0.020 --json
novolis-cad add D:\parts\bracket.cadjson cylinder --name pin --diameter 0.012 --height 0.020 --json
novolis-cad place D:\parts\bracket.cadjson --name pin --on plate --face top --json
novolis-cad weld D:\parts\bracket.cadjson --names plate,pin --json
```

### Imported mesh, then a cut

```powershell
novolis-cad import D:\parts\scan.stl --out D:\parts\housing.cadjson --name scan --json
novolis-cad add D:\parts\housing.cadjson cylinder --name bore --diameter 0.010 --height 0.040 --json
novolis-cad cut D:\parts\housing.cadjson --name scan --with bore --json
```

Mesh booleans are approximate. Prefer analytic primitives when the part can be built from them.

### Floor plan to sheets

```powershell
novolis-cad import D:\parts\plan.dxf --out D:\parts\plan.cadjson --json
novolis-cad describe D:\parts\plan.cadjson --json
novolis-cad blueprint D:\parts\plan.cadjson --out-dir D:\parts\plan-sheets --context house
```

## Command catalog

| Command | Role |
| --- | --- |
| `commands` | List every command |
| `formats` | List import and export formats |
| `new` | Create an empty `.cadjson` |
| `import` | Bring in `.cadjson`, `.dxf`, `.stl`, `.obj`, `.step`, or `.stp` |
| `convert` | Convert between cadjson, DXF, STL, OBJ, and STEP |
| `describe` | Summarize a document |
| `find` | Find entities by kind and/or name |
| `select` | Include/exclude by name, kind, property, layer, space, and tag |
| `isolate` | Copy a working set into a small `.cadjson` that keeps IDs |
| `commit` | Write an isolated working set back into the parent by entity ID |
| `bounds` | Measure the document or one solid |
| `faces` | List named faces on a solid |
| `tree` | List root solids |
| `add` | Add a primitive |
| `hole` | Cut a circular hole on a named face |
| `extrude` | Join or cut a sketch on a named face |
| `cut` / `union` / `intersect` | Boolean two named solids |
| `place` | Sit a solid on another solid's face |
| `weld` | Union touching named solids |
| `move` / `rotate` / `mirror` | Transform a named solid |
| `rename` / `color` / `material` / `delete` | Housekeeping and stock |
| `paint` / `decal` / `looks` | Face coating, layered decals, and look report |
| `apply` | Run a JSON array of modeling operations |
| `run` | Run a C# file-based Cad.Query script |
| `export` | STL, OBJ, STEP, DXF, scene, phys, PNG, SVG, contact sheet |
| `draw` | Orthographic technical drawing SVG |
| `blueprint` | Wall / space / opening sheets |
| `render` | Raylib, Cycles, or software stills from remaining roots |

`novolis-cad <command> --help` prints the flags for that command.

## Limits

- Analytic `.cadjson` solids are the modeling core. Mesh import and mesh booleans are approximate.
- After save, CLI faces are bounds faces. Stored extrude names such as `end` are for in-memory scripts before the first save.
- `draw` is an orthographic feature-edge sheet with overall size. It is not a hidden-line, section, or GD&T engine.
- `blueprint` expects walls, spaces, and openings.
- STEP import reads tessellated and faceted solids. Analytic NURBS B-rep without loops or tessellation is rejected.
- DXF export maps CAD +Y up to DXF +Z up.
- A face sample that misses the mesh throws. Offset with `--dx` / `--dy`, or pick another face.

## Related

| Package | Notes |
| --- | --- |
| `Novolis.Cad.Query` | Typed Workplane, Body, and `CadSession` API |
| `Novolis.Cad.Dxf` | DXF import |
| `Novolis.Cad.Blueprint` | Wall / space / opening sheets |
| `Novolis.Cad.Primitives` | `.cadjson` DTOs |
