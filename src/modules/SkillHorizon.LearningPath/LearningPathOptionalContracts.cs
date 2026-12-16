namespace SkillHorizon.LearningPath;

public interface ILearningPathPracticeReader
{
    Task<IReadOnlyList<PracticeItemSnapshot>> ListForLessonAsync(Guid lessonId, CancellationToken cancellationToken);
}

public sealed record PracticeItemSnapshot(
    Guid Id,
    short SortOrder,
    string Prompt,
    IReadOnlyList<PracticeItemOptionSnapshot> Options);

public sealed record PracticeItemOptionSnapshot(
    Guid Id,
    string Label,
    string OptionText,
    bool IsCorrect);

public interface IWeeklyPlanReader
{
    Task<WeeklyPlanSnapshot?> GetForWeekAsync(
        string employeeId,
        Guid learningPathId,
        DateOnly weekStart,
        CancellationToken cancellationToken);
}

public sealed record WeeklyPlanSnapshot(
    Guid Id,
    Guid LearningPathId,
    string EmployeeId,
    decimal HoursPerWeek,
    DateOnly WeekStart,
    IReadOnlyList<Guid> PlannedStepIds,
    DateOnly? ExpectedFinishDate,
    DateTimeOffset UpdatedAt);