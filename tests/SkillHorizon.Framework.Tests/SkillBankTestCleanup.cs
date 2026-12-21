using Npgsql;
using NpgsqlTypes;

namespace SkillHorizon.Framework.Tests;

internal static class SkillBankTestCleanup
{
    private static readonly string[] PurgeStatements =
    [
        "DELETE FROM skill_bank.question_exposure WHERE question_id IN (SELECT id FROM skill_bank.question WHERE skill_id = ANY($1))",
        "DELETE FROM skill_bank.question_option WHERE question_id IN (SELECT id FROM skill_bank.question WHERE skill_id = ANY($1))",
        "DELETE FROM skill_bank.question_rubric WHERE question_id IN (SELECT id FROM skill_bank.question WHERE skill_id = ANY($1))",
        "DELETE FROM skill_bank.question WHERE skill_id = ANY($1)",
        "DELETE FROM skill_bank.assessment_attempt WHERE skill_id = ANY($1)",
        "DELETE FROM skill_bank.question_family WHERE skill_id = ANY($1)",
        "DELETE FROM skill_bank.test_blueprint_slot WHERE blueprint_id IN (SELECT id FROM skill_bank.test_blueprint WHERE skill_id = ANY($1))",
        "DELETE FROM skill_bank.test_blueprint WHERE skill_id = ANY($1)",
    ];

    public static async Task PurgeGeneratedBankAsync(NpgsqlConnection connection, params string[] skillIds)
    {
        if (skillIds.Length == 0)
            return;

        foreach (var statement in PurgeStatements)
        {
            await using var command = new NpgsqlCommand(statement, connection);
            command.Parameters.Add(new NpgsqlParameter
            {
                NpgsqlDbType = NpgsqlDbType.Array | NpgsqlDbType.Text,
                Value = skillIds
            });
            await command.ExecuteNonQueryAsync();
        }
    }

    public static async Task PurgeGeneratedBankAsync(string connectionString, params string[] skillIds)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await PurgeGeneratedBankAsync(connection, skillIds);
    }
}