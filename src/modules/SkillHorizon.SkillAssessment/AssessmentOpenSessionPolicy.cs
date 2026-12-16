namespace SkillHorizon.SkillAssessment;

public static class AssessmentOpenSessionPolicy
{
    public static readonly TimeSpan ResumeWindow = TimeSpan.FromHours(24);

    public static bool IsWithinResumeWindow(DateTimeOffset startedAt, DateTimeOffset now) =>
        now - startedAt <= ResumeWindow;
}