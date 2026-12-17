using System.Text.Json;
using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLessonReaderView(
    NpgsqlDataSource dataSource,
    ILessonProgress lessonProgress,
    ILearningPathPracticeReader practiceReader,
    ILearningPathStepDetailView stepDetailView) : ILessonReaderView
{
    public async Task<LessonReaderScreen> LoadAsync(string employeeId, Guid stepId, CancellationToken cancellationToken)
    {
        var detail = await stepDetailView.LoadAsync(employeeId, stepId, cancellationToken).ConfigureAwait(false);

        if (detail.LessonPreparing || detail.Lesson is null)
        {
            return new LessonReaderScreen(
                "preparing",
                stepId,
                await LoadDisplayNameAsync(employeeId, cancellationToken).ConfigureAwait(false),
                detail.SkillCode,
                detail.SkillName,
                detail.TagLabel,
                detail.FromLevel,
                detail.ToLevel,
                detail.VerifiedLevel,
                detail.Status,
                null,
                null,
                0,
                0,
                0,
                null,
                [],
                [],
                [],
                detail.Retake,
                null);
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            "SELECT content FROM skill_bank.lesson WHERE id = $1",
            connection);
        command.Parameters.AddWithValue(detail.Lesson.LessonId);
        var contentText = (string)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
        using var doc = JsonDocument.Parse(contentText);
        var root = doc.RootElement.Clone();
        var estimated = root.TryGetProperty("estimated_minutes", out var em) && em.TryGetInt32(out var mins)
            ? mins
            : detail.Lesson.EstimatedMinutes;

        var progress = await lessonProgress.GetForStepAsync(employeeId, stepId, cancellationToken).ConfigureAwait(false);
        var sectionsDone = progress?.SectionsDone ?? [];
        var exercisesDone = progress?.ExercisesDone ?? [];
        var practiceMask = progress?.PracticeMask ?? 0;

        var navigable = detail.Lesson.Sections.Select(s => s.SectionId).ToList();
        var percent = LessonNavigation.PercentRead(sectionsDone, navigable);
        if (string.Equals(progress?.Status, "completed", StringComparison.Ordinal))
            percent = 100;
        var remaining = LessonNavigation.RemainingMinutes(estimated, percent);

        var sectionRows = detail.Lesson.Sections.Select(row =>
        {
            var isRead = sectionsDone.Contains(row.SectionId, StringComparer.Ordinal);
            return new LessonReaderSectionRow(row.SectionId, row.Title, row.Kind, row.IsFocus, isRead);
        }).ToList();

        LessonReaderPracticeCard? practiceCard = null;
        var items = await practiceReader.ListForLessonAsync(detail.Lesson.LessonId, cancellationToken).ConfigureAwait(false);
        if (items.Count > 0)
        {
            var done = LessonNavigation.PracticeDoneCount(practiceMask, items.Count);
            practiceCard = new LessonReaderPracticeCard(items.Count, done, items);
        }
        else if (detail.Practice is not null)
        {
            practiceCard = new LessonReaderPracticeCard(detail.Practice.Total, detail.Practice.Done, []);
        }

        return new LessonReaderScreen(
            "live",
            stepId,
            await LoadDisplayNameAsync(employeeId, cancellationToken).ConfigureAwait(false),
            detail.SkillCode,
            detail.SkillName,
            detail.TagLabel,
            detail.FromLevel,
            detail.ToLevel,
            detail.VerifiedLevel,
            detail.Status,
            detail.Lesson.LessonId,
            root,
            estimated,
            percent,
            remaining,
            detail.Lesson.ResumeSectionId,
            sectionRows,
            sectionsDone,
            exercisesDone,
            detail.Retake,
            practiceCard);
    }

    private async Task<string> LoadDisplayNameAsync(string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            "SELECT display_name FROM workforce.person WHERE employee_id = $1",
            connection);
        command.Parameters.AddWithValue(employeeId);
        return (await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string) ?? employeeId;
    }
}