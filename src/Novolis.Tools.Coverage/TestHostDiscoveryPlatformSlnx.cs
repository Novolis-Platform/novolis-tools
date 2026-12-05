using System.Text.RegularExpressions;

namespace Novolis.Tools.Coverage;

internal static class TestHostDiscoveryPlatformSlnx
{
    public static IReadOnlyList<CoverageRepo> Discover(
        string root,
        string slnxPath,
        IReadOnlySet<string> exclude,
        IReadOnlySet<string>? include,
        Regex projectPathAttr)
    {
        var slnxDir = Path.GetDirectoryName(Path.GetFullPath(slnxPath))
                      ?? throw new InvalidOperationException(slnxPath);
        var rootFull = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var byRepo = new Dictionary<string, (string Path, List<string> Projects)>(StringComparer.OrdinalIgnoreCase);
        var reposInSlnx = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var text = File.ReadAllText(slnxPath);

        TestHostDiscoveryPlatformSlnx.ParseSlnxProjects(
            text,
            slnxDir,
            rootFull,
            root,
            exclude,
            include,
            projectPathAttr,
            byRepo,
            reposInSlnx);
        TestHostDiscoveryPlatformSlnx.AddDiskTestHosts(root, reposInSlnx, byRepo);

        return byRepo.Keys
            .OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
            .Select(k =>
            {
                var e = byRepo[k];
                return new CoverageRepo
                {
                    Name = k,
                    Path = e.Path,
                    Solution = slnxPath,
                    TestProjects = e.Projects,
                };
            })
            .ToList();
    }

    private static void ParseSlnxProjects(
        string text,
        string slnxDir,
        string rootFull,
        string root,
        IReadOnlySet<string> exclude,
        IReadOnlySet<string>? include,
        Regex projectPathAttr,
        Dictionary<string, (string Path, List<string> Projects)> byRepo,
        HashSet<string> reposInSlnx)
    {
        foreach (Match m in projectPathAttr.Matches(text))
        {
            TestHostDiscoveryPlatformSlnxRegister.TryRegister(
                m,
                slnxDir,
                rootFull,
                root,
                exclude,
                include,
                byRepo,
                reposInSlnx,
                out _);
        }
    }

    private static void AddDiskTestHosts(
        string root,
        HashSet<string> reposInSlnx,
        Dictionary<string, (string Path, List<string> Projects)> byRepo)
    {
        foreach (var repoName in reposInSlnx)
            TestHostDiscoveryPlatformSlnxDisk.TryAddMissing(root, repoName, byRepo);
    }
}