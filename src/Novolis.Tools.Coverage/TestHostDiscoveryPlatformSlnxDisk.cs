namespace Novolis.Tools.Coverage;

internal static class TestHostDiscoveryPlatformSlnxDisk
{
    public static void TryAddMissing(
        string root,
        string repoName,
        Dictionary<string, (string Path, List<string> Projects)> byRepo)
    {
        if (byRepo.ContainsKey(repoName))
            return;

        var repoPath = Path.Combine(root, repoName);
        var diskTests = TestHostDiscoveryDiscoverTestProjects.List(repoPath);
        if (diskTests.Count == 0)
            return;

        byRepo[repoName] = (repoPath, diskTests.ToList());
    }
}