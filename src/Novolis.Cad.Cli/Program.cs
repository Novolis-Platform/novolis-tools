using System.CommandLine;
using Novolis.Cad.Cli;

var root = new RootCommand("novolis-cad — run fluent CAD scripts and describe/export .cadjson documents.");

var run = new Command("run", "Run a C# file-based CAD script whose Build path writes --out.");
var scriptArg = new Argument<string>("script") { Description = "Path to a .cs file-based app." };
var runOut = new Option<string>("--out") { Description = "Output .cadjson path.", Required = true };
var runStl = new Option<string?>("--stl") { Description = "Optional STL path." };
var runScene = new Option<string?>("--scene") { Description = "Optional .nov3djson path." };
var runPhys = new Option<string?>("--phys") { Description = "Optional .cadphys.json path." };
var runPng = new Option<string?>("--png") { Description = "Optional PNG preview path." };
var runSvg = new Option<string?>("--svg") { Description = "Optional SVG preview path." };
var runSnapshot = new Option<string?>("--snapshot") { Description = "Optional four-view PNG contact sheet." };
run.Arguments.Add(scriptArg);
run.Options.Add(runOut);
run.Options.Add(runStl);
run.Options.Add(runScene);
run.Options.Add(runPhys);
run.Options.Add(runPng);
run.Options.Add(runSvg);
run.Options.Add(runSnapshot);
run.SetAction(parse => CadCliApp.Run(
    parse.GetValue(scriptArg)!,
    parse.GetValue(runOut)!,
    parse.GetValue(runStl),
    parse.GetValue(runScene),
    parse.GetValue(runPhys),
    parse.GetValue(runPng),
    parse.GetValue(runSvg),
    parse.GetValue(runSnapshot)));

var describe = new Command("describe", "Print a compact summary of a .cadjson document.");
var describePath = new Argument<string>("path") { Description = "Path to a .cadjson file." };
describe.Arguments.Add(describePath);
describe.SetAction(parse => CadCliApp.Describe(parse.GetValue(describePath)!));

var export = new Command("export", "Export scene, phys, STL, PNG, and/or SVG from a .cadjson document.");
var exportPath = new Argument<string>("path") { Description = "Path to a .cadjson file." };
var exportScene = new Option<string?>("--scene") { Description = "Output .nov3djson path." };
var exportPhys = new Option<string?>("--phys") { Description = "Output .cadphys.json path." };
var exportStl = new Option<string?>("--stl") { Description = "Output STL path." };
var exportPng = new Option<string?>("--png") { Description = "Output PNG preview path." };
var exportSvg = new Option<string?>("--svg") { Description = "Output SVG preview path." };
export.Arguments.Add(exportPath);
export.Options.Add(exportScene);
export.Options.Add(exportPhys);
export.Options.Add(exportStl);
export.Options.Add(exportPng);
export.Options.Add(exportSvg);
export.SetAction(parse => CadCliApp.Export(
    parse.GetValue(exportPath)!,
    parse.GetValue(exportScene),
    parse.GetValue(exportPhys),
    parse.GetValue(exportStl),
    parse.GetValue(exportPng),
    parse.GetValue(exportSvg)));

root.Subcommands.Add(run);
root.Subcommands.Add(describe);
root.Subcommands.Add(export);
return await root.Parse(args).InvokeAsync().ConfigureAwait(false);
