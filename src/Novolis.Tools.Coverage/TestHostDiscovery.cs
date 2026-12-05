using System.Text.RegularExpressions;

namespace Novolis.Tools.Coverage;

/// <summary>Discover MTP test hosts.</summary>
public static class TestHostDiscovery
{
    private static readonly Regex IsTestProjectFalse = new(
        @"<IsTestProject>\s*false\s*</IsTestProject>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex IsTestingPlatformAppFalse = new(
        @"<IsTestingPlatformApplication>\s*false\s*</IsTestingPlatformApplication>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex TestFrameworkRef = new(
        @"TUnit|Microsoft\.NET\.Test\.Sdk|xunit|NUnit",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex ProjectPathAttr = new(
        @"Project\s+Path=""([^""]+\.csproj)""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>True when the csproj is an MTP / TUnit host under tests/.</summary>
    public static bool IsTestHostProject(string projectPath)
    {
        if (!projectPath.Contains($"{Path.DirectorySeparatorChar}tests{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
            && !projectPath.Contains("/tests/", StringComparison.OrdinalIgnoreCase)
            && !projectPath.Contains("\\tests\\", StringComparison.OrdinalIgnoreCase))
            return false;

        var text = File.ReadAllText(projectPath);
        if (IsTestProjectFalse.IsMatch(text))
            return false;
        if (IsTestingPlatformAppFalse.IsMatch(text))
            return false;
        return TestFrameworkRef.IsMatch(text);
    }

    /// <summary>Per-repo discovery under <c>novolis-*</c>.</summary>
    public static IReadOnlyList<CoverageRepo> DiscoverRepos(
        string root,
        IReadOnlySet<string> exclude,
        IReadOnlySet<string>? include)
    {
        var repos = new List<CoverageRepo>();
        foreach (var dir in Directory.EnumerateDirectories(root, "novolis-*").OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
        {
            var name = Path.GetFileName(dir);
            if (exclude.Contains(name))
                continue;
            if (include is { Count: > 0 } && !include.Contains(name))
                continue;

            var tests = TestHostDiscoveryDiscoverTestProjects.List(dir);
            if (tests.Count == 0)
                continue;

            var slnx = Directory.EnumerateFiles(dir, "*.slnx", SearchOption.TopDirectoryOnly).FirstOrDefault();
            repos.Add(new CoverageRepo
            {
                Name = name,
                Path = dir,
                Solution = slnx,
                TestProjects = tests,
            });
        }

        return repos;
    }

    /// <summary>Hosts listed in Platform.slnx (tests/ only), plus on-disk tests for slnx repos whose tests were omitted from the meta solution.</summary>
    public static IReadOnlyList<CoverageRepo> DiscoverFromPlatformSlnx(
        string root,
        string slnxPath,
        IReadOnlySet<string> exclude,
        IReadOnlySet<string>? include) =>
        TestHostDiscoveryPlatformSlnx.Discover(root, slnxPath, exclude, include, ProjectPathAttr);
}
