using Npgsql;
using NpgsqlTypes;

namespace SkillHorizon.SkillAssessment;

public static class SkillBankAssessability
{
    public static async Task<HashSet<string>> LoadAssessableSkillCodesAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        string[] codes,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT DISTINCT skill_id
            FROM skill_bank.question
            WHERE skill_id = ANY($1) AND status = 'active' AND is_scored = true
            UNION
            SELECT DISTINCT d.skill_id
            FROM skill_bank.skill_level_descriptor d
            INNER JOIN skill_bank.sub_topic st ON st.descriptor_id = d.id
            WHERE d.skill_id = ANY($1)
            """,
            connection,
            transaction);
        command.Parameters.Add(new NpgsqlParameter
        {
            NpgsqlDbType = NpgsqlDbType.Array | NpgsqlDbType.Text,
            Value = codes
        });
        var set = new HashSet<string>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            set.Add(reader.GetString(0));
        return set;
    }

    public static async Task<bool> LevelHasDescriptorAndSubTopicsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        string skillId,
        int level,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT EXISTS (
                SELECT 1
                FROM skill_bank.skill_level_descriptor d
                INNER JOIN skill_bank.sub_topic st ON st.descriptor_id = d.id
                WHERE d.skill_id = $1 AND d.level = $2
            )
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(skillId);
        command.Parameters.AddWithValue((short)level);
        return (bool)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
    }

    public static async Task<bool> ActiveBlueprintExistsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        string skillId,
        int level,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT EXISTS (
                SELECT 1 FROM skill_bank.test_blueprint
                WHERE skill_id = $1 AND level = $2 AND is_active
            )
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(skillId);
        command.Parameters.AddWithValue((short)level);
        return (bool)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
    }
}