using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLearningPathGenerator(
    NpgsqlDataSource dataSource,
    ILearningPathGapReader gapReader,
    ISkillPrerequisites prerequisites,
    ILearningPathEventLog eventLog) : ILearningPathGenerator
{
    public async Task<LearningPathGenerationResult> GenerateRolePathAsync(
        string employeeId,
        CancellationToken cancellationToken)
    {
        var snapshot = await gapReader.ReadForEmployeeAsync(employeeId, cancellationToken).ConfigureAwait(false);
        if (snapshot.Gaps.Count == 0)
        {
            return new LearningPathGenerationResult(Guid.Empty, "role", []);
        }

        var prereqRows = await prerequisites.ListAllAsync(cancellationToken).ConfigureAwait(false);
        var orderedGaps = LearningPathStepPlanner.OrderGapsForPath(snapshot.Gaps, prereqRows);
        var planned = LearningPathStepPlanner.PlanLevelSteps(orderedGaps);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var assignmentId = await ReadPrimaryAssignmentIdAsync(connection, employeeId, cancellationToken)
            .ConfigureAwait(false);
        var pathId = await EnsureRoleLearningPathAsync(
            connection,
            employeeId,
            assignmentId,
            cancellationToken).ConfigureAwait(false);

        await using (var delete = new NpgsqlCommand(
            "DELETE FROM skill_bank.learning_path_step WHERE learning_path_id = $1",
            connection,
            transaction))
        {
            delete.Parameters.AddWithValue(pathId);
            await delete.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        var steps = new List<GeneratedLearningPathStep>(planned.Count);
        var order = 1;
        foreach (var step in planned)
        {
            await using var insert = new NpgsqlCommand(
                """
                INSERT INTO skill_bank.learning_path_step (
                    learning_path_id, skill_id, from_level, to_level, step_order, status, focus_sub_topic_ids)
                VALUES ($1, $2, $3, $4, $5, $6, $7)
                RETURNING id
                """,
                connection,
                transaction);
            insert.Parameters.AddWithValue(pathId);
            insert.Parameters.AddWithValue(step.SkillCode);
            insert.Parameters.AddWithValue((short)step.FromLevel);
            insert.Parameters.AddWithValue((short)step.ToLevel);
            insert.Parameters.AddWithValue(order);
            insert.Parameters.AddWithValue(LearningPathStepPlanner.StepStatusOpen);
            insert.Parameters.AddWithValue(step.FocusSubTopicIds.ToArray());
            var stepId = (Guid)(await insert.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;

            steps.Add(new GeneratedLearningPathStep(
                stepId,
                step.SkillCode,
                step.FromLevel,
                step.ToLevel,
                order,
                LearningPathStepPlanner.StepStatusOpen,
                step.FocusSubTopicIds));
            order++;
        }

        await eventLog.AppendInTransactionAsync(
            connection,
            transaction,
            new LearningPathEventWrite(
                employeeId,
                pathId,
                null,
                LearningPathEventTypes.Created,
                new Dictionary<string, object?> { ["stepCount"] = steps.Count }),
            cancellationToken).ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new LearningPathGenerationResult(pathId, "role", steps);
    }

    private static async Task<Guid?> ReadPrimaryAssignmentIdAsync(
        NpgsqlConnection connection,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT assignment_id
            FROM job_roles.employee_role_assignment
            WHERE employee_id = $1 AND assignment_type = 'primary'
              AND decision_status = 'approved' AND effective_to IS NULL
            ORDER BY effective_from DESC
            LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is Guid id ? id : null;
    }

    private static async Task<Guid> EnsureRoleLearningPathAsync(
        NpgsqlConnection connection,
        string employeeId,
        Guid? assignmentId,
        CancellationToken cancellationToken)
    {
        await using (var existing = new NpgsqlCommand(
            """
            SELECT id FROM skill_bank.learning_path
            WHERE employee_id = $1 AND kind = 'role' AND status = 'active'
              AND (($2::uuid IS NULL AND assignment_id IS NULL) OR assignment_id = $2)
            ORDER BY started_at DESC
            LIMIT 1
            """,
            connection))
        {
            existing.Parameters.AddWithValue(employeeId);
            existing.Parameters.AddWithValue(assignmentId is Guid aid ? aid : DBNull.Value);
            var found = await existing.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (found is Guid pathId)
                return pathId;
        }

        await using var insert = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.learning_path (employee_id, assignment_id, kind, status)
            VALUES ($1, $2, 'role', 'active')
            RETURNING id
            """,
            connection);
        insert.Parameters.AddWithValue(employeeId);
        insert.Parameters.AddWithValue(assignmentId is Guid newAid ? newAid : DBNull.Value);
        return (Guid)(await insert.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
    }
}