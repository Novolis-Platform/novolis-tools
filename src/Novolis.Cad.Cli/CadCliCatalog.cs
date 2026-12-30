using System.Text.Json;

namespace Novolis.Cad.Cli;

internal static class CadCliCatalog
{
    public static int Commands(bool json)
    {
        if (json)
        {
            Console.WriteLine(JsonSerializer.Serialize(Entries, CadCliHost.Json));
            return 0;
        }

        foreach (var entry in Entries)
            Console.WriteLine($"{entry.Command}  {entry.Summary}");
        return 0;
    }

    public static int Formats(bool json)
    {
        var formats = new
        {
            import = new[] { ".cadjson", ".dxf", ".stl", ".obj", ".step", ".stp" },
            export = new[] { ".cadjson", ".stl", ".obj", ".step", ".dxf", ".bom.json", ".bom.csv", ".nov3djson", ".cadphys.json", ".png", ".svg", "drawing.svg", "blueprint html/svg/pdf", "cycles png", "software png" },
            convert = new[] { ".cadjson", ".dxf", ".stl", ".obj", ".step", ".stp" },
            document = ".cadjson",
            bounds = ".cadspec",
            units = "meters",
            up = "+Y",
            ground = "CadPlane.Xz",
        };
        if (json)
            Console.WriteLine(JsonSerializer.Serialize(formats, CadCliHost.Json));
        else
        {
            Console.WriteLine("import=.cadjson,.dxf,.stl,.obj,.step,.stp");
            Console.WriteLine("export=.cadjson,.stl,.obj,.step,.dxf,.bom.json,.bom.csv,.nov3djson,.cadphys.json,.png,.svg,drawing.svg,blueprint,cycles,software");
            Console.WriteLine("convert=.cadjson,.dxf,.stl,.obj,.step,.stp");
            Console.WriteLine("bounds=.cadspec");
            Console.WriteLine("units=meters up=+Y ground=Xz");
        }

        return 0;
    }

    private static readonly CadCliCommandInfo[] Entries =
    [
        new("commands", "List every command. Prefer --json."),
        new("formats", "List import and export formats."),
        new("new", "Create an empty .cadjson document."),
        new("import", "Import .cadjson, .dxf, .stl, .obj, .step, or .stp. An existing --out .cadjson receives a mesh. --merge copies a cadjson unit in raw form."),
        new("insert", "Place a relative unit .cadjson. Resolve copies that unit into the parent."),
        new("resolve", "Flatten insert placements into one self-contained .cadjson."),
        new("convert", "Convert between cadjson, DXF, STL, OBJ, and STEP."),
        new("describe", "Summarize a document, roots, bounds, and optional faces."),
        new("find", "Find entities by kind and/or name."),
        new("select", "Select entities by name, kind, property, layer, space, and tag."),
        new("isolate", "Copy a working set into a small .cadjson that keeps IDs, layers, and units."),
        new("commit", "Write an isolated working set back into the parent document by entity ID."),
        new("bounds", "Measure the document or one named solid."),
        new("measure", "Report volume, area, mass, weight, centroid, and buoyancy."),
        new("joint", "Report the closest gap between two live named solids, in millimetres."),
        new("validate", "Treat remaining solids as colliders and check mesh health and intersections."),
        new("cadspec", "Check a .cadjson against a .cadspec bounds file, or emit a measured spec."),
        new("faces", "List named faces on a solid."),
        new("tree", "List the document ownership hierarchy: assemblies and parts."),
        new("add", "Add a primitive: box, cylinder, sphere, cone, wedge, tube, pyramid."),
        new("hole", "Cut a circular hole on a named face."),
        new("mannequin", "Insert or update a 1.80 m painter mannequin reference."),
        new("position", "List or set assembly positions in percent."),
        new("pose", "Set a mannequin pose and optional joint assignments."),
        new("extrude", "Extrude or cut a sketch on a named face."),
        new("cut", "Subtract one named solid from another."),
        new("union", "Union two named solids."),
        new("intersect", "Intersect two named solids."),
        new("place", "Sit a named solid on another solid's face."),
        new("weld", "Union touching named solids."),
        new("move", "Translate a named solid."),
        new("scale-unit", "Uniformly scale a standalone mesh-and-box unit about a pivot into a separate document."),
        new("rotate", "Rotate a named solid around its bounds center."),
        new("mirror", "Mirror a named solid across yz, xz, or yx; --copy-as keeps the original."),
        new("loft", "Loft ordered existing sketch profiles into a solid."),
        new("profile", "Add a closed coplanar sketch profile from world XYZ points."),
        new("smooth", "Smooth and optionally subdivide a stored mesh; check fit and self-intersections separately."),
        new("extend-shell", "Union independent stock with a shell's source before hollowing it."),
        new("wrap", "Create a conservative axis-aligned clearance envelope shell around named solids."),
        new("rename", "Rename a root solid."),
        new("color", "Set a root solid RGB color in 0-1."),
        new("material", "Set a root solid material name used for density."),
        new("paint", "Paint a root solid or one named face. Stock stays on material."),
        new("decal", "Place a layered face decal. Default order is 0. Same-order footprints cannot overlap."),
        new("looks", "Report material, coating, and ordered face decals."),
        new("tag", "Add tags and optional space membership to a named working set."),
        new("delete", "Remove a root solid."),
        new("apply", "Run a JSON array of modeling operations."),
        new("run", "Run a C# file-based Cad.Query script."),
        new("export", "Export STL, OBJ, STEP, DXF, BOM, scene, phys, PNG, SVG, and/or a contact sheet."),
        new("draw", "Write an orthographic technical drawing SVG."),
        new("blueprint", "Export CadBlueprint JSON, HTML, SVG, and PDF sheets."),
        new("render", "Emit Raylib, Cycles, or software stills from remaining CAD roots."),
    ];
}
