using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresSkillPrerequisites(NpgsqlDataSource dataSource) : ISkillPrerequisites
{
    public async Task<IReadOnlyList<SkillPrerequisite>> ListAllAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT skill_id, prerequisite_skill_id, note
            FROM skill_bank.skill_prerequisite
            ORDER BY skill_id, prerequisite_skill_id
            """,
            connection);
        var list = new List<SkillPrerequisite>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            list.Add(new SkillPrerequisite(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2)));
        }

        return list;
    }
}