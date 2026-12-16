namespace SkillHorizon.SkillAssessment;

public static class AdaptiveSittingRules
{
    public const int MaxLevelTests = 3;

    public static int? NextLevelAfter(int level, bool passed) =>
        passed switch
        {
            true when level >= 5 => null,
            true => level + 1,
            false when level <= 1 => null,
            false => level - 1,
        };

    public static (bool Stop, string? Reason) ShouldStop(IReadOnlyList<LevelTestResult> levelTests)
    {
        if (levelTests.Count == 0)
            return (false, null);

        var last = levelTests[^1];
        if (last.Passed && last.Level == 5)
            return (true, "l5_passed");
        if (!last.Passed && last.Level == 1)
            return (true, "l1_failed");
        if (levelTests.Count >= MaxLevelTests)
            return (true, "max_tests");

        for (var index = 0; index < levelTests.Count - 1; index++)
        {
            var previous = levelTests[index];
            var next = levelTests[index + 1];
            if (previous.Passed && !next.Passed && next.Level == previous.Level + 1)
                return (true, "boundary");
        }

        return (false, null);
    }

    public static int PreviewVerifiedLevel(IReadOnlyList<LevelTestResult> levelTests, SessionKind kind, int previousVerifiedLevel) =>
        VerifiedLevelRules.Compute(levelTests, previousVerifiedLevel, kind);
}