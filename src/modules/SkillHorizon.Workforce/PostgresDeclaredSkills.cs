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
            SELECT declared.skill_code, skill.display_name, grp.display_name,
                   declared.proficiency_rank, declared.note, declared.recorded_at
            FROM workforce.person_declared_skill AS declared
            JOIN skill_language.skill AS skill ON skill.skill_id = declared.skill_id
            JOIN skill_language.skill_group AS grp ON grp.group_id = skill.group_id
            WHERE declared.employee_id = $1
            ORDER BY grp.display_name, skill.display_name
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
        var owned = await OwnedCodesAsync(connection, employeeId, cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT s.public_code, s.display_name, area.display_name, grp.display_name
            FROM skill_language.skill s
            JOIN skill_language.skill_group grp ON grp.group_id = s.group_id
            JOIN skill_language.area area ON area.area_id = grp.area_id
            ORDER BY area.sort_order, grp.sort_order, s.display_name
            """,
            connection);
        var skills = new List<SkillCatalogEntry>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var code = reader.GetString(0);
            skills.Add(new SkillCatalogEntry(
                code,
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                owned.Contains(code)));
        }

        return new SkillCatalog(skills, levels);
    }

    public async Task<DeclaredSkill> SaveAsync(string employeeId, string skillCode, int proficiencyRank, string? note, CancellationToken cancellationToken)
    {
        var code = skillCode.Trim();
        if (code.Length == 0)
            throw new InvalidOperationException("Choose a skill.");
        if (proficiencyRank is < 1 or > 5)
            throw new InvalidOperationException("Choose a level from 1 to 5.");
        var rank = proficiencyRank;
        var trimmedNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (trimmedNote is { Length: > NoteLimit })
            throw new InvalidOperationException($"A note can be at most {NoteLimit} characters.");

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        Guid skillId;
        await using (var lookup = new NpgsqlCommand(
                         "SELECT skill_id FROM skill_language.skill WHERE public_code = $1",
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
            upsert.Parameters.AddWithValue((short)rank);
            upsert.Parameters.AddWithValue((object?)trimmedNote ?? DBNull.Value);
            await upsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await EnsureProgressRowAsync(connection, employeeId, code, cancellationToken).ConfigureAwait(false);

        var saved = await ListAsync(employeeId, cancellationToken).ConfigureAwait(false);
        return saved.Single(row => row.SkillCode == code);
    }

    public async Task RemoveAsync(string employeeId, string skillCode, CancellationToken cancellationToken)
    {
        var code = skillCode.Trim();
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (var command = new NpgsqlCommand(
                         "DELETE FROM workforce.person_declared_skill WHERE employee_id = $1 AND skill_code = $2",
                         connection,
                         transaction))
        {
            command.Parameters.AddWithValue(employeeId);
            command.Parameters.AddWithValue(code);
            if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0)
                throw new InvalidOperationException("That skill is not on your list.");
        }

        await using (var prune = new NpgsqlCommand(
                         """
                         DELETE FROM skill_bank.employee_skill_progress
                         WHERE employee_id = $1 AND skill_id = $2 AND assignment_id IS NULL
                         """,
                         connection,
                         transaction))
        {
            prune.Parameters.AddWithValue(employeeId);
            prune.Parameters.AddWithValue(code);
            await prune.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task EnsureProgressRowAsync(
        NpgsqlConnection connection,
        string employeeId,
        string publicCode,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.employee_skill_progress (
                employee_id, skill_id, assignment_id, target_level, verified_level, gap,
                is_core, status, updated_at)
            VALUES ($1, $2, NULL, 1, 0, 1, false, 'not_tested', now())
            ON CONFLICT (employee_id, skill_id) DO NOTHING
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(publicCode);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<HashSet<string>> OwnedCodesAsync(
        NpgsqlConnection connection,
        string employeeId,
        CancellationToken cancellationToken)
    {
        var codes = new HashSet<string>(StringComparer.Ordinal);
        await using (var declared = new NpgsqlCommand(
                         "SELECT skill_code FROM workforce.person_declared_skill WHERE employee_id = $1",
                         connection))
        {
            declared.Parameters.AddWithValue(employeeId);
            await using var reader = await declared.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                codes.Add(reader.GetString(0));
        }

        await using (var roleSkills = new NpgsqlCommand(
                         """
                         SELECT p.skill_id
                         FROM skill_bank.employee_skill_progress p
                         WHERE p.employee_id = $1 AND p.assignment_id IS NOT NULL
                         """,
                         connection))
        {
            roleSkills.Parameters.AddWithValue(employeeId);
            await using var reader = await roleSkills.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                codes.Add(reader.GetString(0));
        }

        return codes;
    }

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