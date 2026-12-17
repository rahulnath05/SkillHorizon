using Npgsql;

namespace SkillHorizon.JobRoles;

public sealed class PostgresSkillProfileBuild(NpgsqlDataSource dataSource) : ISkillProfileBuild
{
    public async Task<SkillProfileBuildSnapshot> GetAsync(string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        string? status = null;
        var hasRow = false;
        await using (var command = new NpgsqlCommand(
            "SELECT status FROM job_roles.skill_profile WHERE employee_id = $1",
            connection))
        {
            command.Parameters.AddWithValue(employeeId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                hasRow = true;
                status = reader.GetString(0);
            }
        }

        var skillCount = 0;
        await using (var command = new NpgsqlCommand(
            "SELECT count(*)::int FROM job_roles.employee_skill WHERE employee_id = $1",
            connection))
        {
            command.Parameters.AddWithValue(employeeId);
            skillCount = (int)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) ?? 0);
        }

        var normalized = status ?? "not_started";
        var built = string.Equals(normalized, "done", StringComparison.Ordinal) && skillCount > 0;
        return new SkillProfileBuildSnapshot(employeeId, hasRow, normalized, skillCount, built);
    }
}