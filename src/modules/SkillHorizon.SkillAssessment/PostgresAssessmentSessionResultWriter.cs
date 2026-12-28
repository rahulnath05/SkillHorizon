using Npgsql;
using SkillHorizon.JobRoles;

namespace SkillHorizon.SkillAssessment;

public sealed class PostgresAssessmentSessionResultWriter(IRoleAssignmentSkillProgress roleAssignmentSkillProgress)
    : IAssessmentSessionResultWriter
{
    public async Task<AssessmentResultNotice?> WriteCompletedSessionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        string employeeId,
        CancellationToken cancellationToken)
    {
        var session = await LoadCompletedSessionAsync(connection, transaction, sessionId, employeeId, cancellationToken)
            .ConfigureAwait(false);
        if (session is null)
            return null;

        var skillUuid = await LoadSkillUuidAsync(connection, transaction, session.SkillCode, cancellationToken)
            .ConfigureAwait(false);
        var progress = await LoadProgressRowAsync(connection, transaction, employeeId, session.SkillCode, cancellationToken)
            .ConfigureAwait(false);
        var targetLevel = progress?.TargetLevel ?? session.StartLevel;
        var missedSubTopics = await LoadMissedSubTopicsAsync(connection, transaction, sessionId, cancellationToken)
            .ConfigureAwait(false);
        var failedAtTarget = await FailedAtLevelAsync(connection, transaction, sessionId, targetLevel, cancellationToken)
            .ConfigureAwait(false);
        var retakeFailed = string.Equals(session.Kind, "retake", StringComparison.Ordinal)
            && await AnyFailedAttemptAsync(connection, transaction, sessionId, cancellationToken).ConfigureAwait(false);
        var retakePassed = string.Equals(session.Kind, "retake", StringComparison.Ordinal)
            && await LastAttemptPassedAsync(connection, transaction, sessionId, cancellationToken).ConfigureAwait(false);

        var assessedOn = DateOnly.FromDateTime(DateTime.UtcNow);
        await InsertPersonSkillLevelAsync(
            connection,
            transaction,
            employeeId,
            skillUuid,
            session.VerifiedLevel,
            assessedOn,
            cancellationToken).ConfigureAwait(false);

        DateTimeOffset? cooldown = null;

        var (status, gap) = ComputeStatus(
            assessable: true,
            targetLevel,
            session.VerifiedLevel,
            hasAssessmentHistory: true);

        await UpsertProgressAsync(
            connection,
            transaction,
            sessionId,
            employeeId,
            session,
            targetLevel,
            gap,
            status,
            missedSubTopics,
            cooldown,
            cancellationToken).ConfigureAwait(false);

        var failedAttempt = session.VerifiedLevel < targetLevel || retakeFailed;
        await roleAssignmentSkillProgress.ApplyAssessmentOutcomeAsync(
            connection,
            transaction,
            employeeId,
            session.AssignmentId,
            session.SkillCode,
            targetLevel,
            session.VerifiedLevel,
            missedSubTopics,
            failedAttempt,
            nowUtc: DateTimeOffset.UtcNow,
            cancellationToken).ConfigureAwait(false);

        bool? noticePassed = string.Equals(session.Kind, "retake", StringComparison.Ordinal) ? retakePassed : null;
        return await InsertResultNoticeAsync(
            connection,
            transaction,
            sessionId,
            employeeId,
            session,
            missedSubTopics,
            noticePassed,
            cancellationToken).ConfigureAwait(false);
    }

    private sealed record CompletedSessionRow(
        string SkillCode,
        Guid? AssignmentId,
        string Kind,
        Guid? LearningPathStepId,
        short StartLevel,
        short VerifiedLevel,
        bool IsCore,
        string? ChoiceGroupLabel);

    private sealed record ProgressRow(int TargetLevel, DateTimeOffset? CooldownUntil);

    private static async Task<CompletedSessionRow?> LoadCompletedSessionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT s.skill_id, s.assignment_id, s.kind, s.learning_path_step_id,
                   s.start_level, s.verified_level,
                   COALESCE(p.is_core, true), p.choice_group_label
            FROM skill_bank.assessment_session s
            LEFT JOIN skill_bank.employee_skill_progress p
              ON p.employee_id = s.employee_id AND p.skill_id = s.skill_id
            WHERE s.id = $1 AND s.employee_id = $2 AND s.status = 'completed' AND s.verified_level IS NOT NULL
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(sessionId);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new CompletedSessionRow(
            reader.GetString(0),
            reader.IsDBNull(1) ? null : reader.GetGuid(1),
            reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetGuid(3),
            reader.GetInt16(4),
            reader.GetInt16(5),
            reader.GetBoolean(6),
            reader.IsDBNull(7) ? null : reader.GetString(7));
    }

    private static async Task<Guid> LoadSkillUuidAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string skillCode,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT skill_id FROM skill_language.skill WHERE public_code = $1",
            connection,
            transaction);
        command.Parameters.AddWithValue(skillCode);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (value is Guid id)
            return id;
        throw new SkillAssessmentException(500, "skill_missing", "Skill metadata is missing.");
    }

    private static async Task<ProgressRow?> LoadProgressRowAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        string skillCode,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT target_level, cooldown_until
            FROM skill_bank.employee_skill_progress
            WHERE employee_id = $1 AND skill_id = $2
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(skillCode);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new ProgressRow(
            reader.GetInt16(0),
            reader.IsDBNull(1) ? null : reader.GetFieldValue<DateTimeOffset>(1));
    }

    private static async Task<string[]> LoadMissedSubTopicsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT DISTINCT q.sub_topic_id
            FROM skill_bank.question_exposure e
            JOIN skill_bank.assessment_attempt a ON a.id = e.attempt_id
            JOIN skill_bank.question q ON q.id = e.question_id
            WHERE a.session_id = $1
              AND e.is_scored
              AND COALESCE(e.score, 0) < 1
            ORDER BY q.sub_topic_id
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(sessionId);
        var list = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            list.Add(reader.GetString(0));
        return list.ToArray();
    }

    private static async Task<bool> AnyFailedAttemptAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT EXISTS (
              SELECT 1 FROM skill_bank.assessment_attempt
              WHERE session_id = $1 AND outcome = 'failed')
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(sessionId);
        return (bool)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
    }

    private static async Task<bool> LastAttemptPassedAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT outcome
            FROM skill_bank.assessment_attempt
            WHERE session_id = $1 AND outcome IN ('passed', 'failed')
            ORDER BY submitted_at DESC NULLS LAST, id DESC
            LIMIT 1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(sessionId);
        var outcome = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
        return string.Equals(outcome, "passed", StringComparison.Ordinal);
    }

    private static async Task<AssessmentResultNotice> InsertResultNoticeAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        string employeeId,
        CompletedSessionRow session,
        string[] missedSubTopics,
        bool? passed,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.assessment_result_notice (
                employee_id, skill_id, session_id, learning_path_step_id,
                verified_level, passed, missed_sub_topic_ids)
            VALUES ($1, $2, $3, $4, $5, $6, $7)
            RETURNING id, created_at
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(session.SkillCode);
        command.Parameters.AddWithValue(sessionId);
        command.Parameters.AddWithValue(session.LearningPathStepId is Guid step ? step : DBNull.Value);
        command.Parameters.AddWithValue(session.VerifiedLevel);
        command.Parameters.AddWithValue(passed.HasValue ? passed.Value : DBNull.Value);
        command.Parameters.AddWithValue(missedSubTopics);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new SkillAssessmentException(500, "notice_failed", "The result notice could not be saved.");
        return new AssessmentResultNotice(
            reader.GetInt64(0),
            employeeId,
            session.SkillCode,
            sessionId,
            session.LearningPathStepId,
            session.VerifiedLevel,
            passed,
            missedSubTopics,
            reader.GetFieldValue<DateTimeOffset>(1));
    }

    private static async Task<bool> FailedAtLevelAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        int targetLevel,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT EXISTS (
              SELECT 1 FROM skill_bank.assessment_attempt
              WHERE session_id = $1 AND level_tested = $2 AND outcome = 'failed')
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(sessionId);
        command.Parameters.AddWithValue((short)targetLevel);
        return (bool)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
    }

    private static async Task InsertPersonSkillLevelAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        Guid skillUuid,
        int verifiedLevel,
        DateOnly assessedOn,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO job_roles.person_skill_level (
                person_skill_level_id, employee_id, skill_id, current_level, source, assessed_on)
            VALUES ($1, $2, $3, $4, 'assessment', $5)
            ON CONFLICT ON CONSTRAINT person_skill_level_once
            DO UPDATE SET current_level = EXCLUDED.current_level, created_at = now()
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(Guid.NewGuid());
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(skillUuid);
        command.Parameters.AddWithValue((short)verifiedLevel);
        command.Parameters.AddWithValue(assessedOn);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task UpsertProgressAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        string employeeId,
        CompletedSessionRow session,
        int targetLevel,
        int gap,
        string status,
        string[] missedSubTopics,
        DateTimeOffset? cooldownUntil,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.employee_skill_progress (
                employee_id, skill_id, assignment_id, target_level, verified_level, gap,
                is_core, choice_group_label, status, missed_sub_topic_ids,
                last_session_id, last_assessed_at, cooldown_until, updated_at)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14)
            ON CONFLICT (employee_id, skill_id) DO UPDATE SET
                assignment_id = EXCLUDED.assignment_id,
                target_level = EXCLUDED.target_level,
                verified_level = EXCLUDED.verified_level,
                gap = EXCLUDED.gap,
                is_core = EXCLUDED.is_core,
                choice_group_label = EXCLUDED.choice_group_label,
                status = EXCLUDED.status,
                missed_sub_topic_ids = EXCLUDED.missed_sub_topic_ids,
                last_session_id = EXCLUDED.last_session_id,
                last_assessed_at = EXCLUDED.last_assessed_at,
                cooldown_until = EXCLUDED.cooldown_until,
                updated_at = EXCLUDED.updated_at
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(session.SkillCode);
        command.Parameters.AddWithValue(session.AssignmentId is Guid assignment ? assignment : DBNull.Value);
        command.Parameters.AddWithValue((short)targetLevel);
        command.Parameters.AddWithValue(session.VerifiedLevel);
        command.Parameters.AddWithValue(gap);
        command.Parameters.AddWithValue(session.IsCore);
        command.Parameters.AddWithValue(session.ChoiceGroupLabel is null ? DBNull.Value : session.ChoiceGroupLabel);
        command.Parameters.AddWithValue(status);
        command.Parameters.AddWithValue(missedSubTopics);
        command.Parameters.AddWithValue(sessionId);
        command.Parameters.AddWithValue(now);
        command.Parameters.AddWithValue(cooldownUntil is DateTimeOffset cooldown ? cooldown : DBNull.Value);
        command.Parameters.AddWithValue(now);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static (string Status, int Gap) ComputeStatus(bool assessable, int target, int verified, bool hasAssessmentHistory)
    {
        if (!assessable)
            return (ProgressStatus.NotAssessable, 0);
        if (verified >= target)
            return (ProgressStatus.AtTarget, 0);
        if (!hasAssessmentHistory && verified == 0)
            return (ProgressStatus.NotTested, Math.Max(0, target - verified));
        return (ProgressStatus.Gap, Math.Max(0, target - verified));
    }
}