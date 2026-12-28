using Npgsql;
using NpgsqlTypes;
using SkillHorizon.JobRoles;

namespace SkillHorizon.SkillAssessment;

public sealed class PostgresEmployeeSkillProgress(
    NpgsqlDataSource dataSource,
    IRoleSkillTargets roleSkillTargets,
    IRoleAssignmentSkillProgress roleAssignmentSkillProgress) : IEmployeeSkillProgress
{
    public async Task<IReadOnlyList<EmployeeSkillProgressRow>> SyncFromCurrentRoleAsync(
        string employeeId,
        DateOnly asOf,
        string assignmentType,
        CancellationToken cancellationToken)
    {
        var assignment = await roleSkillTargets.ListForEmployeeAsync(employeeId, asOf, assignmentType, cancellationToken)
            .ConfigureAwait(false);
        if (assignment.Skills.Count == 0)
            return [];

        var codes = assignment.Skills.Select(skill => skill.SkillCode).ToArray();
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var assessable = await SkillBankAssessability
            .LoadAssessableSkillCodesAsync(connection, transaction, codes, cancellationToken)
            .ConfigureAwait(false);
        var verifiedByCode = await LoadVerifiedLevelsAsync(connection, transaction, employeeId, cancellationToken).ConfigureAwait(false);
        var assessedOnByCode = await LoadVerifiedAssessedOnAsync(connection, transaction, employeeId, cancellationToken).ConfigureAwait(false);
        var assessedSkills = await LoadAssessedSkillCodesAsync(connection, transaction, employeeId, cancellationToken).ConfigureAwait(false);
        var existing = await LoadExistingProgressAsync(connection, transaction, employeeId, cancellationToken).ConfigureAwait(false);

        await using (var prune = new NpgsqlCommand(
            """
            DELETE FROM skill_bank.employee_skill_progress
            WHERE employee_id = $1
              AND assignment_id IS NOT NULL
              AND NOT (skill_id = ANY($2))
            """,
            connection,
            transaction))
        {
            prune.Parameters.AddWithValue(employeeId);
            prune.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Array | NpgsqlDbType.Text, Value = codes });
            await prune.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        var rows = new List<EmployeeSkillProgressRow>(assignment.Skills.Count);
        foreach (var skill in assignment.Skills)
        {
            existing.TryGetValue(skill.SkillCode, out var prior);
            var bankAssessable = assessable.Contains(skill.SkillCode);
            var verified = verifiedByCode.GetValueOrDefault(skill.SkillCode);
            if (prior is not null && !assessedSkills.Contains(skill.SkillCode))
                verified = prior.VerifiedLevel;

            var (status, gap) = ComputeStatus(bankAssessable, skill.TargetLevel, verified, assessedSkills.Contains(skill.SkillCode));

            await using var upsert = new NpgsqlCommand(
                """
                INSERT INTO skill_bank.employee_skill_progress (
                    employee_id, skill_id, assignment_id, target_level, verified_level, gap,
                    is_core, choice_group_label, status, missed_sub_topic_ids,
                    last_session_id, last_assessed_at, cooldown_until, updated_at)
                VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, now())
                ON CONFLICT (employee_id, skill_id) DO UPDATE SET
                    assignment_id = EXCLUDED.assignment_id,
                    target_level = EXCLUDED.target_level,
                    verified_level = EXCLUDED.verified_level,
                    gap = EXCLUDED.gap,
                    is_core = EXCLUDED.is_core,
                    choice_group_label = EXCLUDED.choice_group_label,
                    status = EXCLUDED.status,
                    missed_sub_topic_ids = skill_bank.employee_skill_progress.missed_sub_topic_ids,
                    last_session_id = skill_bank.employee_skill_progress.last_session_id,
                    last_assessed_at = COALESCE(
                        skill_bank.employee_skill_progress.last_assessed_at,
                        EXCLUDED.last_assessed_at),
                    cooldown_until = skill_bank.employee_skill_progress.cooldown_until,
                    updated_at = now()
                """,
                connection,
                transaction);
            upsert.Parameters.AddWithValue(employeeId);
            upsert.Parameters.AddWithValue(skill.SkillCode);
            upsert.Parameters.AddWithValue(assignment.AssignmentId);
            upsert.Parameters.AddWithValue(skill.TargetLevel);
            upsert.Parameters.AddWithValue(verified);
            upsert.Parameters.AddWithValue(gap);
            upsert.Parameters.AddWithValue(skill.IsCore);
            upsert.Parameters.AddWithValue(skill.ChoiceGroupLabel is null ? DBNull.Value : skill.ChoiceGroupLabel);
            upsert.Parameters.AddWithValue(status);
            upsert.Parameters.AddWithValue(prior?.MissedSubTopicIds ?? Array.Empty<string>());
            upsert.Parameters.AddWithValue(prior?.LastSessionId is long sessionId ? sessionId : DBNull.Value);
            var lastAssessed = prior?.LastAssessedAt;
            if (lastAssessed is null
                && assessedSkills.Contains(skill.SkillCode)
                && assessedOnByCode.TryGetValue(skill.SkillCode, out var assessedOn))
            {
                lastAssessed = new DateTimeOffset(assessedOn.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            }

            upsert.Parameters.AddWithValue(lastAssessed is DateTimeOffset assessedAt ? assessedAt : DBNull.Value);
            upsert.Parameters.AddWithValue(prior?.CooldownUntil is DateTimeOffset cooldown ? cooldown : DBNull.Value);
            await upsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

            rows.Add(new EmployeeSkillProgressRow(
                skill.SkillCode,
                skill.Name,
                skill.TargetLevel,
                verified,
                gap,
                skill.IsCore,
                skill.ChoiceGroupLabel,
                status,
                prior?.CooldownUntil,
                lastAssessed,
                prior?.LastSessionId));
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        var resolved = assignment.Skills
            .Select(skill => new ResolvedRoleSkillTarget(
                skill.SkillCode,
                skill.Name,
                skill.TargetLevel,
                skill.IsCore,
                skill.ChoiceGroupLabel,
                false))
            .ToList();
        var windowDays = await LoadReadinessWindowDaysAsync(assignment.AssignmentId, cancellationToken).ConfigureAwait(false);
        await roleAssignmentSkillProgress
            .SyncForAssignmentAsync(employeeId, assignment.AssignmentId, resolved, windowDays, cancellationToken)
            .ConfigureAwait(false);

        return rows.OrderBy(row => row.SkillCode, StringComparer.Ordinal).ToList();
    }

    private async Task<int> LoadReadinessWindowDaysAsync(Guid assignmentId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT v.readiness_window_days
            FROM job_roles.employee_role_assignment a
            JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
            WHERE a.assignment_id = $1
            """,
            connection);
        command.Parameters.AddWithValue(assignmentId);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is int days && days > 0 ? days : TimelineService.DefaultWindowDays;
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

    private static async Task<Dictionary<string, int>> LoadVerifiedLevelsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT DISTINCT ON (s.public_code) s.public_code, p.current_level
            FROM job_roles.person_skill_level p
            JOIN skill_language.skill s ON s.skill_id = p.skill_id
            WHERE p.employee_id = $1 AND p.source = 'assessment'
            ORDER BY s.public_code, p.assessed_on DESC, p.created_at DESC
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            map[reader.GetString(0)] = reader.GetInt16(1);
        return map;
    }

    private static async Task<Dictionary<string, DateOnly>> LoadVerifiedAssessedOnAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT DISTINCT ON (s.public_code) s.public_code, p.assessed_on
            FROM job_roles.person_skill_level p
            JOIN skill_language.skill s ON s.skill_id = p.skill_id
            WHERE p.employee_id = $1 AND p.source = 'assessment'
            ORDER BY s.public_code, p.assessed_on DESC, p.created_at DESC
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        var map = new Dictionary<string, DateOnly>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            map[reader.GetString(0)] = reader.GetFieldValue<DateOnly>(1);
        return map;
    }

    private static async Task<HashSet<string>> LoadAssessedSkillCodesAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT DISTINCT s.public_code
            FROM job_roles.person_skill_level p
            JOIN skill_language.skill s ON s.skill_id = p.skill_id
            WHERE p.employee_id = $1 AND p.source = 'assessment'
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        var set = new HashSet<string>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            set.Add(reader.GetString(0));
        return set;
    }

    private static async Task<Dictionary<string, ExistingProgress>> LoadExistingProgressAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT skill_id, verified_level, cooldown_until, last_assessed_at, last_session_id, missed_sub_topic_ids
            FROM skill_bank.employee_skill_progress
            WHERE employee_id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        var map = new Dictionary<string, ExistingProgress>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            map[reader.GetString(0)] = new ExistingProgress(
                reader.GetInt16(1),
                reader.IsDBNull(2) ? null : reader.GetFieldValue<DateTimeOffset>(2),
                reader.IsDBNull(3) ? null : reader.GetFieldValue<DateTimeOffset>(3),
                reader.IsDBNull(4) ? null : reader.GetInt64(4),
                reader.GetFieldValue<string[]>(5));
        }

        return map;
    }

    private sealed record ExistingProgress(
        int VerifiedLevel,
        DateTimeOffset? CooldownUntil,
        DateTimeOffset? LastAssessedAt,
        long? LastSessionId,
        string[] MissedSubTopicIds);
}