using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace SkillHorizon.JobRoles;

public sealed class PostgresRoleAssignmentSkillProgress(NpgsqlDataSource dataSource) : IRoleAssignmentSkillProgress
{
    public async Task SyncForAssignmentAsync(
        string employeeId,
        Guid assignmentId,
        IReadOnlyList<ResolvedRoleSkillTarget> skills,
        int windowDays,
        CancellationToken cancellationToken)
    {
        if (skills.Count == 0)
            return;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var total = skills.Count;
        for (var index = 0; index < skills.Count; index++)
        {
            var skill = skills[index];
            var latestStartDay = TimelineService.ComputeLatestStartDay(index, total, windowDays);
            await using var upsert = new NpgsqlCommand(
                """
                INSERT INTO job_roles.role_assignment_skill_progress (
                    assignment_id, skill_id, skill_code, sort_order, status, latest_start_day, updated_at)
                SELECT $1, s.skill_id, s.public_code, $3, 'not_started', $4, now()
                FROM skill_language.skill s
                WHERE s.public_code = $2
                ON CONFLICT (assignment_id, skill_id) DO UPDATE SET
                    skill_code = EXCLUDED.skill_code,
                    sort_order = EXCLUDED.sort_order,
                    latest_start_day = COALESCE(
                        job_roles.role_assignment_skill_progress.latest_start_day,
                        EXCLUDED.latest_start_day),
                    updated_at = now()
                """,
                connection,
                transaction);
            upsert.Parameters.AddWithValue(assignmentId);
            upsert.Parameters.AddWithValue(skill.SkillCode);
            upsert.Parameters.AddWithValue(index);
            upsert.Parameters.AddWithValue(latestStartDay);
            await upsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task MarkAssessmentStartedAsync(
        string employeeId,
        Guid assignmentId,
        string skillPublicCode,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            UPDATE job_roles.role_assignment_skill_progress p
            SET status = CASE
                    WHEN p.status IN ('not_started', 'benchmark_learning') THEN 'assessment_pending'
                    ELSE p.status
                END,
                started_at = COALESCE(p.started_at, $4),
                updated_at = now()
            FROM job_roles.employee_role_assignment a
            WHERE p.assignment_id = a.assignment_id
              AND a.assignment_id = $1
              AND a.employee_id = $2
              AND p.skill_code = $3
              AND p.status <> 'cleared'
            """,
            connection);
        command.Parameters.AddWithValue(assignmentId);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(skillPublicCode);
        command.Parameters.AddWithValue(nowUtc);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task ApplyAssessmentOutcomeAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        Guid? assignmentId,
        string skillPublicCode,
        int targetLevel,
        int verifiedLevel,
        string[] missedSubTopics,
        bool failedAttempt,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        if (assignmentId is not Guid assignment || assignment == Guid.Empty)
            return;

        var dayCount = await LoadDayCountAsync(connection, transaction, assignment, nowUtc, cancellationToken)
            .ConfigureAwait(false);
        var windowDays = await LoadWindowDaysAsync(connection, transaction, assignment, cancellationToken)
            .ConfigureAwait(false);
        var openRemaining = await CountOpenSkillsAsync(connection, transaction, assignment, skillPublicCode, cancellationToken)
            .ConfigureAwait(false);

        if (!failedAttempt && verifiedLevel >= targetLevel)
        {
            await using var cleared = new NpgsqlCommand(
                """
                UPDATE job_roles.role_assignment_skill_progress p
                SET status = 'cleared',
                    cleared_at = $4,
                    soft_retake_start_day = NULL,
                    missed_sub_topics = '[]'::jsonb,
                    updated_at = now()
                FROM job_roles.employee_role_assignment a
                WHERE p.assignment_id = a.assignment_id
                  AND a.assignment_id = $1
                  AND a.employee_id = $2
                  AND p.skill_code = $3
                """,
                connection,
                transaction);
            cleared.Parameters.AddWithValue(assignment);
            cleared.Parameters.AddWithValue(employeeId);
            cleared.Parameters.AddWithValue(skillPublicCode);
            cleared.Parameters.AddWithValue(nowUtc);
            await cleared.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            return;
        }

        var softDay = RoleReadinessSoftRetake.ComputeSoftStartDay(dayCount, windowDays, openRemaining);
        await using var failed = new NpgsqlCommand(
            """
            UPDATE job_roles.role_assignment_skill_progress p
            SET status = 'retake_pending',
                last_failed_at = $4,
                soft_retake_start_day = $5,
                missed_sub_topics = $6,
                started_at = COALESCE(p.started_at, $4),
                updated_at = now()
            FROM job_roles.employee_role_assignment a
            WHERE p.assignment_id = a.assignment_id
              AND a.assignment_id = $1
              AND a.employee_id = $2
              AND p.skill_code = $3
            """,
            connection,
            transaction);
        failed.Parameters.AddWithValue(assignment);
        failed.Parameters.AddWithValue(employeeId);
        failed.Parameters.AddWithValue(skillPublicCode);
        failed.Parameters.AddWithValue(nowUtc);
        failed.Parameters.AddWithValue(softDay);
        failed.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Jsonb, Value = JsonSerializer.Serialize(missedSubTopics) });
        await failed.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<int> LoadDayCountAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid assignmentId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT assigned_at FROM job_roles.employee_role_assignment WHERE assignment_id = $1",
            connection,
            transaction);
        command.Parameters.AddWithValue(assignmentId);
        var assignedAt = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (assignedAt is DateTimeOffset at)
            return TimelineService.ElapsedWholeDays(at, nowUtc);
        return 0;
    }

    private static async Task<int> LoadWindowDaysAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid assignmentId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT v.readiness_window_days
            FROM job_roles.employee_role_assignment a
            JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
            WHERE a.assignment_id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(assignmentId);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is int days && days > 0 ? days : TimelineService.DefaultWindowDays;
    }

    private static async Task<int> CountOpenSkillsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid assignmentId,
        string excludingSkillCode,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT count(*)::int
            FROM job_roles.role_assignment_skill_progress
            WHERE assignment_id = $1
              AND status <> 'cleared'
              AND skill_code <> $2
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(assignmentId);
        command.Parameters.AddWithValue(excludingSkillCode);
        return (int)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
    }
}