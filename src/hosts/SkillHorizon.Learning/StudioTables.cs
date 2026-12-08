using System.Text.Json;
using Npgsql;
using NpgsqlTypes;
using SkillHorizon.Learning.Assistant;

namespace SkillHorizon.Learning;

public sealed record FollowUpRuleRow(int Level, string Ask, decimal SurpriseMargin, int ReasonsShown, bool AskProof, string WhyQuestion, string UnsureText, string ProofQuestion, string UpdatedBy, DateTimeOffset UpdatedAt);

public sealed record FamilyBranchRow(string Branch, string Label, string CorrectOption, string? CheckText);

public sealed record FamilyOptionRow(string OptionKey, string? Reason, IReadOnlyList<string> RightIn);

public sealed record FollowUpFamilyRow(
    string FamilyId, string Title, int Level, bool HasFollowUps, bool Enabled, string? ProofQuestion, string? WeakCheck,
    IReadOnlyList<FamilyBranchRow> Branches, IReadOnlyList<FamilyOptionRow> Options);

public sealed record SettingRow(string Scope, string Name, string Value, string Kind, string Description, string UpdatedBy, DateTimeOffset UpdatedAt);

public sealed record TextRow(string Key, string Body, string Note, string UpdatedBy, DateTimeOffset UpdatedAt);

public sealed record TableChangeRow(string Table, string Key, string? OldValue, string NewValue, string ChangedBy, DateTimeOffset ChangedAt);

public sealed record StudioTablesView(
    IReadOnlyList<FollowUpRuleRow> Rules,
    IReadOnlyList<FollowUpFamilyRow> Families,
    IReadOnlyList<SettingRow> Settings,
    IReadOnlyList<TextRow> Texts,
    IReadOnlyList<TableChangeRow> Changes);

/// <summary>
/// One edit from the Studio table screen. Table and Field pick a column from a fixed list;
/// Key (and Key2 for a branch or an option) pick the row.
/// </summary>
public sealed record TableEdit(string? Table, string? Key, string? Key2, string? Field, string? Value);

/// <summary>
/// The Studio screen behind "everything is a table": follow-up rules and content,
/// sitting settings, and the assistant's settings and wording. L&amp;D (assessment
/// authors) read and edit the rows here; every edit is audited with the old and
/// new value, and the running service picks it up at once.
/// </summary>
public sealed class StudioTables
{
    private const int MaxText = 4000;

    private static readonly IReadOnlySet<string> Asks = new HashSet<string>(StringComparer.Ordinal) { "none", "surprise", "always" };

    private readonly NpgsqlDataSource _assessment;
    private readonly NpgsqlDataSource _progress;
    private readonly AssessmentBank _bank;
    private readonly TableSettings _settings;
    private readonly AssistantTextStore _texts;

    public StudioTables(NpgsqlDataSource assessment, NpgsqlDataSource progress, AssessmentBank bank, TableSettings settings, AssistantTextStore texts)
    {
        _assessment = assessment;
        _progress = progress;
        _bank = bank;
        _settings = settings;
        _texts = texts;
    }

    public async Task<StudioTablesView> ReadAsync(string bearer, string workspace, string correlationId, CancellationToken cancellationToken)
    {
        await _bank.RequireAuthor(bearer, workspace, correlationId, cancellationToken).ConfigureAwait(false);
        await using var assessment = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var progress = await _progress.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);

        var rules = new List<FollowUpRuleRow>();
        await using (var read = new NpgsqlCommand(
            "SELECT level, ask, surprise_margin, reasons_shown, ask_proof, why_question, unsure_text, proof_question, updated_by, updated_at FROM assessment.followup_rule ORDER BY level",
            assessment))
        await using (var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                rules.Add(new FollowUpRuleRow(reader.GetInt32(0), reader.GetString(1), reader.GetDecimal(2), reader.GetInt32(3), reader.GetBoolean(4),
                    reader.GetString(5), reader.GetString(6), reader.GetString(7), reader.GetString(8), reader.GetFieldValue<DateTimeOffset>(9)));
        }

        var branches = new Dictionary<string, List<FamilyBranchRow>>(StringComparer.Ordinal);
        await using (var read = new NpgsqlCommand("SELECT family_id, branch, label, correct_option, check_text FROM assessment.family_branch ORDER BY family_id, branch", assessment))
        await using (var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var familyId = reader.GetString(0);
                if (!branches.TryGetValue(familyId, out var list))
                    branches[familyId] = list = [];
                list.Add(new FamilyBranchRow(reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.IsDBNull(4) ? null : reader.GetString(4)));
            }
        }

        var options = new Dictionary<string, List<FamilyOptionRow>>(StringComparer.Ordinal);
        await using (var read = new NpgsqlCommand("SELECT family_id, option_key, reason FROM assessment.family_option ORDER BY family_id, option_key", assessment))
        await using (var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var familyId = reader.GetString(0);
                var key = reader.GetString(1);
                var rightIn = branches.TryGetValue(familyId, out var familyBranches)
                    ? familyBranches.Where(branch => branch.CorrectOption == key).Select(branch => branch.Branch).ToList()
                    : [];
                if (!options.TryGetValue(familyId, out var list))
                    options[familyId] = list = [];
                list.Add(new FamilyOptionRow(key, reader.IsDBNull(2) ? null : reader.GetString(2), rightIn));
            }
        }

        var families = new List<FollowUpFamilyRow>();
        await using (var read = new NpgsqlCommand(
            """
            SELECT family.family_id, family.title, family.level, switch.family_id IS NOT NULL, COALESCE(switch.enabled, false), switch.proof_question, switch.weak_check
            FROM assessment.family AS family
            LEFT JOIN assessment.followup_family AS switch ON switch.family_id = family.family_id
            WHERE family.status = 'approved' AND EXISTS (SELECT 1 FROM assessment.family_branch AS branch WHERE branch.family_id = family.family_id)
            ORDER BY switch.family_id IS NULL, family.level, family.family_id
            """,
            assessment))
        await using (var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var familyId = reader.GetString(0);
                families.Add(new FollowUpFamilyRow(familyId, reader.GetString(1), reader.GetInt32(2), reader.GetBoolean(3), reader.GetBoolean(4),
                    reader.IsDBNull(5) ? null : reader.GetString(5), reader.IsDBNull(6) ? null : reader.GetString(6),
                    branches.GetValueOrDefault(familyId) ?? [], options.GetValueOrDefault(familyId) ?? []));
            }
        }

        var settings = new List<SettingRow>();
        settings.AddRange(await Settings(assessment, "assessment", "SELECT name, value, kind, description, updated_by, updated_at FROM assessment.setting ORDER BY name", cancellationToken).ConfigureAwait(false));
        settings.AddRange(await Settings(progress, "assistant", "SELECT name, value, kind, description, updated_by, updated_at FROM progress.assistant_setting ORDER BY name", cancellationToken).ConfigureAwait(false));

        var texts = new List<TextRow>();
        await using (var read = new NpgsqlCommand("SELECT text_key, body, note, updated_by, updated_at FROM progress.assistant_text ORDER BY text_key", progress))
        await using (var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                texts.Add(new TextRow(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetFieldValue<DateTimeOffset>(4)));
        }

        var changes = new List<TableChangeRow>();
        await using (var read = new NpgsqlCommand(
            """
            SELECT target, detail ->> 'old', detail ->> 'new', actor_id, recorded_at
            FROM assessment.content_audit WHERE action = 'table.edited' ORDER BY recorded_at DESC LIMIT 30
            """,
            assessment))
        await using (var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                changes.Add(Change(reader));
        }

        await using (var read = new NpgsqlCommand(
            "SELECT table_name || ':' || row_key, old_value, new_value, changed_by, changed_at FROM progress.assistant_change ORDER BY changed_at DESC LIMIT 30",
            progress))
        await using (var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                changes.Add(Change(reader));
        }

        return new StudioTablesView(rules, families, settings, texts, changes.OrderByDescending(change => change.ChangedAt).Take(30).ToList());
    }

    public async Task<StudioTablesView> EditAsync(TableEdit edit, string bearer, string workspace, string correlationId, CancellationToken cancellationToken)
    {
        await _bank.RequireAuthor(bearer, workspace, correlationId, cancellationToken).ConfigureAwait(false);
        var actor = FamilyBank.SubjectOf(bearer);
        var table = edit.Table?.Trim() ?? "";
        var key = edit.Key?.Trim() ?? "";
        var key2 = edit.Key2?.Trim() ?? "";
        var field = edit.Field?.Trim() ?? "";
        var value = (edit.Value ?? "").Trim();
        if (value.Length > MaxText)
            throw new InvalidOperationException($"Keep a value under {MaxText} characters.");

        switch (table)
        {
            case "followup_rule":
                await EditRule(key, field, value, actor, cancellationToken).ConfigureAwait(false);
                break;
            case "followup_family":
                await EditAssessmentRow(actor, $"followup_family:{key}:{field}", field switch
                {
                    "enabled" => Bool(value),
                    "proof_question" or "weak_check" => NoPlaceholder(value),
                    _ => throw new InvalidOperationException("That column cannot be edited here.")
                }, $"""
                    INSERT INTO assessment.followup_family (family_id, {field}, updated_by, updated_at)
                    SELECT $1, $2, $3, now() WHERE EXISTS (SELECT 1 FROM assessment.family WHERE family_id = $1)
                    ON CONFLICT (family_id) DO UPDATE SET {field} = EXCLUDED.{field}, updated_by = EXCLUDED.updated_by, updated_at = now()
                    """,
                    $"SELECT {field}::text FROM assessment.followup_family WHERE family_id = $1", [key], cancellationToken).ConfigureAwait(false);
                break;
            case "family_branch" when field == "check_text":
                await EditAssessmentRow(actor, $"family_branch:{key}:{key2}:check_text", NoPlaceholder(value),
                    "UPDATE assessment.family_branch SET check_text = NULLIF($3, ''), updated_by = $4, updated_at = now() WHERE family_id = $1 AND branch = $2",
                    "SELECT check_text FROM assessment.family_branch WHERE family_id = $1 AND branch = $2", [key, key2], cancellationToken, valueFirst: false).ConfigureAwait(false);
                break;
            case "family_option" when field == "reason":
                await EditAssessmentRow(actor, $"family_option:{key}:{key2}:reason", NoPlaceholder(value),
                    "UPDATE assessment.family_option SET reason = NULLIF($3, ''), updated_by = $4, updated_at = now() WHERE family_id = $1 AND option_key = $2",
                    "SELECT reason FROM assessment.family_option WHERE family_id = $1 AND option_key = $2", [key, key2], cancellationToken, valueFirst: false).ConfigureAwait(false);
                break;
            case "assessment_setting" when field == "value":
                await EditSetting(_assessment, "assessment.setting", typeof(AssessmentOptions), key, value, actor, assessmentAudit: true, cancellationToken).ConfigureAwait(false);
                break;
            case "assistant_setting" when field == "value":
                await EditSetting(_progress, "progress.assistant_setting", typeof(AssistantOptions), key, value, actor, assessmentAudit: false, cancellationToken).ConfigureAwait(false);
                break;
            case "assistant_text" when field == "body":
                await EditText(key, value, actor, cancellationToken).ConfigureAwait(false);
                break;
            default:
                throw new InvalidOperationException("That table or column cannot be edited here.");
        }

        _texts.Forget();
        await _settings.RefreshAsync(cancellationToken).ConfigureAwait(false);
        return await ReadAsync(bearer, workspace, correlationId, cancellationToken).ConfigureAwait(false);
    }

    private async Task EditRule(string key, string field, string value, string actor, CancellationToken cancellationToken)
    {
        if (!int.TryParse(key, out var level) || level is < 1 or > 5)
            throw new InvalidOperationException("A rule is for a level from 1 to 5.");
        object typed = field switch
        {
            "ask" when Asks.Contains(value) => value,
            "ask" => throw new InvalidOperationException("Ask is none, surprise or always."),
            "surprise_margin" when decimal.TryParse(value, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var margin) && margin is >= 0 and <= 3 => margin,
            "surprise_margin" => throw new InvalidOperationException("The surprise margin is a number from 0 to 3."),
            "reasons_shown" when int.TryParse(value, out var shown) && shown is >= 2 and <= 6 => shown,
            "reasons_shown" => throw new InvalidOperationException("Show from 2 to 6 reasons."),
            "ask_proof" => Bool(value),
            "why_question" or "unsure_text" or "proof_question" when value.Length > 0 => NoPlaceholder(value),
            "why_question" or "unsure_text" or "proof_question" => throw new InvalidOperationException("This wording cannot be empty."),
            _ => throw new InvalidOperationException("That column cannot be edited here.")
        };
        await EditAssessmentRow(actor, $"followup_rule:{level}:{field}", typed,
            $"UPDATE assessment.followup_rule SET {field} = $2, updated_by = $3, updated_at = now() WHERE level = $1",
            $"SELECT {field}::text FROM assessment.followup_rule WHERE level = $1", [level], cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads the old value, writes the new one and audits both, in one transaction.
    /// Parameters: the keys first, then the value and the actor (valueFirst: value right after the first key).
    /// </summary>
    private async Task EditAssessmentRow(string actor, string target, object value, string write, string read, object[] keys, CancellationToken cancellationToken, bool valueFirst = true)
    {
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        string? old;
        await using (var command = new NpgsqlCommand(read, connection, transaction))
        {
            foreach (var key in keys)
                command.Parameters.AddWithValue(key);
            old = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
        }

        await using (var command = new NpgsqlCommand(write, connection, transaction))
        {
            if (valueFirst)
            {
                command.Parameters.AddWithValue(keys[0]);
                command.Parameters.AddWithValue(value);
                command.Parameters.AddWithValue(actor);
            }
            else
            {
                foreach (var key in keys)
                    command.Parameters.AddWithValue(key);
                command.Parameters.AddWithValue(value);
                command.Parameters.AddWithValue(actor);
            }

            if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0)
                throw new InvalidOperationException("That row is not in the table.");
        }

        await Audit(connection, transaction, actor, target, old, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task EditSetting(NpgsqlDataSource source, string table, Type options, string name, string value, string actor, bool assessmentAudit, CancellationToken cancellationToken)
    {
        var type = TableSettings.TypeOf(options, name) ?? throw new InvalidOperationException("That setting cannot be set here.");
        if (TableSettings.Parse(type, value) is null)
            throw new InvalidOperationException(type == typeof(bool) ? "Use true or false." : type == typeof(string) ? "That value cannot be read." : "Use a number.");
        if (type != typeof(string) && type != typeof(bool) && Convert.ToDouble(TableSettings.Parse(type, value), System.Globalization.CultureInfo.InvariantCulture) < 0)
            throw new InvalidOperationException("Use a number that is not negative.");

        await using var connection = await source.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        string? old;
        await using (var command = new NpgsqlCommand($"SELECT value FROM {table} WHERE name = $1 FOR UPDATE", connection, transaction))
        {
            command.Parameters.AddWithValue(name);
            old = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
        }

        if (old is null)
            throw new InvalidOperationException("That setting is not in the table.");
        await using (var command = new NpgsqlCommand($"UPDATE {table} SET value = $2, updated_by = $3, updated_at = now() WHERE name = $1", connection, transaction))
        {
            command.Parameters.AddWithValue(name);
            command.Parameters.AddWithValue(value);
            command.Parameters.AddWithValue(actor);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        if (assessmentAudit)
            await Audit(connection, transaction, actor, $"setting:{name}", old, value, cancellationToken).ConfigureAwait(false);
        else
            await AssistantAudit(connection, transaction, "assistant_setting", name, old, value, actor, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task EditText(string key, string body, string actor, CancellationToken cancellationToken)
    {
        if (body.Length == 0)
            throw new InvalidOperationException("A text cannot be empty; it would show as blank to every employee.");
        await using var connection = await _progress.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        string? old;
        await using (var command = new NpgsqlCommand("SELECT body FROM progress.assistant_text WHERE text_key = $1 FOR UPDATE", connection, transaction))
        {
            command.Parameters.AddWithValue(key);
            old = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
        }

        if (old is null)
            throw new InvalidOperationException("That text is not in the table.");
        // A placeholder the code fills must stay, or the sentence loses its number or name.
        var missing = Placeholders(old).Except(Placeholders(body)).ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException("Keep " + string.Join(", ", missing.Select(name => "{" + name + "}")) + " in the text; HALO fills it in.");
        var unknown = Placeholders(body).Except(Placeholders(old)).ToList();
        if (unknown.Count > 0)
            throw new InvalidOperationException(string.Join(", ", unknown.Select(name => "{" + name + "}")) + " is not filled in for this text.");

        await using (var command = new NpgsqlCommand("UPDATE progress.assistant_text SET body = $2, updated_by = $3, updated_at = now() WHERE text_key = $1", connection, transaction))
        {
            command.Parameters.AddWithValue(key);
            command.Parameters.AddWithValue(body);
            command.Parameters.AddWithValue(actor);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await AssistantAudit(connection, transaction, "assistant_text", key, old, body, actor, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static IEnumerable<string> Placeholders(string text) =>
        System.Text.RegularExpressions.Regex.Matches(text, @"\{([a-z]+)\}").Select(match => match.Groups[1].Value).Distinct();

    private static async Task<IReadOnlyList<SettingRow>> Settings(NpgsqlConnection connection, string scope, string sql, CancellationToken cancellationToken)
    {
        var rows = new List<SettingRow>();
        await using var read = new NpgsqlCommand(sql, connection);
        await using var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            rows.Add(new SettingRow(scope, reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetFieldValue<DateTimeOffset>(5)));
        return rows;
    }

    private static TableChangeRow Change(NpgsqlDataReader reader)
    {
        var target = reader.GetString(0);
        var split = target.IndexOf(':', StringComparison.Ordinal);
        return new TableChangeRow(split > 0 ? target[..split] : target, split > 0 ? target[(split + 1)..] : "",
            reader.IsDBNull(1) ? null : reader.GetString(1), reader.IsDBNull(2) ? "" : reader.GetString(2), reader.GetString(3), reader.GetFieldValue<DateTimeOffset>(4));
    }

    private static bool Bool(string value) =>
        bool.TryParse(value, out var flag) ? flag : throw new InvalidOperationException("Use true or false.");

    // Follow-up text is the same on every platform, so it carries no placeholders.
    private static string NoPlaceholder(string value) =>
        value.Contains('{', StringComparison.Ordinal) ? throw new InvalidOperationException("Follow-up text cannot hold a {placeholder}.") : value;

    private static async Task Audit(NpgsqlConnection connection, NpgsqlTransaction transaction, string actor, string target, string? old, string value, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "INSERT INTO assessment.content_audit (audit_id, actor_id, action, target, detail, recorded_at) VALUES ($1, $2, 'table.edited', $3, $4, now())",
            connection,
            transaction);
        command.Parameters.AddWithValue(Guid.NewGuid());
        command.Parameters.AddWithValue(actor);
        command.Parameters.AddWithValue(target);
        command.Parameters.Add(new NpgsqlParameter { Value = JsonSerializer.Serialize(new { old, @new = value }), NpgsqlDbType = NpgsqlDbType.Jsonb });
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task AssistantAudit(NpgsqlConnection connection, NpgsqlTransaction transaction, string table, string key, string? old, string value, string actor, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "INSERT INTO progress.assistant_change (change_id, table_name, row_key, old_value, new_value, changed_by, changed_at) VALUES ($1, $2, $3, $4, $5, $6, now())",
            connection,
            transaction);
        command.Parameters.AddWithValue(Guid.NewGuid());
        command.Parameters.AddWithValue(table);
        command.Parameters.AddWithValue(key);
        command.Parameters.Add(new NpgsqlParameter { Value = (object?)old ?? DBNull.Value, NpgsqlDbType = NpgsqlDbType.Text });
        command.Parameters.AddWithValue(value);
        command.Parameters.AddWithValue(actor);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
