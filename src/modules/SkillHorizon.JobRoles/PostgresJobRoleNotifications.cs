using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace SkillHorizon.JobRoles;

public interface IJobRoleNotifications
{
    Task<Guid> InsertAsync(JobRoleNotificationWrite write, CancellationToken cancellationToken);

    Task MarkReadAsync(string recipientId, Guid notificationId, CancellationToken cancellationToken);
}

public sealed record JobRoleNotificationWrite(
    string RecipientId,
    string NotificationType,
    string Message,
    Guid? LinkedAssignmentId = null,
    IReadOnlyDictionary<string, object?>? Payload = null);

public sealed class PostgresJobRoleNotifications(NpgsqlDataSource dataSource) : IJobRoleNotifications
{
    public async Task<Guid> InsertAsync(JobRoleNotificationWrite write, CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO job_roles.notification (
                notification_id, recipient_id, notification_type, message, linked_assignment_id, payload)
            VALUES ($1, $2, $3, $4, $5, $6)
            """,
            connection);
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue(write.RecipientId);
        command.Parameters.AddWithValue(write.NotificationType);
        command.Parameters.AddWithValue(write.Message);
        command.Parameters.AddWithValue((object?)write.LinkedAssignmentId ?? DBNull.Value);
        if (write.Payload is null || write.Payload.Count == 0)
            command.Parameters.AddWithValue(DBNull.Value);
        else
        {
            command.Parameters.Add(new NpgsqlParameter
            {
                NpgsqlDbType = NpgsqlDbType.Jsonb,
                Value = JsonSerializer.Serialize(write.Payload),
            });
        }
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return id;
    }

    public async Task MarkReadAsync(string recipientId, Guid notificationId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            "UPDATE job_roles.notification SET read_at = now() WHERE notification_id = $1 AND recipient_id = $2",
            connection);
        command.Parameters.AddWithValue(notificationId);
        command.Parameters.AddWithValue(recipientId);
        var updated = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        if (updated == 0)
            throw new JobRoleException(404, "not_found", "That notification was not found.");
    }
}