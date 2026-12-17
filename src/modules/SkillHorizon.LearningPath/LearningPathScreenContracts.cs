namespace SkillHorizon.LearningPath;

public interface ILearningPathScreenView
{
    Task<LearningPathScreen> LoadAsync(string employeeId, CancellationToken cancellationToken);
}

public interface IWeeklyPlanWriter
{
    Task<WeeklyPlanSnapshot?> SaveAsync(
        string employeeId,
        Guid learningPathId,
        decimal? hoursPerWeek,
        int totalRemainingMinutes,
        CancellationToken cancellationToken);
}

public sealed record LearningPathScreen(
    string DisplayName,
    string? RoleTitle,
    int StepsToGo,
    decimal ReadingHoursLeft,
    Guid? RolePathId,
    LearningPathWeeklyPlanCard? WeeklyPlan,
    IReadOnlyList<LearningPathSkillGroup> RoleSkillGroups,
    IReadOnlyList<LearningPathSkillGroup> OtherSkillGroups,
    IReadOnlyList<LearningPathNotTestedSkill> NotTestedSkills,
    IReadOnlyList<LearningPathCompletedStep> CompletedSteps);

public sealed record LearningPathWeeklyPlanCard(
    decimal HoursPerWeek,
    DateOnly ExpectedFinishDate);

public sealed record LearningPathSkillGroup(
    string SkillCode,
    string SkillName,
    string Source,
    string TagLabel,
    int VerifiedLevel,
    int TargetLevel,
    int SuggestedOrder,
    IReadOnlyList<LearningPathStepCard> Steps);

public sealed record LearningPathStepCard(
    Guid StepId,
    int FromLevel,
    int ToLevel,
    string Status,
    int LessonPercent,
    int RemainingMinutes,
    DateTimeOffset? CooldownUntil,
    IReadOnlyList<string> FocusAreaNames);

public sealed record LearningPathNotTestedSkill(string SkillCode, string SkillName);

public sealed record LearningPathCompletedStep(
    Guid StepId,
    string SkillCode,
    string SkillName,
    int FromLevel,
    int ToLevel,
    DateOnly? PassedOn);