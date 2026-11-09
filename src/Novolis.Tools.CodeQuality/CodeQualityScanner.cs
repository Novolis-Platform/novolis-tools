using System.Collections.Concurrent;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.MSBuild;
using Novolis.Analyzers.ReadabilityComplexity;
using Novolis.Workspaces.DotNet;
using Novolis.Workspaces.DotNet.MSBuild;
using Novolis.Workspaces.DotNet.Slnx;

namespace Novolis.Tools.CodeQuality;

/// <summary>
/// Scores executable members across every C# project listed by an SLNX solution
/// using <see cref="ReadabilityComplexityMeter"/>.
/// </summary>
public sealed class CodeQualityScanner
{
    private readonly SlnxSolutionReader _solutionReader;

    /// <summary>Creates a scanner using the platform SLNX reader.</summary>
    public CodeQualityScanner(SlnxSolutionReader? solutionReader = null)
    {
        _solutionReader = solutionReader ?? new SlnxSolutionReader();
    }

    /// <summary>Scan readability complexity for the supplied <c>.slnx</c>.</summary>
    public async ValueTask<CodeQualityReport> ScanAsync(
        string solutionPath,
        CodeQualityScanOptions? options = null,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        options ??= new CodeQualityScanOptions();
        var fullSolutionPath = Path.GetFullPath(solutionPath);
        if (!fullSolutionPath.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("The code-quality tool accepts an .slnx solution path.", nameof(solutionPath));
        if (!File.Exists(fullSolutionPath))
            throw new FileNotFoundException("Solution file does not exist.", fullSolutionPath);

        var solutionRoot = Path.GetDirectoryName(fullSolutionPath)
                           ?? throw new InvalidOperationException(fullSolutionPath);
        var fileSystem = new System.IO.Abstractions.FileSystem();
        var workspace = new SolutionWorkspace(
            fileSystem.DirectoryInfo.New(solutionRoot),
            new SolutionFilePath(fullSolutionPath));
        var topology = await _solutionReader.ReadAsync(workspace, cancellationToken).ConfigureAwait(false);

        var diagnostics = topology.Diagnostics.Select(ToDiagnostic).ToList();
        var projects = topology.Projects
            .Where(project => ShouldIncludeProject(project, options))
            .OrderBy(project => project.FullPath, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (options.MaxProjects is > 0 && projects.Count > options.MaxProjects.Value)
            projects = projects.Take(options.MaxProjects.Value).ToList();

        progress?.Report($"Scanning {projects.Count} project(s) from {fullSolutionPath}");

        MsBuildHostRegistration.EnsureRegistered();
        var results = new ConcurrentBag<CodeQualityProjectResult>();
        var scoreSamples = new ConcurrentBag<int>();
        var hotFindings = new ConcurrentBag<CodeQualityFinding>();
        var degree = Math.Max(1, options.MaxDegreeOfParallelism);
        await Parallel.ForEachAsync(
                projects,
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = degree,
                    CancellationToken = cancellationToken,
                },
                async (project, token) =>
                {
                    progress?.Report($"Analyzing {project.Name ?? Path.GetFileNameWithoutExtension(project.FullPath)}");
                    var result = await AnalyzeProjectAsync(project, options, scoreSamples, hotFindings, token)
                        .ConfigureAwait(false);
                    results.Add(result);
                })
            .ConfigureAwait(false);

        var orderedProjects = results
            .OrderByDescending(project => project.MaxScore)
            .ThenByDescending(project => project.FindingsAtOrAboveThreshold)
            .ThenBy(project => project.ProjectName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        diagnostics.AddRange(orderedProjects.SelectMany(project => project.Diagnostics));

        var top = hotFindings
            .OrderByDescending(finding => finding.Score)
            .ThenBy(finding => finding.ProjectName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(finding => finding.MemberName, StringComparer.OrdinalIgnoreCase)
            .Take(Math.Max(1, options.Top))
            .ToArray();
        var summary = BuildSummary(orderedProjects, scoreSamples, options.Threshold);

        return new CodeQualityReport(
            fullSolutionPath,
            DateTimeOffset.UtcNow,
            options.Threshold,
            summary,
            orderedProjects,
            top,
            diagnostics);
    }

    private static async ValueTask<CodeQualityProjectResult> AnalyzeProjectAsync(
        SlnxProjectEntry projectEntry,
        CodeQualityScanOptions options,
        ConcurrentBag<int> scoreSamples,
        ConcurrentBag<CodeQualityFinding> hotFindings,
        CancellationToken cancellationToken)
    {
        var projectName = projectEntry.Name
                          ?? Path.GetFileNameWithoutExtension(projectEntry.FullPath);
        var projectDiagnostics = new ConcurrentBag<CodeQualityDiagnostic>();
        if (!File.Exists(projectEntry.FullPath))
        {
            projectDiagnostics.Add(new CodeQualityDiagnostic(
                "NCQ1001",
                "Project file does not exist.",
                "error",
                projectEntry.FullPath));
            return FailedProject(projectName, projectEntry.FullPath, projectDiagnostics.ToArray());
        }

        if (!string.Equals(Path.GetExtension(projectEntry.FullPath), ".csproj", StringComparison.OrdinalIgnoreCase))
        {
            return new CodeQualityProjectResult(
                projectName,
                projectEntry.FullPath,
                0,
                0,
                0,
                0,
                [],
                projectDiagnostics.ToArray());
        }

        try
        {
            var context = new EvaluationContext(
                options.Configuration,
                options.Platform,
                options.TargetFramework,
                AllowEvaluation: true,
                AllowDesignTimeBuilds: true,
                GlobalProperties: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    // Prefer sibling ProjectReferences when scanning the platform forest.
                    ["NovolisUseProjectReferences"] = "true",
                });

            using var msbuildWorkspace = MSBuildWorkspace.Create(
                context.ToGlobalProperties()
                    .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase));
            using var _ = msbuildWorkspace.RegisterWorkspaceFailedHandler(args =>
            {
                projectDiagnostics.Add(new CodeQualityDiagnostic(
                    "NCQ1002",
                    args.Diagnostic.Message,
                    args.Diagnostic.Kind == WorkspaceDiagnosticKind.Failure ? "error" : "warning",
                    projectEntry.FullPath));
            });

            var project = await msbuildWorkspace
                .OpenProjectAsync(projectEntry.FullPath, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            var compilation = await project.GetCompilationAsync(cancellationToken).ConfigureAwait(false);
            if (compilation is null)
            {
                projectDiagnostics.Add(new CodeQualityDiagnostic(
                    "NCQ1003",
                    "Roslyn did not produce a compilation for the project.",
                    "error",
                    projectEntry.FullPath));
                return FailedProject(projectName, projectEntry.FullPath, projectDiagnostics.ToArray());
            }

            var thresholdFindings = new List<CodeQualityFinding>();
            var methodsScored = 0;
            long scoreSum = 0;
            var maxScore = 0;
            foreach (var tree in compilation.SyntaxTrees)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var filePath = tree.FilePath ?? string.Empty;
                if (!options.IncludeGenerated && IsGeneratedPath(filePath))
                    continue;

                var root = await tree.GetRootAsync(cancellationToken).ConfigureAwait(false);
                var model = compilation.GetSemanticModel(tree);
                foreach (var body in EnumerateExecutableBodies(root))
                {
                    var score = ReadabilityComplexityMeter.Score(body.Node, model, cancellationToken);
                    methodsScored++;
                    scoreSum += score.Total;
                    if (score.Total > maxScore)
                        maxScore = score.Total;
                    scoreSamples.Add(score.Total);

                    var line = body.Node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                    var finding = new CodeQualityFinding(
                        projectName,
                        projectEntry.FullPath,
                        body.DisplayName,
                        filePath,
                        line,
                        score.Total,
                        score.FormatBreakdown(),
                        score.FormatPrimaryCauses(),
                        score.Total >= options.Threshold);

                    if (finding.AtOrAboveThreshold)
                    {
                        thresholdFindings.Add(finding);
                        hotFindings.Add(finding);
                    }
                }
            }

            if (methodsScored == 0)
            {
                return new CodeQualityProjectResult(
                    projectName,
                    projectEntry.FullPath,
                    0,
                    0,
                    0,
                    0,
                    [],
                    projectDiagnostics.ToArray());
            }

            return new CodeQualityProjectResult(
                projectName,
                projectEntry.FullPath,
                methodsScored,
                thresholdFindings.Count,
                scoreSum / (double)methodsScored,
                maxScore,
                thresholdFindings
                    .OrderByDescending(finding => finding.Score)
                    .ToArray(),
                projectDiagnostics.ToArray());
        }
        catch (Exception exception) when (exception is IOException
                                          or UnauthorizedAccessException
                                          or InvalidOperationException
                                          or ArgumentException
                                          or NotSupportedException)
        {
            projectDiagnostics.Add(new CodeQualityDiagnostic(
                "NCQ1004",
                exception.Message,
                "error",
                projectEntry.FullPath));
            return FailedProject(projectName, projectEntry.FullPath, projectDiagnostics.ToArray());
        }
    }

    private static IEnumerable<(string DisplayName, SyntaxNode Node)> EnumerateExecutableBodies(SyntaxNode root)
    {
        foreach (var node in root.DescendantNodes())
        {
            switch (node)
            {
                case MethodDeclarationSyntax method when GetBody(method.Body, method.ExpressionBody) is { } body:
                    yield return (method.Identifier.ValueText, body);
                    break;
                case ConstructorDeclarationSyntax ctor when GetBody(ctor.Body, ctor.ExpressionBody) is { } body:
                    yield return (ctor.Identifier.ValueText, body);
                    break;
                case DestructorDeclarationSyntax dtor when GetBody(dtor.Body, dtor.ExpressionBody) is { } body:
                    yield return (dtor.Identifier.ValueText, body);
                    break;
                case OperatorDeclarationSyntax op when GetBody(op.Body, op.ExpressionBody) is { } body:
                    yield return ("operator " + op.OperatorToken.ValueText, body);
                    break;
                case ConversionOperatorDeclarationSyntax conversion when GetBody(conversion.Body, conversion.ExpressionBody) is { } body:
                    yield return ("conversion", body);
                    break;
                case LocalFunctionStatementSyntax local when GetBody(local.Body, local.ExpressionBody) is { } body:
                    yield return (local.Identifier.ValueText, body);
                    break;
                case AccessorDeclarationSyntax accessor when GetBody(accessor.Body, accessor.ExpressionBody) is { } body:
                {
                    var owner = accessor.Parent?.Parent switch
                    {
                        PropertyDeclarationSyntax property => property.Identifier.ValueText + "." + accessor.Keyword.ValueText,
                        IndexerDeclarationSyntax => "this." + accessor.Keyword.ValueText,
                        EventDeclarationSyntax evt => evt.Identifier.ValueText + "." + accessor.Keyword.ValueText,
                        _ => accessor.Keyword.ValueText,
                    };
                    yield return (owner, body);
                    break;
                }
                case ParenthesizedLambdaExpressionSyntax { Block: { } block } lambda:
                    yield return ("lambda", block);
                    break;
                case SimpleLambdaExpressionSyntax { Block: { } block }:
                    yield return ("lambda", block);
                    break;
                case AnonymousMethodExpressionSyntax { Block: { } block }:
                    yield return ("anonymous method", block);
                    break;
            }
        }
    }

    private static SyntaxNode? GetBody(BlockSyntax? block, ArrowExpressionClauseSyntax? expressionBody) =>
        block ?? (SyntaxNode?)expressionBody?.Expression;

    private static bool ShouldIncludeProject(SlnxProjectEntry project, CodeQualityScanOptions options)
    {
        var name = project.Name ?? Path.GetFileNameWithoutExtension(project.FullPath);
        if (!options.IncludeTests
            && (name.EndsWith(".Tests", StringComparison.OrdinalIgnoreCase)
                || name.EndsWith(".Unit", StringComparison.OrdinalIgnoreCase)
                || name.Contains(".Tests.", StringComparison.OrdinalIgnoreCase)
                || name.Contains(".Unit.", StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(options.ProjectFilter)
            && name.IndexOf(options.ProjectFilter, StringComparison.OrdinalIgnoreCase) < 0
            && project.FullPath.IndexOf(options.ProjectFilter, StringComparison.OrdinalIgnoreCase) < 0)
        {
            return false;
        }

        return true;
    }

    private static bool IsGeneratedPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        var normalized = path.Replace('\\', '/');
        var fileName = Path.GetFileName(path);
        return normalized.Contains("/obj/", StringComparison.OrdinalIgnoreCase)
               || normalized.Contains("/bin/", StringComparison.OrdinalIgnoreCase)
               || normalized.Contains("/Generated/", StringComparison.OrdinalIgnoreCase)
               || fileName.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)
               || fileName.EndsWith(".g.i.cs", StringComparison.OrdinalIgnoreCase)
               || fileName.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase)
               || fileName.EndsWith(".generated.cs", StringComparison.OrdinalIgnoreCase);
    }

    private static CodeQualityProjectResult FailedProject(
        string name,
        string path,
        IReadOnlyList<CodeQualityDiagnostic> diagnostics) =>
        new(name, path, 0, 0, 0, 0, [], diagnostics);

    private static CodeQualitySummary BuildSummary(
        IReadOnlyList<CodeQualityProjectResult> projects,
        ConcurrentBag<int> scoreSamples,
        int threshold)
    {
        var failed = projects.Count(project =>
            project.Diagnostics.Any(diagnostic =>
                string.Equals(diagnostic.Severity, "error", StringComparison.OrdinalIgnoreCase)));
        var buckets = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["0"] = 0,
            ["1-5"] = 0,
            ["6-10"] = 0,
            ["11-19"] = 0,
            ["20-39"] = 0,
            ["40+"] = 0,
        };

        var scored = 0;
        var above = 0;
        long sum = 0;
        var max = 0;
        foreach (var score in scoreSamples)
        {
            scored++;
            sum += score;
            if (score > max)
                max = score;
            if (score >= threshold)
                above++;

            var key = score switch
            {
                0 => "0",
                <= 5 => "1-5",
                <= 10 => "6-10",
                <= 19 => "11-19",
                <= 39 => "20-39",
                _ => "40+",
            };
            buckets[key]++;
        }

        return new CodeQualitySummary(
            projects.Count,
            failed,
            scored,
            above,
            scored == 0 ? 0 : sum / (double)scored,
            max,
            buckets);
    }

    private static CodeQualityDiagnostic ToDiagnostic(Novolis.Workspaces.DotNet.WorkspaceDiagnostic diagnostic) =>
        new(
            diagnostic.Code,
            diagnostic.Message,
            diagnostic.Severity.ToString().ToLowerInvariant(),
            diagnostic.Path);
}
