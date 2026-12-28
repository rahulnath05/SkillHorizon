namespace SkillHorizon.JobRoles;

public static class RoleReadinessSoftRetake
{
    public const int ReviewDaysAfterFail = 3;

    /// <summary>
    /// Suggested day offset within the readiness window to resume after a failed attempt.
    /// Does not block retakes — employees may retake immediately.
    /// </summary>
    public static int ComputeSoftStartDay(int dayCount, int windowDays, int openSkillsRemaining)
    {
        var reviewEnd = dayCount + ReviewDaysAfterFail;
        var minDaysPerOpen = openSkillsRemaining > 0
            ? Math.Max(1, (windowDays - dayCount) / openSkillsRemaining)
            : windowDays - dayCount;
        var envelopeCap = dayCount + Math.Max(1, minDaysPerOpen - 1);
        var capped = Math.Min(reviewEnd, envelopeCap);
        return Math.Min(Math.Max(capped, dayCount), Math.Max(windowDays - 1, 0));
    }
}