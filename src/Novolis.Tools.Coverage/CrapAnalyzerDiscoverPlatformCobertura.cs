namespace Novolis.Tools.Coverage;

internal static class CrapAnalyzerDiscoverPlatformCobertura
{
    public static IReadOnlyList<string> List(
        string root,
        string platformSlnxPath,
        CrapAnalyzeOptions? options)
    {
        var coverageDir = Path.GetFullPath(
            options?.CoverageDir
            ?? Path.Combine(root, "coverage"));

        var excludeFile = options?.ExcludeFile ?? CoverageWorkspace.DefaultExcludeFile(root);
        var excludes = CoverageWorkspace.ReadExcludes(excludeFile, options?.Exclude);
        var include = CoverageWorkspace.ExpandNames(options?.Include);
        var includeSet = include.Count > 0
            ? new HashSet<string>(include, StringComparer.OrdinalIgnoreCase)
            : null;

        var platformRepos = TestHostDiscovery.DiscoverFromPlatformSlnx(
                root, platformSlnxPath, excludes, includeSet)
            .Select(r => r.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var perRepo = CrapAnalyzerDiscoverPlatformCobertura.CollectPerRepo(coverageDir, root, platformRepos);
        if (perRepo.Count > 0)
            return perRepo;

        return CrapAnalyzerDiscoverPlatformCobertura.CollectMerged(coverageDir, root);
    }

    private static List<string> CollectPerRepo(string coverageDir, string root, HashSet<string> platformRepos)
    {
        var reportDirs = new[]
        {
            Path.Combine(coverageDir, "report"),
            Path.Combine(root, "artifacts", "coverage", "report"),
        };

        foreach (var reportDir in reportDirs)
        {
            if (!Directory.Exists(reportDir))
                continue;

            var perRepo = new List<string>();
            foreach (var dir in Directory.EnumerateDirectories(reportDir))
            {
                var repoName = Path.GetFileName(dir);
                if (platformRepos.Count > 0 && !platformRepos.Contains(repoName))
                    continue;

                var cob = Path.Combine(dir, "Cobertura.xml");
                if (File.Exists(cob))
                    perRepo.Add(Path.GetFullPath(cob));
            }

            if (perRepo.Count > 0)
                return perRepo.OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();
        }

        return [];
    }

    private static IReadOnlyList<string> CollectMerged(string coverageDir, string root)
    {
        var merged = new[]
        {
            Path.Combine(coverageDir, "Cobertura.xml"),
            Path.Combine(coverageDir, "report", "Cobertura.xml"),
            Path.Combine(root, "artifacts", "coverage", "Cobertura.xml"),
            Path.Combine(root, "artifacts", "coverage", "report", "Cobertura.xml"),
        };

        var hit = merged.FirstOrDefault(File.Exists);
        return hit is null ? [] : [Path.GetFullPath(hit)];
    }
}