using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLessonMaterialLoader(NpgsqlDataSource dataSource)
{
    public async Task<LessonWriterMaterial> LoadAsync(
        string skillCode,
        short level,
        IReadOnlyList<string>? emphasisSubTopicIds,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var skillCommand = new NpgsqlCommand(
            """
            SELECT s.display_name, a.display_name, g.display_name, s.definition
            FROM skill_language.skill s
            JOIN skill_language.skill_group g ON g.group_id = s.group_id
            JOIN skill_language.area a ON a.area_id = g.area_id
            WHERE s.public_code = $1
            """,
            connection);
        skillCommand.Parameters.AddWithValue(skillCode);
        await using var skillReader = await skillCommand.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await skillReader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException($"Skill '{skillCode}' was not found.");

        var skillName = skillReader.GetString(0);
        var area = skillReader.IsDBNull(1) ? null : skillReader.GetString(1);
        var group = skillReader.IsDBNull(2) ? null : skillReader.GetString(2);
        var definition = skillReader.IsDBNull(3) ? null : skillReader.GetString(3);
        await skillReader.CloseAsync().ConfigureAwait(false);

        var descriptorId = $"{skillCode}-L{level}";
        var target = await LoadDescriptorAsync(connection, descriptorId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Descriptor '{descriptorId}' was not found.");

        DescriptorSnapshot? previous = null;
        if (level > 1)
        {
            previous = await LoadDescriptorAsync(connection, $"{skillCode}-L{level - 1}", cancellationToken)
                .ConfigureAwait(false);
        }

        var subTopics = await LoadSubTopicsAsync(connection, skillCode, level, cancellationToken).ConfigureAwait(false);
        if (subTopics.Count == 0)
            throw new InvalidOperationException($"No sub-topics for {skillCode} L{level}.");

        var emphasis = emphasisSubTopicIds ?? [];
        return new LessonWriterMaterial(
            skillCode,
            skillName,
            area,
            group,
            definition,
            level,
            target.LevelName,
            target,
            previous,
            subTopics,
            emphasis);
    }

    private static async Task<DescriptorSnapshot?> LoadDescriptorAsync(
        NpgsqlConnection connection,
        string descriptorId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT id, level_name, what_they_know, what_they_can_do, independence, scope, out_of_scope, common_mistakes
            FROM skill_bank.skill_level_descriptor
            WHERE id = $1
            """,
            connection);
        command.Parameters.AddWithValue(descriptorId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;

        return new DescriptorSnapshot(
            reader.GetString(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.GetString(5),
            reader.GetString(6),
            reader.GetFieldValue<string[]>(7));
    }

    private static async Task<IReadOnlyList<SubTopicSnapshot>> LoadSubTopicsAsync(
        NpgsqlConnection connection,
        string skillCode,
        short level,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT id, name, description, sort_order
            FROM skill_bank.sub_topic
            WHERE skill_id = $1 AND level = $2
            ORDER BY sort_order
            """,
            connection);
        command.Parameters.AddWithValue(skillCode);
        command.Parameters.AddWithValue(level);
        var list = new List<SubTopicSnapshot>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            list.Add(new SubTopicSnapshot(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt16(3)));
        }

        return list;
    }
}