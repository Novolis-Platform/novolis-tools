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

    public static int Export(string path, string? scene, string? phys, string? stl)
    {
        if (string.IsNullOrWhiteSpace(scene) && string.IsNullOrWhiteSpace(phys) && string.IsNullOrWhiteSpace(stl))
        {
            Console.Error.WriteLine("export requires --scene, --phys, and/or --stl.");
            return 2;
        }

        var model = CadModel.Load(path);
        if (!string.IsNullOrWhiteSpace(scene))
            model.ExportScene(scene);
        if (!string.IsNullOrWhiteSpace(phys))
            model.ExportPhys(phys);
        if (!string.IsNullOrWhiteSpace(stl))
            model.ExportStl(stl);
        Console.WriteLine(CadQuery.Describe(model.Document));
        return 0;
    }

    public static int Run(string script, string output, string? stl, string? scene, string? phys)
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
        if (!string.IsNullOrWhiteSpace(stl))
        {
            args.Add("--stl");
            args.Add(Path.GetFullPath(stl));
        }

        if (!string.IsNullOrWhiteSpace(scene))
        {
            args.Add("--scene");
            args.Add(Path.GetFullPath(scene));
        }

        if (!string.IsNullOrWhiteSpace(phys))
        {
            args.Add("--phys");
            args.Add(Path.GetFullPath(phys));
        }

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
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (!string.IsNullOrWhiteSpace(stdout))
            Console.Out.Write(stdout);
        if (!string.IsNullOrWhiteSpace(stderr))
            Console.Error.Write(stderr);
        return process.ExitCode;
    }
}
