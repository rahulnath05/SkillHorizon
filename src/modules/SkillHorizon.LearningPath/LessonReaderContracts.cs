using System.Text.Json;

namespace SkillHorizon.LearningPath;

public interface ILessonReaderView
{
    Task<LessonReaderScreen> LoadAsync(string employeeId, Guid stepId, CancellationToken cancellationToken);
}

public sealed record LessonReaderScreen(
    string Status,
    Guid StepId,
    string DisplayName,
    string SkillCode,
    string SkillName,
    string TagLabel,
    int FromLevel,
    int ToLevel,
    int VerifiedLevel,
    string StepStatus,
    Guid? LessonId,
    JsonElement? Lesson,
    int EstimatedMinutes,
    int PercentRead,
    int RemainingMinutes,
    string? ResumeSectionId,
    IReadOnlyList<LessonReaderSectionRow> Sections,
    IReadOnlyList<string> SectionsDone,
    IReadOnlyList<string> ExercisesDone,
    LearningPathStepRetakeCard? Retake,
    LessonReaderPracticeCard? Practice);

public sealed record LessonReaderSectionRow(
    string SectionId,
    string Title,
    string Kind,
    bool IsFocus,
    bool IsRead);

public sealed record LessonReaderPracticeCard(int Total, int Done, IReadOnlyList<PracticeItemSnapshot> Items);