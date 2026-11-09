using System.CommandLine;
using Novolis.Analyzers.ReadabilityComplexity;
using Novolis.Tools.CodeQuality;

var root = new RootCommand("""
    novolis-code-quality — readability-complexity report for an SLNX solution.

    Uses the same Phase 1 heuristic as Novolis.Analyzers.ReadabilityComplexity (NOV2301).
    """);

var report = new Command("report", "Score executable members and write a Markdown or JSON report.");
var solutionArgument = new Argument<string>("solution")
{
    Description = "Path to the .slnx solution to scan (for example Novolis.Platform.slnx).",
};
var jsonOption = new Option<bool>("--json")
{
    Description = "Write JSON instead of Markdown.",
    DefaultValueFactory = _ => false,
};
var outOption = new Option<string?>("--out")
{
    Description = "Optional output file path. When omitted, the full report is written to stdout.",
};
var thresholdOption = new Option<int>("--threshold")
{
    Description = "Soft threshold used to classify findings.",
    DefaultValueFactory = _ => ReadabilityComplexityMeter.DefaultThreshold,
};
var topOption = new Option<int>("--top")
{
    Description = "Number of hottest members to include in the top findings list.",
    DefaultValueFactory = _ => 50,
};
var degreeOption = new Option<int>("--degree")
{
    Description = "Maximum parallel project analyses.",
    DefaultValueFactory = _ => 4,
};
var includeTestsOption = new Option<bool>("--include-tests")
{
    Description = "Include *.Tests / *.Unit projects.",
    DefaultValueFactory = _ => false,
};
var includeGeneratedOption = new Option<bool>("--include-generated")
{
    Description = "Include generated sources.",
    DefaultValueFactory = _ => false,
};
var filterOption = new Option<string?>("--filter")
{
    Description = "Only scan projects whose name or path contains this substring.",
};
var maxProjectsOption = new Option<int?>("--max-projects")
{
    Description = "Optional cap on the number of projects scanned.",
};
var configurationOption = new Option<string>("--configuration")
{
    Description = "MSBuild configuration.",
    DefaultValueFactory = _ => "Debug",
};
var platformOption = new Option<string>("--platform")
{
    Description = "MSBuild platform.",
    DefaultValueFactory = _ => "AnyCPU",
};
var frameworkOption = new Option<string?>("--framework")
{
    Description = "Optional target framework for evaluation.",
};

report.Arguments.Add(solutionArgument);
report.Options.Add(jsonOption);
report.Options.Add(outOption);
report.Options.Add(thresholdOption);
report.Options.Add(topOption);
report.Options.Add(degreeOption);
report.Options.Add(includeTestsOption);
report.Options.Add(includeGeneratedOption);
report.Options.Add(filterOption);
report.Options.Add(maxProjectsOption);
report.Options.Add(configurationOption);
report.Options.Add(platformOption);
report.Options.Add(frameworkOption);

report.SetAction(async (parseResult, cancellationToken) =>
{
    try
    {
        var solution = parseResult.GetValue(solutionArgument)
                       ?? throw new InvalidOperationException("A solution path is required.");
        var options = new CodeQualityScanOptions(
            parseResult.GetValue(configurationOption) ?? "Debug",
            parseResult.GetValue(platformOption) ?? "AnyCPU",
            parseResult.GetValue(frameworkOption),
            parseResult.GetValue(thresholdOption),
            parseResult.GetValue(topOption),
            parseResult.GetValue(degreeOption),
            parseResult.GetValue(includeTestsOption),
            parseResult.GetValue(includeGeneratedOption),
            parseResult.GetValue(filterOption),
            parseResult.GetValue(maxProjectsOption));

        var progress = new Progress<string>(message => Console.Error.WriteLine(message));
        var reportResult = await new CodeQualityScanner()
            .ScanAsync(solution, options, progress, cancellationToken)
            .ConfigureAwait(false);

        var asJson = parseResult.GetValue(jsonOption);
        var payload = asJson
            ? CodeQualityReportWriter.ToJson(reportResult)
            : CodeQualityReportWriter.ToMarkdown(reportResult);

        var outPath = parseResult.GetValue(outOption);
        if (!string.IsNullOrWhiteSpace(outPath))
        {
            var fullOut = Path.GetFullPath(outPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullOut)!);
            await File.WriteAllTextAsync(fullOut, payload, cancellationToken).ConfigureAwait(false);
            Console.WriteLine($"Wrote {fullOut}");
            WriteSummary(reportResult);
        }
        else
        {
            Console.WriteLine(payload);
        }

        return reportResult.Summary.ProjectsFailed > 0 ? 1 : 0;
    }
    catch (OperationCanceledException)
    {
        Console.Error.WriteLine("Operation cancelled.");
        return 130;
    }
    catch (Exception exception)
    {
        Console.Error.WriteLine(exception.Message);
        return 1;
    }
});

root.Subcommands.Add(report);

if (args.Length > 0
    && !args[0].Equals("report", StringComparison.OrdinalIgnoreCase)
    && !args[0].Equals("help", StringComparison.OrdinalIgnoreCase)
    && !args[0].Equals("--help", StringComparison.OrdinalIgnoreCase)
    && !args[0].Equals("-h", StringComparison.OrdinalIgnoreCase))
{
    args = new[] { "report" }.Concat(args).ToArray();
}

return await root.Parse(args).InvokeAsync().ConfigureAwait(false);

static void WriteSummary(CodeQualityReport report)
{
    Console.WriteLine(
        $"projects={report.Summary.ProjectsScanned} failed={report.Summary.ProjectsFailed} " +
        $"members={report.Summary.MethodsScored} findings>={report.Threshold}:{report.Summary.FindingsAtOrAboveThreshold} " +
        $"avg={report.Summary.AverageScore.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} max={report.Summary.MaxScore}");
}
