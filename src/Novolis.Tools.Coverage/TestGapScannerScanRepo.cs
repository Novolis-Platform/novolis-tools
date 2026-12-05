using System.Text.RegularExpressions;

namespace Novolis.Tools.Coverage;

internal static class TestGapScannerScanRepo
{
    public static TestGapRepoResult Scan(
        DirectoryInfo repo,
        bool packableOnly,
        bool includeExecutables,
        Regex projectReferenceInclude,
        Regex skipProductionPath)
    {
        var testProjects = Directory.Exists(Path.Combine(repo.FullName, "tests"))
            ? Directory.EnumerateFiles(Path.Combine(repo.FullName, "tests"), "*.csproj", SearchOption.AllDirectories)
                .Where(TestHostDiscovery.IsTestHostProject)
                .ToArray()
            : [];

        var slnxFiles = Directory.EnumerateFiles(repo.FullName, "*.slnx", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Cast<string>()
            .ToArray();
        var hasSrc = Directory.Exists(Path.Combine(repo.FullName, "src"))
            || Directory.Exists(Path.Combine(repo.FullName, "codegen"));

        var tested = TestGapScannerScanRepo.CollectTestedProjects(repo, testProjects, projectReferenceInclude);
        var production = TestGapScannerScanRepo.CollectProduction(
            repo,
            packableOnly,
            includeExecutables,
            skipProductionPath,
            tested);

        var testedCount = production.Count(p => p.Tested);
        return new TestGapRepoResult
        {
            Repo = repo.Name,
            Path = repo.FullName,
            Solutions = slnxFiles,
            TestHostCount = testProjects.Length,
            ProductionCount = production.Count,
            TestedCount = testedCount,
            UntestedCount = production.Count - testedCount,
            NoTestHosts = testProjects.Length == 0 && (hasSrc || slnxFiles.Length > 0),
            Untested = production.Where(p => !p.Tested).OrderBy(p => p.PackageId, StringComparer.OrdinalIgnoreCase).ToArray(),
            CoveragePct = production.Count > 0 ? Math.Round(100.0 * testedCount / production.Count, 1) : null,
        };
    }

    private static HashSet<string> CollectTestedProjects(
        DirectoryInfo repo,
        string[] testProjects,
        Regex projectReferenceInclude)
    {
        var tested = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var testProject in testProjects)
        {
            var dir = Path.GetDirectoryName(testProject)!;
            foreach (Match match in projectReferenceInclude.Matches(File.ReadAllText(testProject)))
            {
                var raw = match.Groups[1].Value.Replace('/', Path.DirectorySeparatorChar);
                var resolved = Path.GetFullPath(Path.Combine(dir, raw));
                if (resolved.StartsWith(repo.FullName, StringComparison.OrdinalIgnoreCase))
                    tested.Add(resolved);
            }
        }

        return tested;
    }

    private static List<TestGapAssembly> CollectProduction(
        DirectoryInfo repo,
        bool packableOnly,
        bool includeExecutables,
        Regex skipProductionPath,
        HashSet<string> tested)
    {
        var production = new List<TestGapAssembly>();
        foreach (var dirName in new[] { "src", "codegen" })
        {
            var dir = Path.Combine(repo.FullName, dirName);
            if (!Directory.Exists(dir))
                continue;
            foreach (var csproj in Directory.EnumerateFiles(dir, "*.csproj", SearchOption.AllDirectories))
            {
                if (skipProductionPath.IsMatch(csproj))
                    continue;
                if (!TestGapScannerScanRepo.TryParseProductionProject(
                        repo,
                        csproj,
                        packableOnly,
                        includeExecutables,
                        tested,
                        out var assembly))
                    continue;
                production.Add(assembly);
            }
        }

        return production;
    }

    private static bool TryParseProductionProject(
        DirectoryInfo repo,
        string csproj,
        bool packableOnly,
        bool includeExecutables,
        HashSet<string> tested,
        out TestGapAssembly assembly)
    {
        var text = File.ReadAllText(csproj);
        if (Regex.IsMatch(text, @"(?i)<IsTestProject>\s*true\s*</IsTestProject>"))
        {
            assembly = default!;
            return false;
        }

        if (Regex.IsMatch(text, @"(?i)<OutputType>\s*(WinExe|Exe)\s*</OutputType>") && !includeExecutables)
        {
            assembly = default!;
            return false;
        }

        var isPackable = !Regex.IsMatch(text, @"(?i)<IsPackable>\s*false\s*</IsPackable>");
        if (packableOnly && !isPackable)
        {
            assembly = default!;
            return false;
        }

        var packageId = Path.GetFileNameWithoutExtension(csproj);
        var idMatch = Regex.Match(text, @"(?i)<PackageId>\s*([^<]+)\s*</PackageId>");
        if (idMatch.Success)
            packageId = idMatch.Groups[1].Value.Trim();

        assembly = new TestGapAssembly
        {
            Repo = repo.Name,
            PackageId = packageId,
            RelPath = Path.GetRelativePath(repo.FullName, csproj).Replace('\\', '/'),
            Packable = isPackable,
            Tested = tested.Contains(csproj),
        };
        return true;
    }
}