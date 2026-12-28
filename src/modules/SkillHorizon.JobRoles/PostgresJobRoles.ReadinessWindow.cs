using Npgsql;

namespace SkillHorizon.JobRoles;

public sealed partial class PostgresJobRoles
{
    public async Task<int> SetVariantReadinessWindowAsync(Guid variantId, int readinessWindowDays, string actor, CancellationToken cancellationToken)
    {
        var days = RoleReadinessWindow.Normalize(readinessWindowDays);
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var exists = await ScalarAsync(
            connection,
            transaction,
            "SELECT 1 FROM job_roles.role_variant WHERE variant_id = $1",
            cancellationToken,
            variantId) as int?;
        if (exists is null)
            throw new JobRoleException(404, "not_found", "That role variant was not found.");
        await ExecuteAsync(
            connection,
            transaction,
            "UPDATE job_roles.role_variant SET readiness_window_days = $2 WHERE variant_id = $1",
            cancellationToken,
            variantId,
            days).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return days;
    }

    private async Task ApplyReadinessWindowIfRequestedAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid variantId,
        int? readinessWindowDays,
        CancellationToken cancellationToken)
    {
        if (readinessWindowDays is not int requested)
            return;
        var days = RoleReadinessWindow.Normalize(requested);
        await ExecuteAsync(
            connection,
            transaction,
            "UPDATE job_roles.role_variant SET readiness_window_days = $2 WHERE variant_id = $1",
            cancellationToken,
            variantId,
            days).ConfigureAwait(false);
    }
}