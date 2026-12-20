using Npgsql;

namespace SkillHorizon.JobRoles;

/// <summary>
/// Keeps manager role-mapping tables aligned when employees build skills in the employee workspace (declared skills).
/// </summary>
public static class SkillProfileBridge
{
    public static Task PromoteManagerTeamAsync(
        NpgsqlConnection connection,
        string managerId,
        CancellationToken cancellationToken,
        NpgsqlTransaction? transaction = null)
    {
        const string teamScope = "m.manager_employee_id = $1 AND m.to_date IS NULL";
        return PromoteScopedAsync(connection, teamScope, cancellationToken, transaction, managerId);
    }

    public static Task PromoteEmployeeAsync(
        NpgsqlConnection connection,
        string employeeId,
        CancellationToken cancellationToken,
        NpgsqlTransaction? transaction = null)
    {
        const string teamScope = "d.employee_id = $1";
        return PromoteScopedAsync(connection, teamScope, cancellationToken, transaction, employeeId);
    }

    private static async Task PromoteScopedAsync(
        NpgsqlConnection connection,
        string declaredScope,
        CancellationToken cancellationToken,
        NpgsqlTransaction? transaction,
        string parameter)
    {
        await using (var command = new NpgsqlCommand(
                         $"""
                         INSERT INTO job_roles.employee_skill (employee_id, skill_id, self_level, status)
                         SELECT d.employee_id, d.skill_id, d.proficiency_rank, 'pending'
                         FROM workforce.person_declared_skill AS d
                         JOIN workforce.person_team_membership AS m
                           ON m.employee_id = d.employee_id AND m.to_date IS NULL
                         WHERE {declaredScope}
                         ON CONFLICT (employee_id, skill_id) DO UPDATE
                         SET self_level = CASE
                                 WHEN job_roles.employee_skill.status = 'pending' THEN EXCLUDED.self_level
                                 ELSE job_roles.employee_skill.self_level
                             END
                         """,
                         connection,
                         transaction))
        {
            command.Parameters.AddWithValue(parameter);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await using (var command = new NpgsqlCommand(
                         $"""
                         INSERT INTO job_roles.skill_profile (employee_id, status, completed_at)
                         SELECT DISTINCT d.employee_id, 'done', now()
                         FROM workforce.person_declared_skill AS d
                         JOIN workforce.person_team_membership AS m
                           ON m.employee_id = d.employee_id AND m.to_date IS NULL
                         WHERE {declaredScope}
                         ON CONFLICT (employee_id) DO UPDATE
                         SET status = 'done',
                             completed_at = COALESCE(job_roles.skill_profile.completed_at, now())
                         WHERE job_roles.skill_profile.status <> 'done'
                         """,
                         connection,
                         transaction))
        {
            command.Parameters.AddWithValue(parameter);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        var profileScope = declaredScope.Replace("d.employee_id", "es.employee_id", StringComparison.Ordinal);
        await using (var command = new NpgsqlCommand(
                         $"""
                         INSERT INTO job_roles.skill_profile (employee_id, status, completed_at)
                         SELECT DISTINCT es.employee_id, 'done', now()
                         FROM job_roles.employee_skill AS es
                         JOIN workforce.person_team_membership AS m
                           ON m.employee_id = es.employee_id AND m.to_date IS NULL
                         WHERE {profileScope}
                         ON CONFLICT (employee_id) DO UPDATE
                         SET status = 'done',
                             completed_at = COALESCE(job_roles.skill_profile.completed_at, now())
                         WHERE job_roles.skill_profile.status <> 'done'
                         """,
                         connection,
                         transaction))
        {
            command.Parameters.AddWithValue(parameter);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}