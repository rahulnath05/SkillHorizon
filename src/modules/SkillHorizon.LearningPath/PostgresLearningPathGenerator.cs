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
        var planned = await PlanStepsForEmployeeGapsAsync(employeeId, cancellationToken).ConfigureAwait(false);
        if (planned is null)
            return new LearningPathGenerationResult(Guid.Empty, "role", []);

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

        var steps = await InsertPlannedStepsAsync(
            connection,
            transaction,
            pathId,
            planned,
            startOrder: 1,
            cancellationToken).ConfigureAwait(false);

        await eventLog.AppendInTransactionAsync(
            connection,
            transaction,
            new LearningPathEventWrite(
                employeeId,
                pathId,
                null,
                LearningPathEventTypes.Regenerated,
                new Dictionary<string, object?> { ["stepCount"] = steps.Count }),
            cancellationToken).ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new LearningPathGenerationResult(pathId, "role", steps);
    }

    public async Task<LearningPathGenerationResult> SyncRolePathFromGapsAsync(
        string employeeId,
        CancellationToken cancellationToken)
    {
        var planned = await PlanStepsForEmployeeGapsAsync(employeeId, cancellationToken).ConfigureAwait(false);
        if (planned is null)
            return new LearningPathGenerationResult(Guid.Empty, "role", []);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var assignmentId = await ReadPrimaryAssignmentIdAsync(connection, employeeId, cancellationToken)
            .ConfigureAwait(false);
        var pathExisted = await RolePathExistsAsync(connection, employeeId, cancellationToken)
            .ConfigureAwait(false);
        var pathId = await EnsureRoleLearningPathAsync(
            connection,
            employeeId,
            assignmentId,
            cancellationToken).ConfigureAwait(false);

        var existingKeys = await LoadExistingStepKeysAsync(connection, pathId, cancellationToken).ConfigureAwait(false);
        var maxOrder = await ReadMaxStepOrderAsync(connection, pathId, cancellationToken).ConfigureAwait(false);
        var toInsert = planned
            .Where(step => !existingKeys.Contains(StepKey(step.SkillCode, step.FromLevel, step.ToLevel)))
            .ToList();

        var added = toInsert.Count == 0
            ? []
            : await InsertPlannedStepsAsync(
                connection,
                transaction,
                pathId,
                toInsert,
                startOrder: maxOrder + 1,
                cancellationToken).ConfigureAwait(false);

        if (added.Count > 0)
        {
            var eventType = pathExisted ? LearningPathEventTypes.StepsSynced : LearningPathEventTypes.Created;
            await eventLog.AppendInTransactionAsync(
                connection,
                transaction,
                new LearningPathEventWrite(
                    employeeId,
                    pathId,
                    null,
                    eventType,
                    new Dictionary<string, object?> { ["stepCount"] = added.Count }),
                cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new LearningPathGenerationResult(pathId, "role", added);
    }

    private async Task<IReadOnlyList<PlannedLearningPathStep>?> PlanStepsForEmployeeGapsAsync(
        string employeeId,
        CancellationToken cancellationToken)
    {
        var snapshot = await gapReader.ReadForEmployeeAsync(employeeId, cancellationToken).ConfigureAwait(false);
        if (snapshot.Gaps.Count == 0)
            return null;

        var prereqRows = await prerequisites.ListAllAsync(cancellationToken).ConfigureAwait(false);
        var orderedGaps = LearningPathStepPlanner.OrderGapsForPath(snapshot.Gaps, prereqRows);
        return LearningPathStepPlanner.PlanLevelSteps(orderedGaps);
    }

    private static async Task<List<GeneratedLearningPathStep>> InsertPlannedStepsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid pathId,
        IReadOnlyList<PlannedLearningPathStep> planned,
        int startOrder,
        CancellationToken cancellationToken)
    {
        var steps = new List<GeneratedLearningPathStep>(planned.Count);
        var order = startOrder;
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

        return steps;
    }

    private static (string SkillCode, int FromLevel, int ToLevel) StepKey(string skillCode, int fromLevel, int toLevel) =>
        (skillCode, fromLevel, toLevel);

    private static async Task<HashSet<(string SkillCode, int FromLevel, int ToLevel)>> LoadExistingStepKeysAsync(
        NpgsqlConnection connection,
        Guid pathId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT skill_id, from_level, to_level
            FROM skill_bank.learning_path_step
            WHERE learning_path_id = $1
            """,
            connection);
        command.Parameters.AddWithValue(pathId);
        var keys = new HashSet<(string, int, int)>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            keys.Add((reader.GetString(0), reader.GetInt16(1), reader.GetInt16(2)));
        return keys;
    }

    private static async Task<int> ReadMaxStepOrderAsync(
        NpgsqlConnection connection,
        Guid pathId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT COALESCE(MAX(step_order), 0) FROM skill_bank.learning_path_step WHERE learning_path_id = $1",
            connection);
        command.Parameters.AddWithValue(pathId);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
    }

    private static async Task<bool> RolePathExistsAsync(
        NpgsqlConnection connection,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT 1 FROM skill_bank.learning_path
            WHERE employee_id = $1 AND kind = 'role' AND status = 'active'
            LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null;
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
            ORDER BY started_at DESC
            LIMIT 1
            """,
            connection))
        {
            existing.Parameters.AddWithValue(employeeId);
            var found = await existing.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (found is Guid pathId)
            {
                if (assignmentId is Guid aid)
                {
                    await using var patch = new NpgsqlCommand(
                        """
                        UPDATE skill_bank.learning_path
                        SET assignment_id = $2
                        WHERE id = $1 AND assignment_id IS NULL
                        """,
                        connection);
                    patch.Parameters.AddWithValue(pathId);
                    patch.Parameters.AddWithValue(aid);
                    await patch.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }

                return pathId;
            }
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