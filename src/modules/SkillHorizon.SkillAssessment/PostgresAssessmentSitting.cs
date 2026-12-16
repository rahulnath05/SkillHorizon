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
        await using var open = new NpgsqlCommand(
            """
            SELECT id FROM skill_bank.assessment_session
            WHERE employee_id = $1 AND skill_id = $2 AND status = 'in_progress'
            LIMIT 1
            """,
            connection);
        open.Parameters.AddWithValue(employeeId);
        open.Parameters.AddWithValue(normalizedSkill);
        var openId = await open.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (openId is long existing)
            throw new SkillAssessmentException(409, "session_open", "A sitting is already open (session " + existing + ").");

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
}