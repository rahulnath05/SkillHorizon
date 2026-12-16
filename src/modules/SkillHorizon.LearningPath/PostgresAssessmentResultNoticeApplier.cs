using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresAssessmentResultNoticeApplier(
    NpgsqlDataSource dataSource,
    ILearningPathEventLog eventLog) : IAssessmentResultNoticeApplier
{
    public async Task<IReadOnlyList<LearningPathStepResultApplication>> ApplyPendingForEmployeeAsync(
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var noticeIds = await ListPendingNoticeIdsAsync(connection, transaction, employeeId, cancellationToken)
            .ConfigureAwait(false);
        var applied = new List<LearningPathStepResultApplication>(noticeIds.Count);
        foreach (var noticeId in noticeIds)
        {
            var result = await ApplyNoticeCoreAsync(
                connection,
                transaction,
                employeeId,
                noticeId,
                cancellationToken).ConfigureAwait(false);
            if (result is not null)
                applied.Add(result);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return applied;
    }

    private static async Task<IReadOnlyList<long>> ListPendingNoticeIdsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT id
            FROM skill_bank.assessment_result_notice
            WHERE employee_id = $1
              AND learning_path_applied_at IS NULL
              AND learning_path_step_id IS NOT NULL
              AND passed IS NOT NULL
            ORDER BY created_at, id
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        var ids = new List<long>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            ids.Add(reader.GetInt64(0));
        return ids;
    }

    private async Task<LearningPathStepResultApplication?> ApplyNoticeCoreAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        long noticeId,
        CancellationToken cancellationToken)
    {
        await using var load = new NpgsqlCommand(
            """
            SELECT n.learning_path_step_id, n.passed, n.missed_sub_topic_ids, s.learning_path_id
            FROM skill_bank.assessment_result_notice n
            INNER JOIN skill_bank.learning_path_step s ON s.id = n.learning_path_step_id
            INNER JOIN skill_bank.learning_path p ON p.id = s.learning_path_id
            WHERE n.id = $1
              AND n.employee_id = $2
              AND n.learning_path_applied_at IS NULL
              AND n.learning_path_step_id IS NOT NULL
              AND n.passed IS NOT NULL
              AND p.employee_id = $2
            FOR UPDATE OF n
            """,
            connection,
            transaction);
        load.Parameters.AddWithValue(noticeId);
        load.Parameters.AddWithValue(employeeId);
        await using var reader = await load.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        var stepId = reader.GetGuid(0);
        var passed = reader.GetBoolean(1);
        var missedSubTopics = reader.GetFieldValue<string[]>(2);
        var pathId = reader.GetGuid(3);
        await reader.CloseAsync().ConfigureAwait(false);

        string stepStatus;
        string[] focusSubTopics;
        if (passed)
        {
            stepStatus = "passed";
            focusSubTopics = [];
            await using var update = new NpgsqlCommand(
                """
                UPDATE skill_bank.learning_path_step
                SET status = 'passed',
                    focus_sub_topic_ids = '{}',
                    retake_session_id = NULL,
                    retake_cooldown_until = NULL
                WHERE id = $1
                """,
                connection,
                transaction);
            update.Parameters.AddWithValue(stepId);
            await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        else
        {
            stepStatus = "open";
            focusSubTopics = missedSubTopics;
            await using var update = new NpgsqlCommand(
                """
                UPDATE skill_bank.learning_path_step
                SET status = 'open',
                    focus_sub_topic_ids = $2,
                    retake_session_id = NULL
                WHERE id = $1
                """,
                connection,
                transaction);
            update.Parameters.AddWithValue(stepId);
            update.Parameters.AddWithValue(focusSubTopics);
            await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await using var mark = new NpgsqlCommand(
            """
            UPDATE skill_bank.assessment_result_notice
            SET learning_path_applied_at = now()
            WHERE id = $1 AND learning_path_applied_at IS NULL
            """,
            connection,
            transaction);
        mark.Parameters.AddWithValue(noticeId);
        await mark.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        var eventType = passed ? LearningPathEventTypes.RetakePassed : LearningPathEventTypes.RetakeFailed;
        await eventLog.AppendInTransactionAsync(
            connection,
            transaction,
            new LearningPathEventWrite(
                employeeId,
                pathId,
                stepId,
                eventType,
                new Dictionary<string, object?> { ["noticeId"] = noticeId }),
            cancellationToken).ConfigureAwait(false);
        if (!passed)
        {
            await eventLog.AppendInTransactionAsync(
                connection,
                transaction,
                new LearningPathEventWrite(
                    employeeId,
                    pathId,
                    stepId,
                    LearningPathEventTypes.Regenerated,
                    new Dictionary<string, object?> { ["focusSubTopicIds"] = focusSubTopics }),
                cancellationToken).ConfigureAwait(false);
        }

        return new LearningPathStepResultApplication(
            noticeId,
            stepId,
            passed,
            stepStatus,
            focusSubTopics);
    }
}