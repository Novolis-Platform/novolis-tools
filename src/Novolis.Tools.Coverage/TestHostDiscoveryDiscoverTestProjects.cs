namespace Novolis.Tools.Coverage;

internal static class TestHostDiscoveryDiscoverTestProjects
{
    public static IReadOnlyList<string> List(string repoPath)
    {
        var list = new List<string>();
        var testsRoot = Path.Combine(repoPath, "tests");
        if (!Directory.Exists(testsRoot))
            return list;

        foreach (var proj in Directory.EnumerateFiles(testsRoot, "*.csproj", SearchOption.AllDirectories))
        {
            if (TestHostDiscovery.IsTestHostProject(proj))
                list.Add(proj);
        }

        return list;
    }
}