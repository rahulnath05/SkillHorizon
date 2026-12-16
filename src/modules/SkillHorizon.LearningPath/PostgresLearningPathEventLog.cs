using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLearningPathEventLog(NpgsqlDataSource dataSource) : ILearningPathEventLog
{
    public Task AppendAsync(LearningPathEventWrite write, CancellationToken cancellationToken) =>
        AppendCoreAsync(null, null, write, cancellationToken);

    public Task AppendInTransactionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        LearningPathEventWrite write,
        CancellationToken cancellationToken) =>
        AppendCoreAsync(connection, transaction, write, cancellationToken);

    private async Task AppendCoreAsync(
        NpgsqlConnection? connection,
        NpgsqlTransaction? transaction,
        LearningPathEventWrite write,
        CancellationToken cancellationToken)
    {
        var ownsConnection = connection is null;
        connection ??= await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO skill_bank.learning_path_event (
                    employee_id, learning_path_id, learning_path_step_id, event_type, details)
                VALUES ($1, $2, $3, $4, $5::jsonb)
                """,
                connection,
                transaction);
            command.Parameters.AddWithValue(string.IsNullOrWhiteSpace(write.EmployeeId) ? DBNull.Value : write.EmployeeId);
            command.Parameters.AddWithValue(write.LearningPathId is Guid pathId ? pathId : DBNull.Value);
            command.Parameters.AddWithValue(write.LearningPathStepId is Guid stepId ? stepId : DBNull.Value);
            command.Parameters.AddWithValue(write.EventType);
            command.Parameters.Add(new NpgsqlParameter
            {
                NpgsqlDbType = NpgsqlDbType.Jsonb,
                Value = SerializeDetails(write.Details),
            });
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (ownsConnection)
                await connection.DisposeAsync().ConfigureAwait(false);
        }
    }

    private static string SerializeDetails(IReadOnlyDictionary<string, object?>? details) =>
        details is null || details.Count == 0
            ? "{}"
            : JsonSerializer.Serialize(details);
}