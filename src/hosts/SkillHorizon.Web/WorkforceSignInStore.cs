using Npgsql;

namespace SkillHorizon.Web;

public sealed class WorkforceSignInStore(NpgsqlDataSource dataSource)
{
    public async Task<WorkforceSignInPerson?> FindActiveByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var normalized = email.Trim().ToLowerInvariant();
        if (normalized.Length == 0)
            return null;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT employee_id, display_name, legal_entity_id
            FROM workforce.person
            WHERE lower(btrim(email)) = $1
              AND employment_status = 'active'
            """,
            connection);
        command.Parameters.AddWithValue(normalized);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;

        return new WorkforceSignInPerson(reader.GetString(0), reader.GetString(1), reader.GetString(2));
    }
}

public sealed record WorkforceSignInPerson(string EmployeeId, string DisplayName, string LegalEntityId);