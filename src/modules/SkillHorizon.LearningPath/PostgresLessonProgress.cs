using System.Text.Json;
using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLessonProgress(NpgsqlDataSource dataSource) : ILessonProgress
{
    public async Task<LessonProgressUpdateResult> RecordSectionAsync(
        string employeeId,
        Guid learningPathStepId,
        string sectionId,
        bool markSectionRead,
        bool exerciseCompleted,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var step = await LoadStepAsync(connection, transaction, learningPathStepId, employeeId, cancellationToken)
            .ConfigureAwait(false);
        if (step.LessonId is null)
            throw new InvalidOperationException("Path step has no lesson assigned yet.");

        var lessonMeta = await LoadLessonMetaAsync(connection, transaction, step.LessonId.Value, cancellationToken)
            .ConfigureAwait(false);
        if (!LessonNavigation.IsAllowedSectionId(sectionId, lessonMeta.SubTopicIds))
            throw new InvalidOperationException($"Section '{sectionId}' is not part of this step's lesson.");

        var progress = await UpsertProgressRowAsync(
            connection,
            transaction,
            employeeId,
            learningPathStepId,
            step.LessonId.Value,
            cancellationToken).ConfigureAwait(false);

        var sections = progress.SectionsDone.ToList();
        if (markSectionRead)
            sections = AppendUnique(sections, sectionId);

        var exercises = progress.ExercisesDone.ToList();
        if (exerciseCompleted && lessonMeta.SubTopicIds.Contains(sectionId, StringComparer.Ordinal))
            exercises = AppendUnique(exercises, sectionId);

        var allSubTopicsRead = lessonMeta.SubTopicIds.All(sections.Contains);
        var allExercisesDone = lessonMeta.SubTopicIds.All(exercises.Contains);
        var completed = allSubTopicsRead && allExercisesDone;
        var status = completed ? "completed" : "in_progress";

        var snapshot = await SaveProgressAsync(
            connection,
            transaction,
            progress.Id,
            employeeId,
            learningPathStepId,
            sections,
            exercises,
            progress.PracticeMask,
            status,
            cancellationToken).ConfigureAwait(false);

        if (string.Equals(step.Status, "open", StringComparison.Ordinal) && markSectionRead)
        {
            await using var stepUpdate = new NpgsqlCommand(
                """
                UPDATE skill_bank.learning_path_step
                SET status = 'in_progress'
                WHERE id = $1 AND status = 'open'
                """,
                connection,
                transaction);
            stepUpdate.Parameters.AddWithValue(learningPathStepId);
            await stepUpdate.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return ToUpdateResult(snapshot, lessonMeta);
    }

    public async Task<LessonProgressUpdateResult> RecordPracticeItemAsync(
        string employeeId,
        Guid learningPathStepId,
        Guid practiceItemId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var step = await LoadStepAsync(connection, transaction, learningPathStepId, employeeId, cancellationToken)
            .ConfigureAwait(false);
        if (step.LessonId is null)
            throw new InvalidOperationException("Path step has no lesson assigned yet.");

        var lessonMeta = await LoadLessonMetaAsync(connection, transaction, step.LessonId.Value, cancellationToken)
            .ConfigureAwait(false);

        await using (var practiceCmd = new NpgsqlCommand(
            "SELECT sort_order FROM skill_bank.practice_item WHERE id = $1 AND lesson_id = $2",
            connection,
            transaction))
        {
            practiceCmd.Parameters.AddWithValue(practiceItemId);
            practiceCmd.Parameters.AddWithValue(step.LessonId.Value);
            var sort = await practiceCmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (sort is null)
                throw new InvalidOperationException("That practice question is not part of this lesson.");

            var bitIndex = Convert.ToInt32(sort) - 1;
            if (bitIndex is < 0 or > 14)
                throw new InvalidOperationException("Practice sort order is out of range.");

            var progress = await UpsertProgressRowAsync(
                connection,
                transaction,
                employeeId,
                learningPathStepId,
                step.LessonId.Value,
                cancellationToken).ConfigureAwait(false);

            var mask = (short)(progress.PracticeMask | (short)(1 << bitIndex));
            var snapshot = await SaveProgressAsync(
                connection,
                transaction,
                progress.Id,
                employeeId,
                learningPathStepId,
                progress.SectionsDone,
                progress.ExercisesDone,
                mask,
                progress.Status,
                cancellationToken).ConfigureAwait(false);

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return ToUpdateResult(snapshot, lessonMeta);
        }
    }

    public async Task<LessonProgressSnapshot?> GetForStepAsync(
        string employeeId,
        Guid learningPathStepId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT id, learning_path_step_id, lesson_id, status, sections_done, exercises_done, practice_score, completed_at
            FROM skill_bank.lesson_progress
            WHERE employee_id = $1 AND learning_path_step_id = $2
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(learningPathStepId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return ReadSnapshot(reader);
    }

    private static LessonProgressUpdateResult ToUpdateResult(LessonProgressSnapshot snapshot, LessonMeta meta)
    {
        var percent = LessonNavigation.PercentRead(snapshot.SectionsDone, meta.NavigableSectionIds);
        if (string.Equals(snapshot.Status, "completed", StringComparison.Ordinal))
            percent = 100;
        var remaining = LessonNavigation.RemainingMinutes(meta.EstimatedMinutes, percent);
        var practiceDone = LessonNavigation.PracticeDoneCount(snapshot.PracticeMask, meta.PracticeTotal);
        return new LessonProgressUpdateResult(snapshot, percent, remaining, practiceDone);
    }

    private static async Task<LessonProgressSnapshot> SaveProgressAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid progressId,
        string employeeId,
        Guid learningPathStepId,
        IReadOnlyList<string> sections,
        IReadOnlyList<string> exercises,
        short practiceMask,
        string status,
        CancellationToken cancellationToken)
    {
        await using var update = new NpgsqlCommand(
            """
            UPDATE skill_bank.lesson_progress
            SET sections_done = $3,
                exercises_done = $4,
                practice_score = $5,
                status = $6,
                completed_at = CASE WHEN $6 = 'completed' THEN COALESCE(completed_at, now()) ELSE NULL END,
                updated_at = now()
            WHERE id = $1 AND employee_id = $2
            RETURNING id, learning_path_step_id, lesson_id, status, sections_done, exercises_done, practice_score, completed_at
            """,
            connection,
            transaction);
        update.Parameters.AddWithValue(progressId);
        update.Parameters.AddWithValue(employeeId);
        update.Parameters.AddWithValue(sections.ToArray());
        update.Parameters.AddWithValue(exercises.ToArray());
        update.Parameters.AddWithValue(practiceMask);
        update.Parameters.AddWithValue(status);
        await using var reader = await update.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
        return ReadSnapshot(reader, learningPathStepId);
    }

    private static LessonProgressSnapshot ReadSnapshot(NpgsqlDataReader reader, Guid? stepIdOverride = null) =>
        new(
            reader.GetGuid(0),
            stepIdOverride ?? reader.GetFieldValue<Guid>(1),
            reader.GetFieldValue<Guid>(2),
            reader.GetString(3),
            reader.GetFieldValue<string[]>(4),
            reader.GetFieldValue<string[]>(5),
            reader.IsDBNull(6) ? (short)0 : reader.GetInt16(6),
            reader.IsDBNull(7) ? null : reader.GetFieldValue<DateTimeOffset>(7));

    private static async Task<(Guid Id, List<string> SectionsDone, List<string> ExercisesDone, short PracticeMask, string Status)> UpsertProgressRowAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        Guid learningPathStepId,
        Guid lessonId,
        CancellationToken cancellationToken)
    {
        await using var insert = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.lesson_progress (employee_id, learning_path_step_id, lesson_id, status)
            VALUES ($1, $2, $3, 'in_progress')
            ON CONFLICT (employee_id, learning_path_step_id) DO UPDATE
            SET lesson_id = EXCLUDED.lesson_id,
                updated_at = now()
            RETURNING id, sections_done, exercises_done, practice_score, status
            """,
            connection,
            transaction);
        insert.Parameters.AddWithValue(employeeId);
        insert.Parameters.AddWithValue(learningPathStepId);
        insert.Parameters.AddWithValue(lessonId);
        await using var reader = await insert.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
        return (
            reader.GetGuid(0),
            reader.GetFieldValue<string[]>(1).ToList(),
            reader.GetFieldValue<string[]>(2).ToList(),
            reader.IsDBNull(3) ? (short)0 : reader.GetInt16(3),
            reader.GetString(4));
    }

    private static async Task<(Guid StepId, Guid? LessonId, string Status)> LoadStepAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid learningPathStepId,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT s.id, s.lesson_id, s.status
            FROM skill_bank.learning_path_step s
            INNER JOIN skill_bank.learning_path p ON p.id = s.learning_path_id
            WHERE s.id = $1 AND p.employee_id = $2
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(learningPathStepId);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("Learning path step was not found.");
        return (
            reader.GetGuid(0),
            reader.IsDBNull(1) ? null : reader.GetGuid(1),
            reader.GetString(2));
    }

    private sealed record LessonMeta(
        IReadOnlyList<string> SubTopicIds,
        IReadOnlyList<string> NavigableSectionIds,
        int EstimatedMinutes,
        int PracticeTotal);

    private static async Task<LessonMeta> LoadLessonMetaAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid lessonId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT content FROM skill_bank.lesson WHERE id = $1",
            connection,
            transaction);
        command.Parameters.AddWithValue(lessonId);
        var content = (string)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;
        var list = new List<string>();
        foreach (var section in root.GetProperty("sub_topics").EnumerateArray())
            list.Add(section.GetProperty("sub_topic_id").GetString() ?? "");
        var estimated = root.TryGetProperty("estimated_minutes", out var em) && em.TryGetInt32(out var mins)
            ? mins
            : Math.Max(20, list.Count * 10);

        await using var practiceCount = new NpgsqlCommand(
            "SELECT count(*) FROM skill_bank.practice_item WHERE lesson_id = $1",
            connection,
            transaction);
        practiceCount.Parameters.AddWithValue(lessonId);
        var practiceTotal = Convert.ToInt32(await practiceCount.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));

        var navigable = LessonNavigation.BuildNavigableSectionIds(list);
        return new LessonMeta(list, navigable, estimated, practiceTotal);
    }

    private static List<string> AppendUnique(IReadOnlyList<string> existing, string value)
    {
        var list = existing.ToList();
        if (!list.Contains(value, StringComparer.Ordinal))
            list.Add(value);
        return list;
    }
}