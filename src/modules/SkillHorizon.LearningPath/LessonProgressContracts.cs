namespace SkillHorizon.LearningPath;

public interface ILessonProgress
{
    Task<LessonProgressUpdateResult> RecordSectionAsync(
        string employeeId,
        Guid learningPathStepId,
        string sectionId,
        bool markSectionRead,
        bool exerciseCompleted,
        CancellationToken cancellationToken);

    Task<LessonProgressUpdateResult> RecordPracticeItemAsync(
        string employeeId,
        Guid learningPathStepId,
        Guid practiceItemId,
        CancellationToken cancellationToken);

    Task<LessonProgressSnapshot?> GetForStepAsync(
        string employeeId,
        Guid learningPathStepId,
        CancellationToken cancellationToken);
}

public sealed record LessonProgressSnapshot(
    Guid Id,
    Guid LearningPathStepId,
    Guid LessonId,
    string Status,
    IReadOnlyList<string> SectionsDone,
    IReadOnlyList<string> ExercisesDone,
    short PracticeMask,
    DateTimeOffset? CompletedAt);

public sealed record LessonProgressUpdateResult(
    LessonProgressSnapshot Snapshot,
    int PercentRead,
    int RemainingMinutes,
    int PracticeDone);