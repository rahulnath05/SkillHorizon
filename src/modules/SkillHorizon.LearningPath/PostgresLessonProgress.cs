using System.Text.Json;
using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLessonProgress(NpgsqlDataSource dataSource) : ILessonProgress
{
    public async Task<LessonProgressSnapshot> RecordSectionAsync(
        string employeeId,
        Guid learningPathStepId,
        string subTopicId,
        bool exerciseCompleted,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var step = await LoadStepAsync(connection, transaction, learningPathStepId, cancellationToken)
            .ConfigureAwait(false);
        if (step.LessonId is null)
            throw new InvalidOperationException("Path step has no lesson assigned yet.");

        var subTopicIds = await LoadLessonSubTopicIdsAsync(connection, transaction, step.LessonId.Value, cancellationToken)
            .ConfigureAwait(false);
        if (!subTopicIds.Contains(subTopicId, StringComparer.Ordinal))
            throw new InvalidOperationException($"Sub-topic '{subTopicId}' is not part of this step's lesson.");

        var progress = await UpsertProgressRowAsync(
            connection,
            transaction,
            employeeId,
            learningPathStepId,
            step.LessonId.Value,
            cancellationToken).ConfigureAwait(false);

        var sections = AppendUnique(progress.SectionsDone, subTopicId);
        var exercises = exerciseCompleted
            ? AppendUnique(progress.ExercisesDone, subTopicId)
            : progress.ExercisesDone.ToList();

        var allSectionsDone = subTopicIds.All(sections.Contains);
        var allExercisesDone = subTopicIds.All(exercises.Contains);
        var completed = allSectionsDone && allExercisesDone;
        var status = completed ? "completed" : "in_progress";

        await using (var update = new NpgsqlCommand(
            """
            UPDATE skill_bank.lesson_progress
            SET sections_done = $3,
                exercises_done = $4,
                status = $5,
                completed_at = CASE WHEN $5 = 'completed' THEN COALESCE(completed_at, now()) ELSE NULL END,
                updated_at = now()
            WHERE id = $1 AND employee_id = $2
            RETURNING id, lesson_id, status, sections_done, exercises_done, completed_at
            """,
            connection,
            transaction))
        {
            update.Parameters.AddWithValue(progress.Id);
            update.Parameters.AddWithValue(employeeId);
            update.Parameters.AddWithValue(sections.ToArray());
            update.Parameters.AddWithValue(exercises.ToArray());
            update.Parameters.AddWithValue(status);
            await using var reader = await update.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
            var snapshot = new LessonProgressSnapshot(
                reader.GetGuid(0),
                learningPathStepId,
                reader.GetGuid(1),
                reader.GetString(2),
                reader.GetFieldValue<string[]>(3),
                reader.GetFieldValue<string[]>(4),
                reader.IsDBNull(5) ? null : reader.GetFieldValue<DateTimeOffset>(5));
            await reader.CloseAsync().ConfigureAwait(false);

            if (string.Equals(step.Status, "open", StringComparison.Ordinal))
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
            return snapshot;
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
            SELECT id, learning_path_step_id, lesson_id, status, sections_done, exercises_done, completed_at
            FROM skill_bank.lesson_progress
            WHERE employee_id = $1 AND learning_path_step_id = $2
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(learningPathStepId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new LessonProgressSnapshot(
            reader.GetGuid(0),
            reader.GetFieldValue<Guid>(1),
            reader.GetFieldValue<Guid>(2),
            reader.GetString(3),
            reader.GetFieldValue<string[]>(4),
            reader.GetFieldValue<string[]>(5),
            reader.IsDBNull(6) ? null : reader.GetFieldValue<DateTimeOffset>(6));
    }

    private static async Task<(Guid Id, List<string> SectionsDone, List<string> ExercisesDone)> UpsertProgressRowAsync(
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
            RETURNING id, sections_done, exercises_done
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
            reader.GetFieldValue<string[]>(2).ToList());
    }

    private static async Task<(Guid StepId, Guid? LessonId, string Status)> LoadStepAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid learningPathStepId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT id, lesson_id, status FROM skill_bank.learning_path_step WHERE id = $1",
            connection,
            transaction);
        command.Parameters.AddWithValue(learningPathStepId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("Learning path step was not found.");
        return (
            reader.GetGuid(0),
            reader.IsDBNull(1) ? null : reader.GetGuid(1),
            reader.GetString(2));
    }

    private static async Task<IReadOnlyList<string>> LoadLessonSubTopicIdsAsync(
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
        var list = new List<string>();
        foreach (var section in doc.RootElement.GetProperty("sub_topics").EnumerateArray())
            list.Add(section.GetProperty("sub_topic_id").GetString() ?? "");
        return list;
    }

    private static List<string> AppendUnique(IReadOnlyList<string> existing, string value)
    {
        var list = existing.ToList();
        if (!list.Contains(value, StringComparer.Ordinal))
            list.Add(value);
        return list;
    }
}