using System.CommandLine;
using Novolis.Cad.Cli;

var root = new RootCommand("novolis-cad — run fluent CAD scripts and describe/export .cadjson documents.");

var run = new Command("run", "Run a C# file-based CAD script whose Build path writes --out.");
var scriptArg = new Argument<string>("script") { Description = "Path to a .cs file-based app." };
var runOut = new Option<string>("--out") { Description = "Output .cadjson path.", Required = true };
var runStl = new Option<string?>("--stl") { Description = "Optional STL path." };
var runScene = new Option<string?>("--scene") { Description = "Optional .nov3djson path." };
var runPhys = new Option<string?>("--phys") { Description = "Optional .cadphys.json path." };
run.Arguments.Add(scriptArg);
run.Options.Add(runOut);
run.Options.Add(runStl);
run.Options.Add(runScene);
run.Options.Add(runPhys);
run.SetAction(parse => CadCliApp.Run(
    parse.GetValue(scriptArg)!,
    parse.GetValue(runOut)!,
    parse.GetValue(runStl),
    parse.GetValue(runScene),
    parse.GetValue(runPhys)));

var describe = new Command("describe", "Print a compact summary of a .cadjson document.");
var describePath = new Argument<string>("path") { Description = "Path to a .cadjson file." };
describe.Arguments.Add(describePath);
describe.SetAction(parse => CadCliApp.Describe(parse.GetValue(describePath)!));

var export = new Command("export", "Export scene, phys, and/or STL from a .cadjson document.");
var exportPath = new Argument<string>("path") { Description = "Path to a .cadjson file." };
var exportScene = new Option<string?>("--scene") { Description = "Output .nov3djson path." };
var exportPhys = new Option<string?>("--phys") { Description = "Output .cadphys.json path." };
var exportStl = new Option<string?>("--stl") { Description = "Output STL path." };
export.Arguments.Add(exportPath);
export.Options.Add(exportScene);
export.Options.Add(exportPhys);
export.Options.Add(exportStl);
export.SetAction(parse => CadCliApp.Export(
    parse.GetValue(exportPath)!,
    parse.GetValue(exportScene),
    parse.GetValue(exportPhys),
    parse.GetValue(exportStl)));

root.Subcommands.Add(run);
root.Subcommands.Add(describe);
root.Subcommands.Add(export);
return await root.Parse(args).InvokeAsync().ConfigureAwait(false);
