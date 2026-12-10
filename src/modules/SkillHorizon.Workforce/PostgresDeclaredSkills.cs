using Npgsql;

namespace SkillHorizon.Workforce;

public sealed class PostgresDeclaredSkills : IDeclaredSkills
{
    private const int NoteLimit = 240;

    private readonly NpgsqlDataSource _dataSource;

    public PostgresDeclaredSkills(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<IReadOnlyList<DeclaredSkill>> ListAsync(string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var levels = await Levels(connection, cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT declared.skill_code, skill.display_name, competency.display_name,
                   declared.proficiency_rank, declared.note, declared.recorded_at
            FROM workforce.person_declared_skill AS declared
            JOIN taxonomy.skill AS skill ON skill.skill_id = declared.skill_id
            JOIN taxonomy.competency AS competency ON competency.competency_id = skill.competency_id
            WHERE declared.employee_id = $1
            ORDER BY competency.display_name, skill.display_name
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        var rows = new List<DeclaredSkill>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var rank = reader.GetInt16(3);
            rows.Add(new DeclaredSkill(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                rank,
                LevelName(levels, rank),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetFieldValue<DateTimeOffset>(5)));
        }

        return rows;
    }

    public async Task<SkillCatalog> ReadCatalogAsync(string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var levels = await Levels(connection, cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT skill.code, skill.display_name, competency.display_name,
                   EXISTS (
                       SELECT 1 FROM workforce.person_competency AS link
                       WHERE link.employee_id = $1 AND link.competency_id = skill.competency_id)
            FROM taxonomy.skill AS skill
            JOIN taxonomy.competency AS competency ON competency.competency_id = skill.competency_id
            WHERE skill.status = 'active'
            ORDER BY 4 DESC, competency.display_name, skill.display_name
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        var skills = new List<SkillCatalogEntry>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            skills.Add(new SkillCatalogEntry(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetBoolean(3)));
        return new SkillCatalog(skills, levels);
    }

    public async Task<DeclaredSkill> SaveAsync(string employeeId, string skillCode, int proficiencyRank, string? note, CancellationToken cancellationToken)
    {
        var code = skillCode.Trim();
        if (code.Length == 0)
            throw new InvalidOperationException("Choose a skill.");
        if (proficiencyRank is < 1 or > 5)
            throw new InvalidOperationException("Choose a level from 1 to 5.");
        var trimmedNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (trimmedNote is { Length: > NoteLimit })
            throw new InvalidOperationException($"A note can be at most {NoteLimit} characters.");

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        Guid skillId;
        await using (var lookup = new NpgsqlCommand(
            "SELECT skill_id FROM taxonomy.skill WHERE code = $1 AND status = 'active'",
            connection))
        {
            lookup.Parameters.AddWithValue(code);
            if (await lookup.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not Guid found)
                throw new InvalidOperationException("That skill is not in the catalogue.");
            skillId = found;
        }

        await using (var upsert = new NpgsqlCommand(
            """
            INSERT INTO workforce.person_declared_skill (employee_id, skill_id, skill_code, proficiency_rank, note, recorded_at)
            VALUES ($1, $2, $3, $4, $5, now())
            ON CONFLICT (employee_id, skill_id) DO UPDATE
                SET proficiency_rank = EXCLUDED.proficiency_rank,
                    note = EXCLUDED.note,
                    recorded_at = now()
            """,
            connection))
        {
            upsert.Parameters.AddWithValue(employeeId);
            upsert.Parameters.AddWithValue(skillId);
            upsert.Parameters.AddWithValue(code);
            upsert.Parameters.AddWithValue((short)proficiencyRank);
            upsert.Parameters.AddWithValue((object?)trimmedNote ?? DBNull.Value);
            await upsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        var saved = await ListAsync(employeeId, cancellationToken).ConfigureAwait(false);
        return saved.Single(row => row.SkillCode == code);
    }

    public async Task RemoveAsync(string employeeId, string skillCode, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            "DELETE FROM workforce.person_declared_skill WHERE employee_id = $1 AND skill_code = $2",
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(skillCode.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0)
            throw new InvalidOperationException("That skill is not on your list.");
    }

    // The scale of the newest published taxonomy. Ranks 1 to 5 are fixed; names come from data.
    private static async Task<IReadOnlyList<ProficiencyLevel>> Levels(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT proficiency.rank, proficiency.display_name
            FROM taxonomy.proficiency AS proficiency
            WHERE proficiency.taxonomy_version_id = (
                SELECT version.taxonomy_version_id
                FROM taxonomy.version AS version
                WHERE version.status = 'published'
                ORDER BY version.version_number DESC
                LIMIT 1)
              AND proficiency.rank BETWEEN 1 AND 5
            ORDER BY proficiency.rank
            """,
            connection);
        var levels = new List<ProficiencyLevel>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            levels.Add(new ProficiencyLevel(reader.GetInt32(0), reader.GetString(1)));
        return levels.Count > 0 ? levels : Enumerable.Range(1, 5).Select(rank => new ProficiencyLevel(rank, "Level " + rank)).ToArray();
    }

    private static string LevelName(IReadOnlyList<ProficiencyLevel> levels, int rank) =>
        levels.FirstOrDefault(level => level.Rank == rank)?.Name ?? "Level " + rank;
}