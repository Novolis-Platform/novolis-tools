using System.Text.RegularExpressions;

namespace Novolis.Tools.Coverage;

internal static class TestHostDiscoveryPlatformSlnxRegister
{
    public static bool TryRegister(
        Match match,
        string slnxDir,
        string rootFull,
        string root,
        IReadOnlySet<string> exclude,
        IReadOnlySet<string>? include,
        Dictionary<string, (string Path, List<string> Projects)> byRepo,
        HashSet<string> reposInSlnx,
        out string rel)
    {
        rel = match.Groups[1].Value
            .Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar);

        var full = Path.GetFullPath(Path.Combine(slnxDir, rel));
        if (!full.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase))
            return false;

        var relFromRoot = full[rootFull.Length..].TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var segments = relFromRoot.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (segments.Length == 0)
            return false;

        var repoName = segments[0];
        if (!repoName.StartsWith("novolis-", StringComparison.OrdinalIgnoreCase))
            return false;
        if (exclude.Contains(repoName))
            return false;
        if (include is { Count: > 0 } && !include.Contains(repoName))
            return false;

        reposInSlnx.Add(repoName);

        var isTestsPath = rel.Contains($"{Path.DirectorySeparatorChar}tests{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                          || rel.Contains("/tests/", StringComparison.OrdinalIgnoreCase)
                          || rel.Contains("\\tests\\", StringComparison.OrdinalIgnoreCase);
        if (!isTestsPath || !File.Exists(full) || !TestHostDiscovery.IsTestHostProject(full))
            return false;

        TestHostDiscoveryPlatformSlnxRegister.AppendProject(byRepo, root, repoName, full);
        return true;
    }

    private static void AppendProject(
        Dictionary<string, (string Path, List<string> Projects)> byRepo,
        string root,
        string repoName,
        string full)
    {
        if (!byRepo.TryGetValue(repoName, out var entry))
        {
            entry = (Path.Combine(root, repoName), []);
            byRepo[repoName] = entry;
        }

        if (!entry.Projects.Contains(full, StringComparer.OrdinalIgnoreCase))
            entry.Projects.Add(full);
    }
}