using Npgsql;

namespace SkillHorizon.JobRoles;

public static class SkillProfileReadiness
{
    public static async Task<bool> HasCompleteProfileAsync(
        NpgsqlConnection connection,
        string employeeId,
        CancellationToken cancellationToken,
        NpgsqlTransaction? transaction = null)
    {
        await SkillProfileBridge.PromoteEmployeeAsync(connection, employeeId, cancellationToken, transaction).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT sp.status = 'done' AND EXISTS (
                SELECT 1 FROM job_roles.employee_skill es WHERE es.employee_id = sp.employee_id)
            FROM job_roles.skill_profile sp
            WHERE sp.employee_id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return result is bool complete && complete;
    }

    public static async Task<SkillProfileSnapshot> ReadAsync(
        NpgsqlConnection connection,
        string employeeId,
        CancellationToken cancellationToken,
        NpgsqlTransaction? transaction = null)
    {
        await SkillProfileBridge.PromoteEmployeeAsync(connection, employeeId, cancellationToken, transaction).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT sp.status,
                   sp.status = 'done' AND EXISTS (
                       SELECT 1 FROM job_roles.employee_skill es WHERE es.employee_id = sp.employee_id),
                   COALESCE(sp.reminder_count, 0),
                   sp.last_reminded_at
            FROM job_roles.skill_profile sp
            WHERE sp.employee_id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return new SkillProfileSnapshot("not_started", false, 0, null);

        return new SkillProfileSnapshot(
            reader.GetString(0),
            reader.GetBoolean(1),
            reader.GetInt32(2),
            reader.IsDBNull(3) ? null : ReadTimestamp(reader, 3));
    }

    private static DateTimeOffset ReadTimestamp(NpgsqlDataReader reader, int ordinal)
    {
        var value = reader.GetFieldValue<DateTime>(ordinal);
        return new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc));
    }
}

public sealed record SkillProfileSnapshot(string Status, bool HasCompleteProfile, int ReminderCount, DateTimeOffset? LastRemindedAt);