using Npgsql;

namespace SkillHorizon.SkillAssessment;

internal static class RoleApprovalPendingGate
{
    public static async Task<bool> HasPendingAsync(
        NpgsqlDataSource dataSource,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await HasPendingAsync(connection, employeeId, cancellationToken).ConfigureAwait(false);
    }

    public static async Task<bool> HasPendingAsync(
        NpgsqlConnection connection,
        string employeeId,
        CancellationToken cancellationToken,
        NpgsqlTransaction? transaction = null)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT 1 FROM job_roles.employee_role_assignment
            WHERE employee_id = $1 AND assignment_type = 'primary' AND decision_status = 'pending_employee'
            LIMIT 1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return scalar is not null;
    }

    public static void Refuse()
    {
        throw new SkillAssessmentException(
            409,
            "role_approval_pending",
            "Approve or decline your manager's role proposal before starting a role assessment.");
    }
}