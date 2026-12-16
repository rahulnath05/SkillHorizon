namespace SkillHorizon.SkillAssessment;

/// <summary>
/// Part 1 verified level: highest level passed in the sitting (0 if none).
/// Single-level retake failure keeps the previous verified level.
/// </summary>
public static class VerifiedLevelRules
{
    public static int Compute(
        IReadOnlyList<LevelTestResult> levelTests,
        int previousVerifiedLevel,
        SessionKind kind)
    {
        if (levelTests.Count == 0)
            return 0;

        var highestPassed = levelTests.Where(test => test.Passed).Select(test => test.Level).DefaultIfEmpty(0).Max();
        if (kind == SessionKind.Retake
            && levelTests.Count == 1
            && !levelTests[0].Passed
            && previousVerifiedLevel > 0)
            return previousVerifiedLevel;

        return highestPassed;
    }
}

public enum SessionKind
{
    Initial,
    Retake
}

public sealed record LevelTestResult(int Level, bool Passed);