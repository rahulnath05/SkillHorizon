namespace SkillHorizon.LearningPath;

public interface ILearningPathStepDetailView
{
    Task<LearningPathStepDetailScreen> LoadAsync(
        string employeeId,
        Guid stepId,
        CancellationToken cancellationToken);
}

public sealed record LearningPathStepDetailScreen(
    Guid StepId,
    string SkillCode,
    string SkillName,
    string TagLabel,
    int FromLevel,
    int ToLevel,
    int VerifiedLevel,
    int TargetLevel,
    string Status,
    DateOnly? PassedOn,
    bool LessonPreparing,
    LearningPathStepLessonCard? Lesson,
    IReadOnlyList<string> FocusSubTopicIds,
    LearningPathStepRetakeCard? Retake,
    LearningPathStepPracticeCard? Practice,
    bool MarkedDoneByEmployee);

public sealed record LearningPathStepLessonCard(
    Guid LessonId,
    string Title,
    int EstimatedMinutes,
    int PercentRead,
    string? ResumeSectionId,
    IReadOnlyList<LearningPathLessonSectionRow> Sections);

public sealed record LearningPathLessonSectionRow(
    string SectionId,
    string Title,
    string Kind,
    string ProgressState,
    bool IsFocus);

public sealed record LearningPathStepRetakeCard(
    int Level,
    int QuestionCount,
    int Minutes,
    bool Available,
    DateTimeOffset? CooldownUntil,
    DateTimeOffset? CooldownEndedOn);

public sealed record LearningPathStepPracticeCard(
    int Total,
    int Done);