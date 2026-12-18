using Npgsql;

namespace SkillHorizon.SkillAssessment;

public sealed class PostgresAssessmentSitting(
    NpgsqlDataSource dataSource,
    IEmployeeSkillProgress employeeSkillProgress,
    IRoleSkillTargets roleSkillTargets) : IAssessmentSitting
{
    public Task<StartedSession> StartInitialAsync(
        string employeeId,
        string skillCode,
        DateOnly asOf,
        string assignmentType,
        CancellationToken cancellationToken) =>
        StartAsync(
            employeeId,
            skillCode,
            asOf,
            assignmentType,
            kind: "initial",
            learningPathStepId: null,
            fixedStartLevel: null,
            cancellationToken);

    public Task<StartedSession> StartRetakeAsync(
        string employeeId,
        string skillCode,
        Guid learningPathStepId,
        int levelToTest,
        DateOnly asOf,
        string assignmentType,
        CancellationToken cancellationToken)
    {
        if (learningPathStepId == Guid.Empty)
            throw new SkillAssessmentException(422, "validation", "learningPathStepId is required.");
        if (levelToTest is < 1 or > 5)
            throw new SkillAssessmentException(422, "validation", "levelToTest must be between 1 and 5.");

        return StartAsync(
            employeeId,
            skillCode,
            asOf,
            assignmentType,
            kind: "retake",
            learningPathStepId,
            fixedStartLevel: levelToTest,
            cancellationToken);
    }

    private async Task<StartedSession> StartAsync(
        string employeeId,
        string skillCode,
        DateOnly asOf,
        string assignmentType,
        string kind,
        Guid? learningPathStepId,
        int? fixedStartLevel,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(skillCode))
            throw new SkillAssessmentException(422, "validation", "A skill code is required.");

        if (await RoleApprovalPendingGate.HasPendingAsync(dataSource, employeeId, cancellationToken).ConfigureAwait(false))
            RoleApprovalPendingGate.Refuse();

        var normalizedSkill = skillCode.Trim();
        var progressRows = await employeeSkillProgress.SyncFromCurrentRoleAsync(employeeId, asOf, assignmentType, cancellationToken)
            .ConfigureAwait(false);
        var skillProgress = progressRows.FirstOrDefault(row =>
            string.Equals(row.SkillCode, normalizedSkill, StringComparison.Ordinal));
        if (skillProgress is null)
            throw new SkillAssessmentException(404, "skill_not_on_role", "That skill is not on the current job role.");

        if (string.Equals(skillProgress.Status, ProgressStatus.NotAssessable, StringComparison.Ordinal))
            throw new SkillAssessmentException(409, "not_assessable", "This skill cannot be assessed yet.");

        var now = DateTimeOffset.UtcNow;
        if (skillProgress.CooldownUntil is DateTimeOffset cooldown && cooldown > now)
        {
            throw new SkillAssessmentException(
                409,
                "cool_down",
                "A cooldown is active until " + cooldown.ToString("O"),
                cooldown);
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var open = await LoadOpenSessionAsync(connection, employeeId, normalizedSkill, cancellationToken).ConfigureAwait(false);
        if (open is not null)
        {
            if (AssessmentOpenSessionPolicy.IsWithinResumeWindow(open.StartedAt, now))
            {
                return new StartedSession(
                    open.Id,
                    employeeId,
                    normalizedSkill,
                    open.StartLevel,
                    open.Kind,
                    open.StartedAt,
                    open.Status,
                    Resumed: true);
            }

            await AbandonSessionAsync(connection, open.Id, cancellationToken).ConfigureAwait(false);
        }

        var assignment = await roleSkillTargets.ListForEmployeeAsync(employeeId, asOf, assignmentType, cancellationToken)
            .ConfigureAwait(false);
        var startLevel = fixedStartLevel ?? (skillProgress.VerifiedLevel > 0 ? skillProgress.VerifiedLevel : skillProgress.TargetLevel);
        startLevel = Math.Clamp(startLevel, 1, 5);

        await using var insert = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.assessment_session (
                employee_id, skill_id, assignment_id, kind, start_level, learning_path_step_id, status)
            VALUES ($1, $2, $3, $4, $5, $6, 'in_progress')
            RETURNING id, started_at
            """,
            connection);
        insert.Parameters.AddWithValue(employeeId);
        insert.Parameters.AddWithValue(normalizedSkill);
        insert.Parameters.AddWithValue(assignment.AssignmentId);
        insert.Parameters.AddWithValue(kind);
        insert.Parameters.AddWithValue((short)startLevel);
        insert.Parameters.AddWithValue(learningPathStepId is Guid step ? step : DBNull.Value);
        await using var reader = await insert.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new SkillAssessmentException(500, "start_failed", "The sitting could not be created.");
        var sessionId = reader.GetInt64(0);
        var startedAt = reader.GetFieldValue<DateTimeOffset>(1);

        return new StartedSession(
            sessionId,
            employeeId,
            normalizedSkill,
            startLevel,
            kind,
            startedAt,
            "in_progress");
    }

    private sealed record OpenSessionRow(long Id, short StartLevel, string Kind, DateTimeOffset StartedAt, string Status);

    private static async Task<OpenSessionRow?> LoadOpenSessionAsync(
        NpgsqlConnection connection,
        string employeeId,
        string skillId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT id, start_level, kind, started_at, status
            FROM skill_bank.assessment_session
            WHERE employee_id = $1 AND skill_id = $2 AND status = 'in_progress'
            ORDER BY started_at DESC
            LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(skillId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new OpenSessionRow(
            reader.GetInt64(0),
            reader.GetInt16(1),
            reader.GetString(2),
            reader.GetFieldValue<DateTimeOffset>(3),
            reader.GetString(4));
    }

    private static async Task AbandonSessionAsync(
        NpgsqlConnection connection,
        long sessionId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            UPDATE skill_bank.assessment_session
            SET status = 'abandoned', ended_at = now()
            WHERE id = $1 AND status = 'in_progress'
            """,
            connection);
        command.Parameters.AddWithValue(sessionId);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}