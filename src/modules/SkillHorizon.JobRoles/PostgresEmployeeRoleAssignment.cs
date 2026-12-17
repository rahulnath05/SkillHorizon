using Npgsql;

namespace SkillHorizon.JobRoles;

public sealed class PostgresEmployeeRoleAssignment(NpgsqlDataSource dataSource) : IEmployeeRoleAssignment
{
    public async Task<EmployeeRoleAssignmentPending?> GetPendingAsync(string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT a.assignment_id, f.name, lv.level_code, tr.name,
                   COALESCE(a.manager_comment, ''), a.proposed_at,
                   a.supersedes_assignment_id IS NOT NULL
            FROM job_roles.employee_role_assignment a
            JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            JOIN job_roles.role_level lv ON lv.role_level_id = a.role_level_id
            LEFT JOIN job_roles.role_track tr ON tr.role_track_id = a.track_id
            WHERE a.employee_id = $1
              AND a.assignment_type = 'primary'
              AND a.effective_to IS NULL
              AND a.workflow_status = 'pending_employee'
            ORDER BY a.proposed_at DESC
            LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new EmployeeRoleAssignmentPending(
            reader.GetGuid(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetString(3),
            reader.GetString(4),
            reader.GetFieldValue<DateTimeOffset>(5),
            reader.GetBoolean(6));
    }

    public async Task ApproveAsync(string employeeId, Guid assignmentId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var updated = await ExecuteAsync(
            connection,
            null,
            """
            UPDATE job_roles.employee_role_assignment
            SET workflow_status = 'approved', decided_at = now()
            WHERE assignment_id = $1
              AND employee_id = $2
              AND assignment_type = 'primary'
              AND effective_to IS NULL
              AND workflow_status = 'pending_employee'
            """,
            cancellationToken,
            assignmentId,
            employeeId).ConfigureAwait(false);
        if (updated == 0)
            throw new JobRoleException(404, "not_found", "That role assignment is not waiting for your decision.");
    }

    public async Task RejectAsync(string employeeId, Guid assignmentId, string rejectionReason, CancellationToken cancellationToken)
    {
        var reason = (rejectionReason ?? "").Trim();
        if (reason.Length == 0)
            throw new JobRoleException(400, "bad_request", "A reason is required when you reject a role.");

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        string? managerId = null;
        string? roleLabel = null;
        await using (var load = new NpgsqlCommand(
            """
            SELECT a.assigned_by, f.name || ' ' || lv.level_code
            FROM job_roles.employee_role_assignment a
            JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            JOIN job_roles.role_level lv ON lv.role_level_id = a.role_level_id
            WHERE a.assignment_id = $1 AND a.employee_id = $2 AND a.workflow_status = 'pending_employee' AND a.effective_to IS NULL
            """,
            connection,
            transaction))
        {
            load.Parameters.AddWithValue(assignmentId);
            load.Parameters.AddWithValue(employeeId);
            await using var reader = await load.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw new JobRoleException(404, "not_found", "That role assignment is not waiting for your decision.");
            managerId = reader.GetString(0);
            roleLabel = reader.GetString(1);
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await ExecuteAsync(
            connection,
            transaction,
            """
            UPDATE job_roles.employee_role_assignment
            SET workflow_status = 'rejected',
                rejection_reason = $3,
                decided_at = now(),
                effective_to = CASE WHEN effective_from >= $4 THEN effective_from + 1 ELSE $4 END,
                end_reason = 'changed'
            WHERE assignment_id = $1 AND employee_id = $2
            """,
            cancellationToken,
            assignmentId,
            employeeId,
            reason,
            today).ConfigureAwait(false);

        if (managerId is not null)
        {
            var message = $"Your report rejected {roleLabel}: {reason}";
            await ExecuteAsync(
                connection,
                transaction,
                """
                INSERT INTO job_roles.notification (
                    notification_id, recipient_id, notification_type, message, linked_assignment_id, payload)
                VALUES ($1, $2, $3, $4, $5, $6::jsonb)
                """,
                cancellationToken,
                Guid.NewGuid(),
                managerId,
                JobRoleNotificationTypes.RoleRejected,
                message,
                assignmentId,
                $"{{\"employeeId\":\"{employeeId}\",\"reason\":{System.Text.Json.JsonSerializer.Serialize(reason)}}}").ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<int> ExecuteAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        string sql,
        CancellationToken cancellationToken,
        params object[] values)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        for (var i = 0; i < values.Length; i++)
            command.Parameters.AddWithValue(values[i]);
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}