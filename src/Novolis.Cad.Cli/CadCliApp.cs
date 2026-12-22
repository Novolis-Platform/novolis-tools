using System.Diagnostics;
using Novolis.Cad.Query;

namespace Novolis.Cad.Cli;

/// <summary>Headless describe / export / script-run operations for <c>novolis-cad</c>.</summary>
public static class CadCliApp
{
    public static int Describe(string path)
    {
        var doc = CadQuery.Load(path);
        Console.WriteLine(CadQuery.Describe(doc));
        foreach (var hit in CadQuery.Find(doc))
            Console.WriteLine($"{hit.Kind}\t{hit.Name}\t{hit.Summary}");
        return 0;
    }

    public static int Export(string path, string? scene, string? phys, string? stl, string? png, string? svg)
    {
        if (string.IsNullOrWhiteSpace(scene)
            && string.IsNullOrWhiteSpace(phys)
            && string.IsNullOrWhiteSpace(stl)
            && string.IsNullOrWhiteSpace(png)
            && string.IsNullOrWhiteSpace(svg))
        {
            Console.Error.WriteLine("export requires --scene, --phys, --stl, --png, and/or --svg.");
            return 2;
        }

        var model = CadModel.Load(path);
        if (!string.IsNullOrWhiteSpace(scene))
            model.ExportScene(scene);
        if (!string.IsNullOrWhiteSpace(phys))
            model.ExportPhys(phys);
        if (!string.IsNullOrWhiteSpace(stl))
            model.ExportStl(stl);
        if (!string.IsNullOrWhiteSpace(png))
            model.ExportPng(png);
        if (!string.IsNullOrWhiteSpace(svg))
            model.ExportSvg(svg);
        Console.WriteLine(CadQuery.Describe(model.Document));
        return 0;
    }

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
}
