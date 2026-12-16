using Npgsql;

namespace SkillHorizon.SkillAssessment;

public sealed class PostgresAssessmentSitting(
    NpgsqlDataSource dataSource,
    IEmployeeSkillProgress employeeSkillProgress,
    IRoleSkillTargets roleSkillTargets) : IAssessmentSitting
{
    public async Task<StartedSession> StartInitialAsync(
        string employeeId,
        string skillCode,
        DateOnly asOf,
        string assignmentType,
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
            throw new SkillAssessmentException(409, "cool_down", "A cooldown is active until " + cooldown.ToString("O"));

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
        var startLevel = skillProgress.VerifiedLevel > 0 ? skillProgress.VerifiedLevel : skillProgress.TargetLevel;
        startLevel = Math.Clamp(startLevel, 1, 5);

        await using var insert = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.assessment_session (
                employee_id, skill_id, assignment_id, kind, start_level, status)
            VALUES ($1, $2, $3, 'initial', $4, 'in_progress')
            RETURNING id, started_at
            """,
            connection);
        insert.Parameters.AddWithValue(employeeId);
        insert.Parameters.AddWithValue(normalizedSkill);
        insert.Parameters.AddWithValue(assignment.AssignmentId);
        insert.Parameters.AddWithValue((short)startLevel);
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
            "initial",
            startedAt,
            "in_progress");
    }
}