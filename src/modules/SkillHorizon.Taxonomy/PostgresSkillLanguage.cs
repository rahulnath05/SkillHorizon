using System.Globalization;
using System.Text;
using System.Text.Json;
using Npgsql;

namespace SkillHorizon.Taxonomy;

public sealed class PostgresSkillLanguage : ISkillLanguage
{
    private static readonly string[] Types = ["Technical", "Tool / technology", "Methodology", "Behavioural"];

    private readonly NpgsqlDataSource _dataSource;

    public PostgresSkillLanguage(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<SkillLanguageCatalogue> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var areas = new List<AreaRow>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT area_id, code, display_name, description
            FROM skill_language.area
            ORDER BY sort_order
            """,
            connection))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                areas.Add(new AreaRow(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetString(3)));
        }

        var groups = new List<GroupRow>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT group_id, area_id, display_name, description
            FROM skill_language.skill_group
            ORDER BY sort_order
            """,
            connection))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                groups.Add(new GroupRow(reader.GetGuid(0), reader.GetGuid(1), reader.GetString(2), reader.GetString(3)));
        }

        var skills = new List<SkillRow>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT skill_id, group_id, public_code, display_name, skill_type, definition, v4_code
            FROM skill_language.skill
            ORDER BY sort_order
            """,
            connection))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                skills.Add(new SkillRow(
                    reader.GetGuid(0),
                    reader.GetGuid(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetString(5),
                    reader.IsDBNull(6) ? null : reader.GetString(6)));
            }
        }

        var aliases = new Dictionary<Guid, List<string>>();
        await using (var command = new NpgsqlCommand(
            "SELECT skill_id, alias FROM skill_language.skill_alias ORDER BY alias",
            connection))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var skillId = reader.GetGuid(0);
                if (!aliases.TryGetValue(skillId, out var list))
                    aliases[skillId] = list = [];
                list.Add(reader.GetString(1));
            }
        }

        var tags = new Dictionary<Guid, List<SkillLanguageCompetencyTag>>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT link.skill_id, competency.display_name, link.is_primary
            FROM skill_language.skill_competency AS link
            JOIN skill_language.competency AS competency ON competency.competency_id = link.competency_id
            ORDER BY competency.display_name
            """,
            connection))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var skillId = reader.GetGuid(0);
                if (!tags.TryGetValue(skillId, out var list))
                    tags[skillId] = list = [];
                list.Add(new SkillLanguageCompetencyTag(reader.GetString(1), reader.GetBoolean(2)));
            }
        }

        var levels = new List<SkillLanguageLevel>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT rank, code, display_name, meaning
            FROM skill_language.proficiency
            ORDER BY rank
            """,
            connection))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                levels.Add(new SkillLanguageLevel(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3)));
        }

        var skillNodes = skills.ToDictionary(
            skill => skill.SkillId,
            skill => new SkillLanguageSkillNode(
                skill.SkillId,
                skill.Code,
                skill.Name,
                skill.Type,
                skill.Definition,
                skill.V4Code,
                aliases.GetValueOrDefault(skill.SkillId) ?? [],
                tags.GetValueOrDefault(skill.SkillId) ?? []));
        var skillsByGroup = skills.GroupBy(skill => skill.GroupId).ToDictionary(group => group.Key, group => group.Select(skill => skillNodes[skill.SkillId]).ToArray());
        var groupsByArea = groups.GroupBy(group => group.AreaId).ToDictionary(
            group => group.Key,
            group => (IReadOnlyList<SkillLanguageGroupNode>)group.Select(item => new SkillLanguageGroupNode(
                item.GroupId,
                item.Name,
                item.Description,
                skillsByGroup.GetValueOrDefault(item.GroupId) ?? [])).ToArray());

        return new SkillLanguageCatalogue(
            areas.Select(area => new SkillLanguageAreaNode(
                area.AreaId,
                area.Code,
                area.Name,
                area.Description,
                groupsByArea.GetValueOrDefault(area.AreaId) ?? [])).ToArray(),
            levels);
    }

    public async Task<SkillLanguageAreaNode> CreateAreaAsync(string name, string description, CancellationToken cancellationToken)
    {
        var trimmed = RequireName(name, "A technology area name is required.");
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await Lock(connection, transaction, cancellationToken).ConfigureAwait(false);
        if (await NameTaken(connection, transaction, "SELECT 1 FROM skill_language.area WHERE lower(display_name) = lower($1)", trimmed, cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("A technology area with this name already exists.");
        var codes = await Texts(connection, transaction, "SELECT code FROM skill_language.area", cancellationToken).ConfigureAwait(false);
        var areaId = Guid.NewGuid();
        var sort = await NextSort(connection, transaction, "SELECT COALESCE(MAX(sort_order), 0) FROM skill_language.area", cancellationToken).ConfigureAwait(false);
        await using (var command = new NpgsqlCommand(
            """
            INSERT INTO skill_language.area (area_id, code, display_name, description, sort_order)
            VALUES ($1, $2, $3, $4, $5)
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(areaId);
            command.Parameters.AddWithValue(CodeFor(trimmed, codes));
            command.Parameters.AddWithValue(trimmed);
            command.Parameters.AddWithValue(description.Trim());
            command.Parameters.AddWithValue(sort);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return (await ReadAsync(cancellationToken).ConfigureAwait(false)).Areas.Single(area => area.AreaId == areaId);
    }

    public async Task<SkillLanguageGroupNode> CreateGroupAsync(Guid areaId, string name, string description, CancellationToken cancellationToken)
    {
        var trimmed = RequireName(name, "A skill group name is required.");
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await Lock(connection, transaction, cancellationToken).ConfigureAwait(false);
        await RequireArea(connection, transaction, areaId, cancellationToken).ConfigureAwait(false);
        if (await GroupNameTaken(connection, transaction, areaId, trimmed, cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("A skill group in this area with this name already exists.");
        var groupId = await InsertGroup(connection, transaction, areaId, trimmed, description.Trim(), cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return FindGroup(await ReadAsync(cancellationToken).ConfigureAwait(false), groupId);
    }

    public async Task<SkillLanguageSkillNode> CreateSkillAsync(SkillLanguageSkillWrite write, CancellationToken cancellationToken)
    {
        var name = RequireName(write.Name, "A skill name is required.");
        var definition = write.Definition.Trim();
        if (definition.Length == 0)
            throw new InvalidOperationException("A definition is required.");
        var type = NormalizeType(write.Type, required: true);
        var aliases = CleanAliases(write.Aliases);
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await Lock(connection, transaction, cancellationToken).ConfigureAwait(false);
        var areaCode = await RequireArea(connection, transaction, write.AreaId, cancellationToken).ConfigureAwait(false);
        var groupId = await ResolveGroup(connection, transaction, write.AreaId, write.GroupId, write.NewGroupName, cancellationToken).ConfigureAwait(false);
        if (await SkillNameTaken(connection, transaction, groupId, name, cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("A skill with this name already exists in this group.");
        var code = await NextCode(connection, transaction, write.AreaId, areaCode, cancellationToken).ConfigureAwait(false);
        var skillId = await InsertSkill(connection, transaction, groupId, code, name, type, definition, null, aliases, [], cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return FindSkill(await ReadAsync(cancellationToken).ConfigureAwait(false), skillId);
    }

    public async Task<SkillLanguageImportResult> ImportAsync(string format, string text, CancellationToken cancellationToken)
    {
        var tree = string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase)
            ? CsvToTree(text)
            : JsonToTree(text);
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await Lock(connection, transaction, cancellationToken).ConfigureAwait(false);
        var state = await LoadIndex(connection, transaction, cancellationToken).ConfigureAwait(false);
        var createdAreas = 0;
        var createdGroups = 0;
        var createdSkills = 0;
        var skipped = 0;
        foreach (var area in tree)
        {
            var areaName = area.Name.Trim();
            if (areaName.Length == 0)
                continue;
            if (!state.Areas.TryGetValue(Fold(areaName), out var storedArea))
            {
                var code = InferCode(area, state.AreaCodes);
                var areaId = Guid.NewGuid();
                var sort = state.NextAreaSort++;
                await using var command = new NpgsqlCommand(
                    """
                    INSERT INTO skill_language.area (area_id, code, display_name, description, sort_order)
                    VALUES ($1, $2, $3, $4, $5)
                    """,
                    connection,
                    transaction);
                command.Parameters.AddWithValue(areaId);
                command.Parameters.AddWithValue(code);
                command.Parameters.AddWithValue(areaName);
                command.Parameters.AddWithValue(area.Description.Trim());
                command.Parameters.AddWithValue(sort);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                storedArea = new StoredArea(areaId, code, areaName);
                state.Areas[Fold(areaName)] = storedArea;
                state.AreaCodes.Add(code);
                state.GroupSort[areaId] = 1;
                state.SkillNumbers[areaId] = 0;
                createdAreas++;
            }

            foreach (var group in area.Groups)
            {
                var groupName = group.Name.Trim();
                if (groupName.Length == 0)
                    continue;
                var groupKey = storedArea.AreaId + "\n" + Fold(groupName);
                if (!state.Groups.TryGetValue(groupKey, out var storedGroup))
                {
                    var groupId = await InsertGroup(connection, transaction, storedArea.AreaId, groupName, group.Description.Trim(), cancellationToken).ConfigureAwait(false);
                    storedGroup = new StoredGroup(groupId, storedArea.AreaId, groupName);
                    state.Groups[groupKey] = storedGroup;
                    state.SkillNames[groupId] = new HashSet<string>(StringComparer.Ordinal);
                    state.SkillSort[groupId] = 1;
                    createdGroups++;
                }

                foreach (var skill in group.Skills)
                {
                    var skillName = skill.Name.Trim();
                    if (skillName.Length == 0)
                        continue;
                    var names = state.SkillNames[storedGroup.GroupId];
                    if (!names.Add(Fold(skillName)))
                    {
                        skipped++;
                        continue;
                    }

                    var code = skill.Code.Trim();
                    if (code.Length == 0 || !state.SkillCodes.Add(code))
                        code = TakeNextCode(state, storedArea);
                    else
                        NoteCode(state, storedArea.AreaId, code);
                    await InsertSkill(
                        connection,
                        transaction,
                        storedGroup.GroupId,
                        code,
                        skillName,
                        NormalizeType(skill.Type, required: false),
                        skill.Definition.Trim(),
                        string.IsNullOrWhiteSpace(skill.V4Code) ? null : skill.V4Code.Trim(),
                        CleanAliases(skill.Aliases),
                        skill.Competencies,
                        cancellationToken).ConfigureAwait(false);
                    createdSkills++;
                }
            }
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new SkillLanguageImportResult(createdAreas, createdGroups, createdSkills, skipped);
    }

    private static async Task<Guid> ResolveGroup(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid areaId,
        Guid? groupId,
        string? newGroupName,
        CancellationToken cancellationToken)
    {
        if (groupId is Guid chosen)
        {
            await using var command = new NpgsqlCommand(
                "SELECT 1 FROM skill_language.skill_group WHERE group_id = $1 AND area_id = $2",
                connection,
                transaction);
            command.Parameters.AddWithValue(chosen);
            command.Parameters.AddWithValue(areaId);
            var found = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (found is null)
                throw new InvalidOperationException("Choose a skill group in this technology area.");
            return chosen;
        }

        var name = RequireName(newGroupName ?? "", "A skill group name is required.");
        await using var existing = new NpgsqlCommand(
            """
            SELECT group_id
            FROM skill_language.skill_group
            WHERE area_id = $1 AND lower(display_name) = lower($2)
            """,
            connection,
            transaction);
        existing.Parameters.AddWithValue(areaId);
        existing.Parameters.AddWithValue(name);
        var current = await existing.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (current is Guid id)
            return id;
        return await InsertGroup(connection, transaction, areaId, name, "", cancellationToken).ConfigureAwait(false);
    }

    private static async Task<Guid> InsertGroup(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid areaId,
        string name,
        string description,
        CancellationToken cancellationToken)
    {
        var groupId = Guid.NewGuid();
        var sort = await NextSort(
            connection,
            transaction,
            "SELECT COALESCE(MAX(sort_order), 0) FROM skill_language.skill_group WHERE area_id = $1",
            cancellationToken,
            areaId).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_language.skill_group (group_id, area_id, display_name, description, sort_order)
            VALUES ($1, $2, $3, $4, $5)
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(groupId);
        command.Parameters.AddWithValue(areaId);
        command.Parameters.AddWithValue(name);
        command.Parameters.AddWithValue(description);
        command.Parameters.AddWithValue(sort);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return groupId;
    }

    private static async Task<Guid> InsertSkill(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid groupId,
        string code,
        string name,
        string type,
        string definition,
        string? v4Code,
        IReadOnlyList<string> aliases,
        IReadOnlyList<ImportedCompetency> competencies,
        CancellationToken cancellationToken)
    {
        var skillId = Guid.NewGuid();
        var sort = await NextSort(
            connection,
            transaction,
            "SELECT COALESCE(MAX(sort_order), 0) FROM skill_language.skill WHERE group_id = $1",
            cancellationToken,
            groupId).ConfigureAwait(false);
        await using (var command = new NpgsqlCommand(
            """
            INSERT INTO skill_language.skill (
                skill_id, group_id, public_code, display_name, skill_type, definition, v4_code, sort_order)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8)
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(skillId);
            command.Parameters.AddWithValue(groupId);
            command.Parameters.AddWithValue(code);
            command.Parameters.AddWithValue(name);
            command.Parameters.AddWithValue(type);
            command.Parameters.AddWithValue(definition);
            command.Parameters.AddWithValue(v4Code is null ? DBNull.Value : v4Code);
            command.Parameters.AddWithValue(sort);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        foreach (var alias in aliases)
        {
            await using var command = new NpgsqlCommand(
                "INSERT INTO skill_language.skill_alias (skill_id, alias) VALUES ($1, $2)",
                connection,
                transaction);
            command.Parameters.AddWithValue(skillId);
            command.Parameters.AddWithValue(alias);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        var primary = competencies.FirstOrDefault(item => item.Primary)?.Name
            ?? competencies.FirstOrDefault()?.Name;
        foreach (var competency in competencies.GroupBy(item => Fold(item.Name)).Select(group => group.First()))
        {
            var competencyId = await UpsertCompetency(connection, transaction, competency.Name, cancellationToken).ConfigureAwait(false);
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO skill_language.skill_competency (skill_id, competency_id, is_primary)
                VALUES ($1, $2, $3)
                """,
                connection,
                transaction);
            command.Parameters.AddWithValue(skillId);
            command.Parameters.AddWithValue(competencyId);
            command.Parameters.AddWithValue(string.Equals(competency.Name, primary, StringComparison.OrdinalIgnoreCase));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        return skillId;
    }

    private static async Task<Guid> UpsertCompetency(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string name,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_language.competency (competency_id, display_name)
            VALUES ($1, $2)
            ON CONFLICT (display_name) DO UPDATE SET display_name = skill_language.competency.display_name
            RETURNING competency_id
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(Guid.NewGuid());
        command.Parameters.AddWithValue(name.Trim());
        return (Guid)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
    }

    private static async Task<string> NextCode(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid areaId,
        string areaCode,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT skill.public_code
            FROM skill_language.skill AS skill
            JOIN skill_language.skill_group AS grp ON grp.group_id = skill.group_id
            WHERE grp.area_id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(areaId);
        var max = 0;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            max = Math.Max(max, Suffix(reader.GetString(0)));
        return areaCode + "-" + (max + 1).ToString("000", CultureInfo.InvariantCulture);
    }

    private static string TakeNextCode(Index state, StoredArea area)
    {
        var next = state.SkillNumbers.GetValueOrDefault(area.AreaId) + 1;
        string code;
        do
        {
            code = area.Code + "-" + next.ToString("000", CultureInfo.InvariantCulture);
            next++;
        }
        while (!state.SkillCodes.Add(code));
        state.SkillNumbers[area.AreaId] = next - 1;
        return code;
    }

    private static void NoteCode(Index state, Guid areaId, string code)
    {
        state.SkillNumbers[areaId] = Math.Max(state.SkillNumbers.GetValueOrDefault(areaId), Suffix(code));
    }

    private static int Suffix(string code)
    {
        var dash = code.LastIndexOf('-');
        return dash >= 0 && int.TryParse(code[(dash + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? number
            : 0;
    }

    private static async Task<Index> LoadIndex(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        var state = new Index();
        await using (var command = new NpgsqlCommand("SELECT area_id, code, display_name, sort_order FROM skill_language.area", connection, transaction))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var area = new StoredArea(reader.GetGuid(0), reader.GetString(1), reader.GetString(2));
                state.Areas[Fold(area.Name)] = area;
                state.AreaCodes.Add(area.Code);
                state.NextAreaSort = Math.Max(state.NextAreaSort, reader.GetInt32(3) + 1);
            }
        }

        await using (var command = new NpgsqlCommand("SELECT group_id, area_id, display_name, sort_order FROM skill_language.skill_group", connection, transaction))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var group = new StoredGroup(reader.GetGuid(0), reader.GetGuid(1), reader.GetString(2));
                state.Groups[group.AreaId + "\n" + Fold(group.Name)] = group;
                state.SkillNames[group.GroupId] = new HashSet<string>(StringComparer.Ordinal);
                state.SkillSort[group.GroupId] = reader.GetInt32(3) + 1;
                state.GroupSort[group.AreaId] = Math.Max(state.GroupSort.GetValueOrDefault(group.AreaId), reader.GetInt32(3) + 1);
            }
        }

        await using (var command = new NpgsqlCommand(
            """
            SELECT skill.group_id, skill.public_code, skill.display_name, grp.area_id
            FROM skill_language.skill AS skill
            JOIN skill_language.skill_group AS grp ON grp.group_id = skill.group_id
            """,
            connection,
            transaction))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var groupId = reader.GetGuid(0);
                var code = reader.GetString(1);
                if (!state.SkillNames.TryGetValue(groupId, out var names))
                    state.SkillNames[groupId] = names = new HashSet<string>(StringComparer.Ordinal);
                names.Add(Fold(reader.GetString(2)));
                state.SkillCodes.Add(code);
                var areaId = reader.GetGuid(3);
                state.SkillNumbers[areaId] = Math.Max(state.SkillNumbers.GetValueOrDefault(areaId), Suffix(code));
            }
        }

        return state;
    }

    private static async Task<string> RequireArea(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid areaId, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("SELECT code FROM skill_language.area WHERE area_id = $1", connection, transaction);
        command.Parameters.AddWithValue(areaId);
        var code = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (code is not string text)
            throw new InvalidOperationException("Choose a technology area.");
        return text;
    }

    private static async Task<bool> GroupNameTaken(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid areaId, string name, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT 1 FROM skill_language.skill_group WHERE area_id = $1 AND lower(display_name) = lower($2)",
            connection,
            transaction);
        command.Parameters.AddWithValue(areaId);
        command.Parameters.AddWithValue(name);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null;
    }

    private static async Task<bool> SkillNameTaken(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid groupId, string name, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT 1 FROM skill_language.skill WHERE group_id = $1 AND lower(display_name) = lower($2)",
            connection,
            transaction);
        command.Parameters.AddWithValue(groupId);
        command.Parameters.AddWithValue(name);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null;
    }

    private static async Task<bool> NameTaken(NpgsqlConnection connection, NpgsqlTransaction transaction, string sql, string name, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue(name);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null;
    }

    private static async Task<List<string>> Texts(NpgsqlConnection connection, NpgsqlTransaction transaction, string sql, CancellationToken cancellationToken)
    {
        var values = new List<string>();
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            values.Add(reader.GetString(0));
        return values;
    }

    private static async Task<int> NextSort(NpgsqlConnection connection, NpgsqlTransaction transaction, string sql, CancellationToken cancellationToken, Guid? id = null)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        if (id is Guid value)
            command.Parameters.AddWithValue(value);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture) + 1;
    }

    private static async Task Lock(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("SELECT pg_advisory_xact_lock(hashtext('skill-language'))", connection, transaction);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static SkillLanguageGroupNode FindGroup(SkillLanguageCatalogue catalogue, Guid groupId)
    {
        foreach (var area in catalogue.Areas)
        {
            var group = area.Groups.FirstOrDefault(item => item.GroupId == groupId);
            if (group is not null)
                return group;
        }

        throw new InvalidOperationException("The skill group was not saved.");
    }

    private static SkillLanguageSkillNode FindSkill(SkillLanguageCatalogue catalogue, Guid skillId)
    {
        foreach (var area in catalogue.Areas)
        foreach (var group in area.Groups)
        {
            var skill = group.Skills.FirstOrDefault(item => item.SkillId == skillId);
            if (skill is not null)
                return skill;
        }

        throw new InvalidOperationException("The skill was not saved.");
    }

    private static string RequireName(string name, string message)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0)
            throw new InvalidOperationException(message);
        return trimmed;
    }

    private static string NormalizeType(string? type, bool required)
    {
        var trimmed = (type ?? "").Trim();
        var known = Types.FirstOrDefault(item => string.Equals(item, trimmed, StringComparison.OrdinalIgnoreCase));
        if (known is not null)
            return known;
        if (!required || trimmed.Length == 0)
            return "Technical";
        throw new InvalidOperationException("Choose a skill type.");
    }

    private static List<string> CleanAliases(IReadOnlyList<string>? aliases)
    {
        var values = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var alias in aliases ?? [])
        {
            var trimmed = alias.Trim();
            if (trimmed.Length == 0 || !seen.Add(trimmed))
                continue;
            values.Add(trimmed);
        }

        return values;
    }

    private static string CodeFor(string name, IReadOnlyCollection<string> taken)
    {
        var letters = new string(name.ToUpperInvariant().Where(char.IsAsciiLetter).ToArray());
        var basis = letters.Length == 0 ? "NEW" : letters.Length >= 3 ? letters[..3] : letters.PadRight(3, 'X');
        if (!taken.Contains(basis))
            return basis;
        for (var index = 2; index < 99; index++)
        {
            var candidate = basis[..2] + index.ToString(CultureInfo.InvariantCulture);
            if (!taken.Contains(candidate))
                return candidate;
        }

        return basis + "X";
    }

    private static string InferCode(ImportedArea area, IReadOnlyCollection<string> taken)
    {
        foreach (var group in area.Groups)
        foreach (var skill in group.Skills)
        {
            var code = skill.Code.Trim();
            var dash = code.IndexOf('-');
            if (dash <= 0 || !int.TryParse(code[(dash + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out _))
                continue;
            var prefix = code[..dash].ToUpperInvariant();
            if (!taken.Contains(prefix))
                return prefix;
        }

        return CodeFor(area.Name, taken);
    }

    private static string Fold(string value) => value.Trim().ToLowerInvariant();

    private static List<ImportedArea> JsonToTree(string text)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(string.IsNullOrWhiteSpace(text) ? "[]" : text);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException("The JSON could not be read. " + exception.Message);
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Object)
            {
                if (root.TryGetProperty("taxonomy", out var taxonomy))
                    root = taxonomy;
                else if (root.TryGetProperty("areas", out var areas))
                    root = areas;
            }

            if (root.ValueKind != JsonValueKind.Array)
                throw new InvalidOperationException("JSON needs a top-level taxonomy array.");
            return root.EnumerateArray().Select(ReadArea).Where(area => area.Name.Length > 0).ToList();
        }
    }

    private static ImportedArea ReadArea(JsonElement element)
    {
        var groups = element.TryGetProperty("skill_groups", out var nodes) && nodes.ValueKind == JsonValueKind.Array
            ? nodes.EnumerateArray().Select(ReadGroup).ToList()
            : [];
        return new ImportedArea(Text(element, "area"), Text(element, "description"), groups);
    }

    private static ImportedGroup ReadGroup(JsonElement element)
    {
        var skills = element.TryGetProperty("skills", out var nodes) && nodes.ValueKind == JsonValueKind.Array
            ? nodes.EnumerateArray().Select(ReadSkill).ToList()
            : [];
        return new ImportedGroup(Text(element, "skill_group"), Text(element, "description"), skills);
    }

    private static ImportedSkill ReadSkill(JsonElement element)
    {
        var aliases = new List<string>();
        if (element.TryGetProperty("aliases", out var aliasNode))
        {
            if (aliasNode.ValueKind == JsonValueKind.Array)
                aliases.AddRange(aliasNode.EnumerateArray().Select(item => item.GetString() ?? ""));
            else if (aliasNode.ValueKind == JsonValueKind.String)
                aliases.AddRange((aliasNode.GetString() ?? "").Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        }

        var competencies = ReadCompetencies(element);
        return new ImportedSkill(
            Text(element, "id"),
            FirstText(element, "skill", "name"),
            Text(element, "type"),
            FirstText(element, "definition", "def"),
            Text(element, "v4_id"),
            aliases,
            competencies);
    }

    private static List<ImportedCompetency> ReadCompetencies(JsonElement element)
    {
        var names = new List<string>();
        if (element.TryGetProperty("competencies", out var node))
        {
            if (node.ValueKind == JsonValueKind.Array)
                names.AddRange(node.EnumerateArray().Select(item => (item.GetString() ?? "").Trim()).Where(item => item.Length > 0));
            else if (node.ValueKind == JsonValueKind.String)
                names.AddRange((node.GetString() ?? "").Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        }

        var primary = Text(element, "primary_competency");
        if (primary.Length > 0 && !names.Contains(primary, StringComparer.OrdinalIgnoreCase))
            names.Insert(0, primary);
        return names.Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(name => new ImportedCompetency(name, string.Equals(name, primary, StringComparison.OrdinalIgnoreCase) || (primary.Length == 0 && name == names[0])))
            .ToList();
    }

    private static string Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";

    private static string FirstText(JsonElement element, params string[] names)
    {
        foreach (var name in names)
        {
            var value = Text(element, name);
            if (value.Length > 0)
                return value;
        }

        return "";
    }

    private static List<ImportedArea> CsvToTree(string text)
    {
        var rows = ParseCsv(text);
        if (rows.Count < 2)
            throw new InvalidOperationException("The CSV has no data rows.");
        var header = rows[0].Select(cell => cell.Trim().ToLowerInvariant()).ToList();
        int Column(params string[] names)
        {
            foreach (var name in names)
            {
                var index = header.IndexOf(name);
                if (index >= 0)
                    return index;
            }

            return -1;
        }

        var areaColumn = Column("area");
        var groupColumn = Column("skill_group", "group");
        var skillColumn = Column("skill", "name");
        if (areaColumn < 0 || groupColumn < 0 || skillColumn < 0)
            throw new InvalidOperationException("CSV needs columns: area, skill_group, skill.");
        var idColumn = Column("id");
        var aliasColumn = Column("aliases");
        var typeColumn = Column("type");
        var definitionColumn = Column("definition", "def");
        var competencyColumn = Column("competencies");
        var primaryColumn = Column("primary_competency");
        var v4Column = Column("v4_id");
        string Cell(IReadOnlyList<string> row, int index) => index >= 0 && index < row.Count ? row[index].Trim() : "";
        var areas = new List<ImportedArea>();
        foreach (var row in rows.Skip(1))
        {
            var areaName = Cell(row, areaColumn);
            if (areaName.Length == 0)
                continue;
            var area = areas.FirstOrDefault(item => string.Equals(item.Name, areaName, StringComparison.OrdinalIgnoreCase));
            if (area is null)
            {
                area = new ImportedArea(areaName, "", []);
                areas.Add(area);
            }

            var groupName = Cell(row, groupColumn);
            if (groupName.Length == 0)
                continue;
            var group = area.Groups.FirstOrDefault(item => string.Equals(item.Name, groupName, StringComparison.OrdinalIgnoreCase));
            if (group is null)
            {
                group = new ImportedGroup(groupName, "", []);
                area.Groups.Add(group);
            }

            var skillName = Cell(row, skillColumn);
            if (skillName.Length == 0)
                continue;
            var competencies = Cell(row, competencyColumn)
                .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var primary = Cell(row, primaryColumn);
            group.Skills.Add(new ImportedSkill(
                Cell(row, idColumn),
                skillName,
                Cell(row, typeColumn),
                Cell(row, definitionColumn),
                Cell(row, v4Column),
                Cell(row, aliasColumn).Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries),
                competencies.Select(name => new ImportedCompetency(name, string.Equals(name, primary, StringComparison.OrdinalIgnoreCase) || (primary.Length == 0 && name == competencies[0]))).ToList()));
        }

        return areas;
    }

    private static List<List<string>> ParseCsv(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        text = text.TrimStart('\uFEFF');
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (quoted)
            {
                if (character == '"')
                {
                    if (index + 1 < text.Length && text[index + 1] == '"')
                    {
                        cell.Append('"');
                        index++;
                    }
                    else
                    {
                        quoted = false;
                    }
                }
                else
                {
                    cell.Append(character);
                }
            }
            else if (character == '"')
            {
                quoted = true;
            }
            else if (character == ',')
            {
                row.Add(cell.ToString());
                cell.Clear();
            }
            else if (character is '\n' or '\r')
            {
                if (character == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                    index++;
                row.Add(cell.ToString());
                cell.Clear();
                if (row.Any(item => item.Trim().Length > 0))
                    rows.Add(row);
                row = [];
            }
            else
            {
                cell.Append(character);
            }
        }

        if (cell.Length > 0 || row.Count > 0)
        {
            row.Add(cell.ToString());
            if (row.Any(item => item.Trim().Length > 0))
                rows.Add(row);
        }

        return rows;
    }

    private sealed record AreaRow(Guid AreaId, string Code, string Name, string Description);

    private sealed record GroupRow(Guid GroupId, Guid AreaId, string Name, string Description);

    private sealed record SkillRow(Guid SkillId, Guid GroupId, string Code, string Name, string Type, string Definition, string? V4Code);

    private sealed class ImportedArea(string name, string description, List<ImportedGroup> groups)
    {
        public string Name { get; } = name;
        public string Description { get; } = description;
        public List<ImportedGroup> Groups { get; } = groups;
    }

    private sealed class ImportedGroup(string name, string description, List<ImportedSkill> skills)
    {
        public string Name { get; } = name;
        public string Description { get; } = description;
        public List<ImportedSkill> Skills { get; } = skills;
    }

    private sealed record ImportedSkill(
        string Code,
        string Name,
        string Type,
        string Definition,
        string V4Code,
        IReadOnlyList<string> Aliases,
        IReadOnlyList<ImportedCompetency> Competencies);

    private sealed record ImportedCompetency(string Name, bool Primary);

    private sealed class Index
    {
        public Dictionary<string, StoredArea> Areas { get; } = new(StringComparer.Ordinal);
        public HashSet<string> AreaCodes { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, StoredGroup> Groups { get; } = new(StringComparer.Ordinal);
        public Dictionary<Guid, HashSet<string>> SkillNames { get; } = [];
        public HashSet<string> SkillCodes { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<Guid, int> SkillNumbers { get; } = [];
        public Dictionary<Guid, int> GroupSort { get; } = [];
        public Dictionary<Guid, int> SkillSort { get; } = [];
        public int NextAreaSort { get; set; } = 1;
    }

    private sealed record StoredArea(Guid AreaId, string Code, string Name);

    private sealed record StoredGroup(Guid GroupId, Guid AreaId, string Name);
}
