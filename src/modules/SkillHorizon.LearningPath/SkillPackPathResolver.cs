namespace SkillHorizon.LearningPath;

internal static class SkillPackPathResolver
{
    public static string Resolve(string configured)
    {
        if (Path.IsPathRooted(configured) && Directory.Exists(configured))
            return configured;

        foreach (var root in RepoRootCandidates())
        {
            var candidate = Path.Combine(root, configured);
            if (Directory.Exists(candidate))
                return candidate;
        }

        return Path.Combine(Directory.GetCurrentDirectory(), configured);
    }

    private static IEnumerable<string> RepoRootCandidates()
    {
        var current = AppContext.BaseDirectory;
        for (var depth = 0; depth < 10 && !string.IsNullOrEmpty(current); depth++)
        {
            yield return current;
            current = Directory.GetParent(current)?.FullName ?? "";
        }

        yield return Directory.GetCurrentDirectory();
    }
}