using System.Text.Json;
using Npgsql;
using SkillHorizon.SkillAssessment;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLearningPathStepActions(
    NpgsqlDataSource dataSource,
    ILessonProgress lessonProgress,
    IAssessmentSitting assessmentSitting,
    ILearningPathEventLog eventLog) : ILearningPathStepActions
{
    private static readonly HashSet<string> RetakeEligibleStatuses = new(StringComparer.Ordinal)
    {
        "done_by_employee",
        "retake_waiting_cooldown",
    };

    public async Task<LearningPathRetakeRequestResult> RequestRetakeAsync(
        string employeeId,
        Guid learningPathStepId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var step = await LoadRetakeStepForEmployeeAsync(connection, employeeId, learningPathStepId, cancellationToken)
            .ConfigureAwait(false);
        var pathId = step.PathId;

        if (string.Equals(step.Status, "passed", StringComparison.Ordinal))
            throw new InvalidOperationException("This step is already passed.");

        if (!RetakeEligibleStatuses.Contains(step.Status))
        {
            throw new InvalidOperationException(
                "Mark this step done before requesting a retake assessment.");
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        try
        {
            var session = await assessmentSitting.StartRetakeAsync(
                employeeId,
                step.SkillCode,
                learningPathStepId,
                step.ToLevel,
                today,
                "primary",
                cancellationToken).ConfigureAwait(false);

            await using var update = new NpgsqlCommand(
                """
                UPDATE skill_bank.learning_path_step
                SET status = 'retake_requested',
                    retake_session_id = $2,
                    retake_cooldown_until = NULL
                WHERE id = $1
                """,
                connection);
            update.Parameters.AddWithValue(learningPathStepId);
            update.Parameters.AddWithValue(session.SessionId);
            await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

            await eventLog.AppendAsync(
                new LearningPathEventWrite(
                    employeeId,
                    pathId,
                    learningPathStepId,
                    LearningPathEventTypes.RetakeRequested,
                    new Dictionary<string, object?> { ["sessionId"] = session.SessionId }),
                cancellationToken).ConfigureAwait(false);

            return new LearningPathRetakeRequestResult(
                "accepted",
                learningPathStepId,
                "retake_requested",
                session.SessionId,
                null,
                null);
        }
        catch (SkillAssessmentException error) when (string.Equals(error.Code, "cool_down", StringComparison.Ordinal))
        {
            var cooldownUntil = error.CooldownUntil
                ?? throw new InvalidOperationException("Cool-down block did not include a date.");

            await using var update = new NpgsqlCommand(
                """
                UPDATE skill_bank.learning_path_step
                SET status = 'retake_waiting_cooldown',
                    retake_cooldown_until = $2
                WHERE id = $1
                """,
                connection);
            update.Parameters.AddWithValue(learningPathStepId);
            update.Parameters.AddWithValue(cooldownUntil);
            await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

            await eventLog.AppendAsync(
                new LearningPathEventWrite(
                    employeeId,
                    pathId,
                    learningPathStepId,
                    LearningPathEventTypes.RetakeBlocked,
                    new Dictionary<string, object?> { ["cooldownUntil"] = cooldownUntil }),
                cancellationToken).ConfigureAwait(false);

            return new LearningPathRetakeRequestResult(
                "blocked",
                learningPathStepId,
                "retake_waiting_cooldown",
                null,
                cooldownUntil,
                error.Code);
        }
    }
    public async Task<LearningPathStepDoneResult> MarkDoneByEmployeeAsync(
        string employeeId,
        Guid learningPathStepId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var step = await LoadStepForEmployeeAsync(connection, employeeId, learningPathStepId, cancellationToken)
            .ConfigureAwait(false);

        if (string.Equals(step.Status, "passed", StringComparison.Ordinal))
            throw new InvalidOperationException("This step is already passed.");

        var warning = await BuildUnfinishedLessonWarningAsync(
            employeeId,
            learningPathStepId,
            step.LessonId,
            cancellationToken).ConfigureAwait(false);

        if (!string.Equals(step.Status, "done_by_employee", StringComparison.Ordinal))
        {
            await using var update = new NpgsqlCommand(
                """
                UPDATE skill_bank.learning_path_step
                SET status = 'done_by_employee'
                WHERE id = $1
                  AND status IN ('open', 'in_progress', 'done_by_employee')
                """,
                connection);
            update.Parameters.AddWithValue(learningPathStepId);
            var rows = await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (rows == 0)
                throw new InvalidOperationException("Step could not be marked done.");
        }

        await eventLog.AppendAsync(
            new LearningPathEventWrite(
                employeeId,
                step.PathId,
                learningPathStepId,
                LearningPathEventTypes.StepDone,
                null),
            cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(warning))
        {
            await eventLog.AppendAsync(
                new LearningPathEventWrite(
                    employeeId,
                    step.PathId,
                    learningPathStepId,
                    LearningPathEventTypes.WarningShown,
                    new Dictionary<string, object?> { ["message"] = warning }),
                cancellationToken).ConfigureAwait(false);
        }

        return new LearningPathStepDoneResult(learningPathStepId, "done_by_employee", warning);
    }

    private async Task<string?> BuildUnfinishedLessonWarningAsync(
        string employeeId,
        Guid learningPathStepId,
        Guid? lessonId,
        CancellationToken cancellationToken)
    {
        if (lessonId is null)
        {
            return "This step does not have a lesson yet. You can still mark it done and come back to study later.";
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var subTopicIds = await LoadLessonSubTopicIdsAsync(connection, lessonId.Value, cancellationToken)
            .ConfigureAwait(false);
        if (subTopicIds.Count == 0)
            return null;

        var progress = await lessonProgress.GetForStepAsync(employeeId, learningPathStepId, cancellationToken)
            .ConfigureAwait(false);
        if (progress is not null && string.Equals(progress.Status, "completed", StringComparison.Ordinal))
            return null;

        var sectionsDone = progress?.SectionsDone ?? [];
        var exercisesDone = progress?.ExercisesDone ?? [];
        var sectionsRemaining = subTopicIds.Count(id => !sectionsDone.Contains(id, StringComparer.Ordinal));
        var exercisesRemaining = subTopicIds.Count(id => !exercisesDone.Contains(id, StringComparer.Ordinal));

        if (sectionsRemaining == 0 && exercisesRemaining == 0)
            return null;

        return
            "You have not finished every section and exercise in this lesson. You can still mark this step done and request a retake when you are ready.";
    }

    private static async Task<(Guid PathId, string SkillCode, short ToLevel, string Status)> LoadRetakeStepForEmployeeAsync(
        NpgsqlConnection connection,
        string employeeId,
        Guid learningPathStepId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT s.learning_path_id, s.skill_id, s.to_level, s.status
            FROM skill_bank.learning_path_step s
            INNER JOIN skill_bank.learning_path p ON p.id = s.learning_path_id
            WHERE s.id = $1 AND p.employee_id = $2
            """,
            connection);
        command.Parameters.AddWithValue(learningPathStepId);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("Learning path step was not found for this employee.");
        return (reader.GetGuid(0), reader.GetString(1), reader.GetInt16(2), reader.GetString(3));
    }

    private static async Task<(Guid StepId, Guid PathId, Guid? LessonId, string Status)> LoadStepForEmployeeAsync(
        NpgsqlConnection connection,
        string employeeId,
        Guid learningPathStepId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT s.id, s.learning_path_id, s.lesson_id, s.status
            FROM skill_bank.learning_path_step s
            INNER JOIN skill_bank.learning_path p ON p.id = s.learning_path_id
            WHERE s.id = $1 AND p.employee_id = $2
            """,
            connection);
        command.Parameters.AddWithValue(learningPathStepId);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("Learning path step was not found for this employee.");
        return (
            reader.GetGuid(0),
            reader.GetGuid(1),
            reader.IsDBNull(2) ? null : reader.GetGuid(2),
            reader.GetString(3));
    }

    private static async Task<IReadOnlyList<string>> LoadLessonSubTopicIdsAsync(
        NpgsqlConnection connection,
        Guid lessonId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT content FROM skill_bank.lesson WHERE id = $1",
            connection);
        command.Parameters.AddWithValue(lessonId);
        var content = (string)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
        using var doc = JsonDocument.Parse(content);
        var list = new List<string>();
        foreach (var section in doc.RootElement.GetProperty("sub_topics").EnumerateArray())
            list.Add(section.GetProperty("sub_topic_id").GetString() ?? "");
        return list;
    }
}