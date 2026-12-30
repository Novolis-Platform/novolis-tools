using System.Diagnostics;
using Novolis.Cad.Query;

namespace Novolis.Cad.Cli;

/// <summary>Headless describe / export / script-run operations for <c>novolis-cad</c>.</summary>
public static class CadCliApp
{
    public static int Describe(string path) => Describe(path, name: null, json: false);

    public static int Describe(string path, string? name, bool json) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(path);
        CadCliHost.WriteReport(session, Path.GetFullPath(path), name, json);
        if (!json && string.IsNullOrWhiteSpace(name))
        {
            foreach (var hit in CadQuery.Find(session.Document))
                Console.WriteLine($"{hit.Kind}\t{hit.Name}\t{hit.Summary}");
        }

        return 0;
    });

    public static int Select(
        string path,
        string? spaces,
        string? layers,
        string? tags,
        string? excludeSpaces,
        string? excludeLayers,
        string? excludeTags,
        bool requireAllTags,
        bool json) =>
        Select(path, spaces, layers, tags, excludeSpaces, excludeLayers, excludeTags, requireAllTags, json,
            name: null, contains: null, kind: null, property: null, value: null, related: false);

    public static int Select(
        string path,
        string? spaces,
        string? layers,
        string? tags,
        string? excludeSpaces,
        string? excludeLayers,
        string? excludeTags,
        bool requireAllTags,
        bool json,
        string? name,
        string? contains,
        string? kind,
        string? property,
        string? value,
        bool related) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(path);
        var pick = CadCliHost.Pick(
            name, contains, kind, property, value, related,
            spaces, layers, tags, excludeSpaces, excludeLayers, excludeTags, requireAllTags);
        var namedPick = !string.IsNullOrWhiteSpace(name)
            || !string.IsNullOrWhiteSpace(contains)
            || !string.IsNullOrWhiteSpace(kind)
            || !string.IsNullOrWhiteSpace(property)
            || related;
        IReadOnlyList<Novolis.Cad.Primitives.CadEntity> hits = namedPick
            ? CadQuery.Pick(session.Document, pick)
            : CadQuery.Select(session.Document, CadCliHost.Classification(
                spaces, layers, tags, excludeSpaces, excludeLayers, excludeTags, requireAllTags));
        if (json)
        {
            Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(
                hits.Select(hit => new { id = hit.Id, kind = hit.Kind, hit.Name, tags = hit.Tags, spaceIds = hit.SpaceIds }),
                CadCliHost.Json));
        }
        else
        {
            foreach (var hit in hits)
                Console.WriteLine($"{hit.Kind}\t{hit.Name}");
        }

        return 0;
    });

    public static int Isolate(
        string path,
        string output,
        string? name,
        string? contains,
        string? kind,
        string? property,
        string? value,
        bool related,
        string? spaces,
        string? layers,
        string? tags,
        bool local,
        bool json) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(path);
        var pick = CadCliHost.Pick(
            name, contains, kind, property, value, related,
            spaces, layers, tags, excludeSpaces: null, excludeLayers: null, excludeTags: null, requireAllTags: false);
        if (pick.IsEmpty)
            throw new ArgumentException("isolate needs --name, --contains, --kind, --property, --layer, --space, or --tag.");
        var isolated = session.Isolate(pick, local);
        isolated.Save(Path.GetFullPath(output));
        if (json)
        {
            Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new
            {
                path = Path.GetFullPath(output),
                isolated.Document.Name,
                entities = isolated.Document.Entities.Count,
                roots = isolated.RootNames(),
            }, CadCliHost.Json));
        }
        else
        {
            Console.WriteLine($"isolated {isolated.Document.Entities.Count} entities -> {Path.GetFullPath(output)}");
            foreach (var root in isolated.RootNames())
                Console.WriteLine(root);
        }

        return 0;
    });

    public static int Commit(string path, string from, string? output, bool json) => CadCliHost.Guard(() =>
    {
        var parent = CadSession.Open(path);
        var isolated = CadSession.Open(from);
        parent.Commit(isolated);
        var dest = CadCliHost.OutputPath(path, output);
        parent.Save(dest);
        var roots = isolated.RootNames();
        if (json)
        {
            Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new
            {
                path = dest,
                from = Path.GetFullPath(from),
                entities = isolated.Document.Entities.Count,
                roots,
            }, CadCliHost.Json));
        }
        else
        {
            Console.WriteLine($"committed {isolated.Document.Entities.Count} entities -> {dest}");
            foreach (var root in roots)
                Console.WriteLine(root);
        }

        return 0;
    });

    public static int Find(string path, string? kind, string? name, bool json) => CadCliHost.Guard(() =>

    {
        var session = CadSession.Open(path);
        var hits = CadQuery.Find(session.Document, CadCliHost.ParseKind(kind), name);
        if (json)
            Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(hits.Select(hit => new { id = hit.Id, kind = hit.Kind?.ToString(), hit.Name, hit.Summary }), CadCliHost.Json));
        else
        {
            foreach (var hit in hits)
                Console.WriteLine($"{hit.Kind}\t{hit.Name}\t{hit.Summary}");
        }

        return 0;
    });

    public static int Measure(
        string path,
        string? name,
        string? fluid,
        bool json,
        string? spaces = null,
        string? layers = null,
        string? tags = null,
        string? excludeSpaces = null,
        string? excludeLayers = null,
        string? excludeTags = null,
        bool requireAllTags = false) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(path);
        var filter = CadCliHost.Classification(
            spaces, layers, tags, excludeSpaces, excludeLayers, excludeTags, requireAllTags);
        var classification = filter.IsEmpty ? null : filter;
        var report = session.Measure(name, classification, CadCliHost.FluidDensity(fluid));
        if (json)
        {
            Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(report, CadCliHost.Json));
        }
        else
        {
            Console.WriteLine($"name={report.Name}");
            Console.WriteLine($"material={report.Material}");
            Console.WriteLine($"densityKgPerM3={report.DensityKgPerM3:G9}");
            Console.WriteLine($"volumeM3={report.VolumeM3:G9}");
            Console.WriteLine($"areaM2={report.AreaM2:G9}");
            Console.WriteLine($"massKg={report.MassKg:G9}");
            Console.WriteLine($"weightN={report.WeightN:G9}");
            Console.WriteLine($"buoyancyN={report.BuoyancyN:G9}");
            Console.WriteLine($"netBuoyancyN={report.NetBuoyancyN:G9}");
            Console.WriteLine($"centroid={report.Centroid[0]:G9},{report.Centroid[1]:G9},{report.Centroid[2]:G9}");
            Console.WriteLine($"fluidDensityKgPerM3={report.FluidDensityKgPerM3:G9}");
        }

        return 0;
    });

    public static int Joint(string path, string a, string b, bool json) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(path);
        var joint = CadQuery.Joint(session.Document, a, b);
        if (json)
        {
            Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new
            {
                a = joint.A,
                b = joint.B,
                distanceM = joint.DistanceM,
                distanceMm = joint.DistanceMm,
                hits = joint.Hits,
                pointA = new[] { joint.PointA.X, joint.PointA.Y, joint.PointA.Z },
                pointB = new[] { joint.PointB.X, joint.PointB.Y, joint.PointB.Z },
            }, CadCliHost.Json));
        }
        else
        {
            Console.WriteLine($"{joint.A}/{joint.B} min {joint.DistanceMm:0.######} mm hits {joint.Hits}");
        }

        return 0;
    });

    public static int Validate(
        string path,
        bool json,
        string? spaces = null,
        string? layers = null,
        string? tags = null,
        string? excludeSpaces = null,
        string? excludeLayers = null,
        string? excludeTags = null,
        bool requireAllTags = false, string? positions = null, int steps = 0) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(path);
        if (steps < 0 || steps > 1000 || steps > 0 && positions == null)
            throw new ArgumentException("Use --steps 1..1000 with --position.");
        var start = Novolis.Cad.Primitives.CadAssembly.Movable(session.Document).ToDictionary(i => i.Id, i => i.Position ?? 0);
        CadCliPosition.Apply(session.Document, positions);
        var filter = CadCliHost.Classification(
            spaces, layers, tags, excludeSpaces, excludeLayers, excludeTags, requireAllTags);
        var classification = filter.IsEmpty ? null : filter;
        if (steps > 0)
        {
            var end = Novolis.Cad.Primitives.CadAssembly.Movable(session.Document).ToDictionary(i => i.Id, i => i.Position ?? 0);
            var failed = false;
            var samples = new List<object>();
            for (var index = 0; index <= steps; index++)
            {
                var frame = Novolis.Cad.Primitives.CadAssembly.Interpolate(start, end, index / (float)steps);
                Novolis.Cad.Primitives.CadAssembly.SetPositions(session.Document, frame);
                var check = session.Validate(classification);
                failed |= !check.Ok;
                if (json) samples.Add(new { index, frame, check });
                else
                {
                    Console.WriteLine($"sample={index}/{steps} colliders={check.ColliderCount} errors={check.ErrorCount} warnings={check.WarningCount}");
                    foreach (var issue in check.Issues) Console.WriteLine(issue.Message);
                }
            }
            if (json) Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(samples, CadCliHost.Json));
            return failed ? 2 : 0;
        }
        var report = session.Validate(classification);
        if (json)
        {
            Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(report, CadCliHost.Json));
        }
        else
        {
            Console.WriteLine($"ok={report.Ok} colliders={report.ColliderCount} errors={report.ErrorCount} warnings={report.WarningCount}");
            foreach (var issue in report.Issues)
                Console.WriteLine($"{issue.Severity}\t{issue.Code}\t{issue.Message}");
        }

        return report.Ok ? 0 : 2;
    });

    public static int CadSpec(string? specPath, string? model, bool json, string? emit, string? output) => CadCliHost.Guard(() =>
    {
        if (!string.IsNullOrWhiteSpace(emit))
        {
            if (string.IsNullOrWhiteSpace(output))
                throw new InvalidOperationException("cadspec --emit requires --out.");
            var spec = Novolis.Cad.Query.CadSpec.EmitFile(emit);
            Novolis.Cad.Query.CadSpec.Save(spec, output);
            if (json)
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(spec, CadCliHost.Json));
            else
                Console.WriteLine("wrote " + Path.GetFullPath(output));
            return 0;
        }

        if (string.IsNullOrWhiteSpace(specPath))
            throw new InvalidOperationException("Missing cadspec path.");
        var report = Novolis.Cad.Query.CadSpec.CheckFile(specPath, model);
        if (json)
            Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(report, CadCliHost.Json));
        else if (report.Ok)
            Console.WriteLine($"cadspec pass: {Path.GetFileName(report.Spec)} -> {Path.GetFileName(report.Document)}");
        else
        {
            Console.Error.WriteLine($"cadspec fail: {report.Findings.Count} finding(s)");
            foreach (var finding in report.Findings)
                Console.Error.WriteLine("  " + finding);
        }

        return report.Ok ? 0 : 1;
    });

    public static int Bounds(string path, string? name, bool json) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(path);
        var bounds = CadQuery.Bounds(session.Document, name);
        if (json)
        {
            Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new
            {
                name,
                min = new[] { bounds.Min.X, bounds.Min.Y, bounds.Min.Z },
                max = new[] { bounds.Max.X, bounds.Max.Y, bounds.Max.Z },
                size = new[] { bounds.Size.X, bounds.Size.Y, bounds.Size.Z },
                center = new[] { bounds.Center.X, bounds.Center.Y, bounds.Center.Z },
            }, CadCliHost.Json));
        }
        else
        {
            Console.WriteLine($"min={bounds.Min.X:0.###},{bounds.Min.Y:0.###},{bounds.Min.Z:0.###}");
            Console.WriteLine($"max={bounds.Max.X:0.###},{bounds.Max.Y:0.###},{bounds.Max.Z:0.###}");
            Console.WriteLine($"size={bounds.Size.X:0.###},{bounds.Size.Y:0.###},{bounds.Size.Z:0.###}");
        }

        return 0;
    });

    public static int Faces(string path, string name, bool json) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(path);
        CadCliHost.WriteReport(session, Path.GetFullPath(path), name, json);
        return 0;
    });

    public static int Tree(string path, bool json) => CadCliHost.Guard(() =>
    {
        var session = CadSession.Open(path);
        var tree = CadQuery.Hierarchy(session.Document);
        if (json)
        {
            Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(
                new { tree, roots = session.RootNames() },
                CadCliHost.Json));
        }
        else
        {
            PrintTree(tree, 0);
        }

        return 0;
    });

    public static int Export(string path, string? scene, string? phys, string? stl, string? png, string? svg) =>
        Export(path, scene, phys, stl, png, svg, snapshot: null, name: null, orbit: null, elevation: null, aim: null, distance: null, size: null, json: false);

    public static int Export(
        string path,
        string? scene,
        string? phys,
        string? stl,
        string? png,
        string? svg,
        string? snapshot,
        string? name,
        float? orbit,
        float? elevation,
        string? aim,
        float? distance,
        string? size,
        bool json,
        string? spaces = null,
        string? layers = null,
        string? tags = null,
        string? excludeSpaces = null,
        string? excludeLayers = null,
        string? excludeTags = null,
        bool requireAllTags = false,
        string? obj = null,
        string? step = null,
        string? dxf = null,
        string? bom = null) => CadCliHost.Guard(() =>
    {
        if (string.IsNullOrWhiteSpace(scene)
            && string.IsNullOrWhiteSpace(phys)
            && string.IsNullOrWhiteSpace(stl)
            && string.IsNullOrWhiteSpace(png)
            && string.IsNullOrWhiteSpace(svg)
            && string.IsNullOrWhiteSpace(snapshot)
            && string.IsNullOrWhiteSpace(obj)
            && string.IsNullOrWhiteSpace(step)
            && string.IsNullOrWhiteSpace(dxf)
            && string.IsNullOrWhiteSpace(bom))
        {
            Console.Error.WriteLine("export requires --scene, --phys, --stl, --obj, --step, --dxf, --bom, --png, --svg, and/or --snapshot.");
            return 2;
        }

        var session = CadSession.Open(path);
        var filter = CadCliHost.Classification(
            spaces, layers, tags, excludeSpaces, excludeLayers, excludeTags, requireAllTags);
        var classification = filter.IsEmpty ? null : filter;
        var view = CadCliHost.Camera(orbit, elevation, aim, distance, size);
        if (!string.IsNullOrWhiteSpace(scene))
            session.ExportScene(scene, classification);
        if (!string.IsNullOrWhiteSpace(phys))
            session.ExportPhys(phys);
        if (!string.IsNullOrWhiteSpace(stl))
            session.ExportStl(stl, name, classification);
        if (!string.IsNullOrWhiteSpace(obj))
            session.ExportObj(obj, name, classification);
        if (!string.IsNullOrWhiteSpace(step))
            session.ExportStep(step, name, classification);
        if (!string.IsNullOrWhiteSpace(dxf))
            Novolis.Cad.Dxf.DxfCadExporter.Write(session.Document, dxf, classification);
        if (!string.IsNullOrWhiteSpace(bom))
            session.ExportBom(bom, classification);
        if (!string.IsNullOrWhiteSpace(png))
            session.ExportPng(png, view, name, classification);
        if (!string.IsNullOrWhiteSpace(svg))
            session.ExportSvg(svg, view, name, classification);
        if (!string.IsNullOrWhiteSpace(snapshot))
            session.Snapshot(snapshot, name, classification);
        CadCliHost.WriteReport(session, Path.GetFullPath(path), name, json);
        return 0;
    });

    public static int Run(string script, string output, string? stl, string? scene, string? phys, string? png, string? svg, string? snapshot = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(script);
        ArgumentException.ThrowIfNullOrWhiteSpace(output);
        var scriptPath = Path.GetFullPath(script);
        if (!File.Exists(scriptPath))
        {
            Console.Error.WriteLine($"Script not found: {scriptPath}");
            return 2;
        }

        var args = new List<string> { "run", "--file", scriptPath, "--", "--out", Path.GetFullPath(output) };
        AddOptional(args, "--stl", stl);
        AddOptional(args, "--scene", scene);
        AddOptional(args, "--phys", phys);
        AddOptional(args, "--png", png);
        AddOptional(args, "--svg", svg);
        AddOptional(args, "--snapshot", snapshot);

        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = Path.GetDirectoryName(scriptPath) ?? Environment.CurrentDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var arg in args)
            start.ArgumentList.Add(arg);

        using var process = Process.Start(start) ?? throw new InvalidOperationException("dotnet did not start.");
        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        var stdout = stdoutTask.GetAwaiter().GetResult();
        var stderr = stderrTask.GetAwaiter().GetResult();
        if (!string.IsNullOrWhiteSpace(stdout))
            Console.Out.Write(stdout);
        if (!string.IsNullOrWhiteSpace(stderr))
            Console.Error.Write(stderr);
        return process.ExitCode;
    }

    private static void AddOptional(List<string> args, string flag, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;
        args.Add(flag);
        args.Add(Path.GetFullPath(path));
    }

    private static void PrintTree(Novolis.Cad.Primitives.CadHierarchyNode node, int depth)
    {
        Console.WriteLine($"{new string(' ', depth * 2)}{node.Name} [{node.Kind}]");
        foreach (var child in node.Children)
            PrintTree(child, depth + 1);
    }
}
