using Npgsql;

namespace SkillHorizon.SkillAssessment;

internal static class SkillBankBlueprintResolver
{
    public sealed record BlueprintTiming(short QuestionCount, int TimeLimitSeconds);

    public static async Task<BlueprintTiming?> ResolveAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        string skillId,
        int level,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT question_count, time_limit_seconds
            FROM skill_bank.test_blueprint
            WHERE skill_id = $1 AND is_active AND level = $2
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(skillId);
        command.Parameters.AddWithValue((short)level);
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                return new BlueprintTiming(reader.GetInt16(0), reader.GetInt32(1));
            }
        }

        if (!await SkillBankAssessability.LevelHasDescriptorAndSubTopicsAsync(
                connection, transaction, skillId, level, cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        var defaults = SkillBankBlueprintDefaults.ForLevel(level);
        return new BlueprintTiming((short)defaults.QuestionCount, defaults.TimeLimitSeconds);
    }
}