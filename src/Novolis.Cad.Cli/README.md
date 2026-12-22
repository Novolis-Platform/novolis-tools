<!-- novolis-pkg-brand:start -->
[![Novolis](https://raw.githubusercontent.com/Novolis-Platform/.github/main/brand/logo-icon.png)](https://novolis-platform.github.io/.github/novolis-tools/)

[Novolis](https://github.com/Novolis-Platform) · [Docs](https://novolis-platform.github.io/.github/novolis-tools/) · [Source](https://github.com/Novolis-Platform/novolis-tools)
<!-- novolis-pkg-brand:end -->

# Novolis.Cad.Cli

`novolis-cad` runs fluent CAD scripts and describes or exports `.cadjson` documents.

## Install

```powershell
dotnet tool install --global Novolis.Cad.Cli
```

Requires .NET 11 SDK. Scripts use `Novolis.Cad.Query`.

## Quick start

```powershell
novolis-cad run d:\parts\plate.cs --out d:\parts\plate.cadjson --stl d:\parts\plate.stl --png d:\parts\plate.png --svg d:\parts\plate.svg
novolis-cad describe d:\parts\plate.cadjson
novolis-cad export d:\parts\plate.cadjson --scene d:\parts\plate.nov3djson --phys d:\parts\plate.cadphys.json --stl d:\parts\plate.stl --png d:\parts\plate.png --svg d:\parts\plate.svg
```

A script is a C# file-based app that calls `CadScript.Run(args, Build)`:

```csharp
#:property TargetFramework=net11.0
#:property PublishAot=false
#:property PackAsTool=false
#:property ImplicitUsings=enable
#:property Nullable=enable
#:property ManagePackageVersionsCentrally=false
#:package Novolis.Cad.Query@2027.0.*
using Novolis.Cad.Query;

return CadScript.Run(args, Build);

static CadModel Build() =>
    CadModel.Workplane(CadPlane.Xz)
        .Box(0.080f, 0.010f, 0.060f)
        .Faces(CadFace.PlusY)
        .Workplane()
        .Hole(0.008f)
        .Model;
```

A named-face script returns a `Body`:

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

Restore `Novolis.*` from GitHub Packages (`https://nuget.pkg.github.com/Novolis-Platform/index.json`). Preview cameras default to 45° orbit and 45° elevation, aimed at the workspace origin. `CadScript.Run` accepts `--snapshot` for both builders.

## Related

| Package | Notes |
|---------|-------|
| `Novolis.Cad.Query` | Typed Workplane API |
