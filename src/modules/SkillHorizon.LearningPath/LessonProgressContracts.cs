namespace SkillHorizon.LearningPath;

public interface ILessonProgress
{
    Task<LessonProgressSnapshot> RecordSectionAsync(
        string employeeId,
        Guid learningPathStepId,
        string subTopicId,
        bool exerciseCompleted,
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
    DateTimeOffset? CompletedAt);