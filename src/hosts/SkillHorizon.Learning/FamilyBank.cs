using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Npgsql;
using NpgsqlTypes;

namespace SkillHorizon.Learning;

public sealed record FamilySummary(
    string FamilyId,
    string SkillCode,
    string SourceSkill,
    string Facet,
    int Level,
    string Format,
    string Title,
    string Status,
    int OpenLimit,
    int Exposure,
    int PoolUsed,
    int PoolTotal,
    string VersionLabel,
    string AuthorName,
    string ReviewerName,
    string StatusLabel);

public sealed record ContentReleaseView(Guid ReleaseId, string ContentVersion, string ImportedBy, DateTimeOffset ImportedAt, int FamilyCount, int InstanceCount, string SkillMap);

public sealed record ImportResult(Guid ReleaseId, string ContentVersion, int Families, int Instances, int Skipped, IReadOnlyList<string> Refused);

public sealed record FamilyPreview(string FamilyId, Guid InstanceId, string Branch, string Platform, string Stem, string Screen, IReadOnlyList<PreviewChoice> Choices, IReadOnlyList<PreviewPanel> Panels, int OpenLimit, JsonElement Probe);

public sealed record PreviewChoice(Guid ChoiceId, string Label, bool Correct);

public sealed record PreviewPanel(string PanelId, string Title, string Body, bool AlwaysShow);

public sealed record FamilyStatisticRow(string FamilyId, int Level, string Branch, int Served, int Right, int MedianSeconds, decimal MeanOpens);

public sealed record ValidatorItem(string FamilyId, string SkillCode, string Stem, string? Outcome, IReadOnlyList<string> OpenedPanels, JsonElement Probe);

/// <summary>
/// ADR-017 and ADR-018. Question families: imported as a signed bundle,
/// served as pre-rendered instances, watched through their statistics.
///
/// A bundle is a zip with manifest.json, manifest.sig (HMAC-SHA256 of the
/// manifest with the zone's content signing key) and one JSON file per
/// family. The manifest lists every file with its SHA-256. Nothing is written
/// unless the signature and every hash match.
/// </summary>
public sealed class FamilyBank
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly JsonSerializerOptions Snake = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    private readonly NpgsqlDataSource _assessment;
    private readonly AssessmentBank _bank;
    private readonly string _signingKey;
    private readonly bool _allowUnapproved;

    public FamilyBank(NpgsqlDataSource assessment, AssessmentBank bank, string signingKey, bool allowUnapproved)
    {
        _assessment = assessment;
        _bank = bank;
        _signingKey = signingKey;
        _allowUnapproved = allowUnapproved;
    }

    public async Task<ImportResult> ImportAsync(
        Stream bundle,
        string bearer,
        string workspace,
        string correlationId,
        string? skillMap,
        CancellationToken cancellationToken)
    {
        await _bank.RequireAuthor(bearer, workspace, correlationId, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(_signingKey))
            throw new InvalidOperationException("This zone has no content signing key, so it cannot import a bundle.");
        var actor = SubjectOf(bearer);
        var map = ParseMap(skillMap);

        using var zip = new ZipArchive(bundle, ZipArchiveMode.Read, leaveOpen: true);
        var manifestEntry = zip.GetEntry("manifest.json") ?? throw new InvalidOperationException("The bundle has no manifest.");
        var signatureEntry = zip.GetEntry("manifest.sig") ?? throw new InvalidOperationException("The bundle is not signed.");
        var manifestBytes = Read(manifestEntry);
        var signature = Encoding.ASCII.GetString(Read(signatureEntry)).Trim();
        var expected = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(_signingKey), manifestBytes));
        if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(expected.ToLowerInvariant()), Encoding.ASCII.GetBytes(signature.ToLowerInvariant())))
            throw new InvalidOperationException("The bundle signature does not match this zone's content key.");
        var manifest = JsonSerializer.Deserialize<Manifest>(manifestBytes, Snake)
            ?? throw new InvalidOperationException("The manifest could not be read.");
        if (manifest.Files is null || manifest.Files.Count == 0)
            throw new InvalidOperationException("The manifest lists no files.");

        var families = new List<BundleFamily>();
        foreach (var file in manifest.Files)
        {
            var entry = zip.GetEntry(file.Path) ?? throw new InvalidOperationException($"The bundle is missing {file.Path}.");
            var bytes = Read(entry);
            var hash = Convert.ToHexString(SHA256.HashData(bytes));
            if (!string.Equals(hash, file.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"{file.Path} does not match its hash in the manifest.");
            families.Add(JsonSerializer.Deserialize<BundleFamily>(bytes, Snake)
                ?? throw new InvalidOperationException($"{file.Path} could not be read."));
        }

        var refused = families
            .Where(family => family.Status != "approved" && !_allowUnapproved)
            .Select(family => $"{family.FamilyId} ({family.Status})")
            .ToList();
        if (refused.Count > 0)
            throw new InvalidOperationException("Families that are not approved are refused: " + string.Join(", ", refused));

        var manifestHash = Convert.ToHexString(SHA256.HashData(manifestBytes));
        var releaseId = Guid.NewGuid();
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (var exists = new NpgsqlCommand("SELECT 1 FROM assessment.content_release WHERE manifest_sha256 = $1", connection, transaction))
        {
            exists.Parameters.AddWithValue(manifestHash);
            if (await exists.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null)
                throw new InvalidOperationException("That bundle is already imported.");
        }

        var instanceCount = families.Sum(family => family.Instances?.Count ?? 0);
        await using (var release = new NpgsqlCommand(
            """
            INSERT INTO assessment.content_release (
                release_id, content_version, manifest_sha256, imported_by, imported_at, family_count, instance_count, skill_map)
            VALUES ($1, $2, $3, $4, now(), $5, $6, $7::jsonb)
            """,
            connection,
            transaction))
        {
            release.Parameters.AddWithValue(releaseId);
            release.Parameters.AddWithValue(manifest.ContentVersion ?? "unversioned");
            release.Parameters.AddWithValue(manifestHash);
            release.Parameters.AddWithValue(actor);
            release.Parameters.AddWithValue(families.Count);
            release.Parameters.AddWithValue(instanceCount);
            release.Parameters.AddWithValue(JsonSerializer.Serialize(map));
            await release.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        foreach (var family in families)
        {
            var skill = map.TryGetValue(family.Skill, out var mapped) ? mapped : family.Skill;
            await using (var upsert = new NpgsqlCommand(
                """
                INSERT INTO assessment.family (
                    family_id, skill_code, source_skill, facet, level, format, family_type, title, open_limit, status, release_id)
                VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, 'approved', $10)
                ON CONFLICT (family_id) DO UPDATE SET
                    skill_code = EXCLUDED.skill_code, facet = EXCLUDED.facet, level = EXCLUDED.level,
                    format = EXCLUDED.format, family_type = EXCLUDED.family_type, title = EXCLUDED.title,
                    open_limit = EXCLUDED.open_limit, release_id = EXCLUDED.release_id
                """,
                connection,
                transaction))
            {
                upsert.Parameters.AddWithValue(family.FamilyId);
                upsert.Parameters.AddWithValue(skill.ToLowerInvariant());
                upsert.Parameters.AddWithValue(family.Skill);
                upsert.Parameters.AddWithValue(family.Facet);
                upsert.Parameters.AddWithValue(family.Level);
                upsert.Parameters.AddWithValue(family.Format == "hands_on" ? "hands_on" : "standard");
                upsert.Parameters.AddWithValue(family.Type);
                upsert.Parameters.AddWithValue(family.Title);
                upsert.Parameters.AddWithValue(family.OpenLimit);
                upsert.Parameters.AddWithValue(releaseId);
                await upsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            var record = family.Record ?? new BundleRecord();
            await using (var version = new NpgsqlCommand(
                """
                INSERT INTO assessment.family_version (
                    family_id, version_label, content_hash, author_name, reviewer_name, rubric_reference, status_label, history, release_id)
                VALUES ($1, $2, $3, $4, $5, $6, $7, $8::jsonb, $9)
                ON CONFLICT (family_id, version_label) DO NOTHING
                """,
                connection,
                transaction))
            {
                version.Parameters.AddWithValue(family.FamilyId);
                version.Parameters.AddWithValue(family.VersionLabel ?? "v1");
                version.Parameters.AddWithValue(family.ContentHash ?? "");
                version.Parameters.AddWithValue(record.Author ?? "Not recorded");
                version.Parameters.AddWithValue(record.Reviewer ?? "Not recorded");
                version.Parameters.AddWithValue(record.RubricReference ?? $"{family.FamilyId}-probe");
                version.Parameters.AddWithValue(family.Status == "approved" ? "Live" : $"Not approved ({family.Status})");
                version.Parameters.AddWithValue(JsonSerializer.Serialize(record.History ?? []));
                version.Parameters.AddWithValue(releaseId);
                await version.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        // Instances go in through COPY into a staging table, then once into the
        // pool, so a release of tens of thousands of versions imports in seconds.
        await using (var stage = new NpgsqlCommand(
            """
            CREATE TEMP TABLE instance_stage (LIKE assessment.instance INCLUDING DEFAULTS) ON COMMIT DROP
            """,
            connection,
            transaction))
        {
            await stage.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await using (var writer = await connection.BeginBinaryImportAsync(
            """
            COPY instance_stage (instance_id, family_id, version_label, content_hash, branch, platform, stem, screen,
                                 choices, correct_choice, panels, probe, release_id) FROM STDIN (FORMAT BINARY)
            """,
            cancellationToken).ConfigureAwait(false))
        {
            foreach (var family in families)
            {
                foreach (var instance in family.Instances ?? [])
                {
                    if (instance.Choices.Count(choice => choice.ChoiceId == instance.CorrectChoice) != 1)
                        throw new InvalidOperationException($"{family.FamilyId} has an instance whose key is not one of its choices.");
                    await writer.StartRowAsync(cancellationToken).ConfigureAwait(false);
                    await writer.WriteAsync(instance.InstanceId, NpgsqlDbType.Uuid, cancellationToken).ConfigureAwait(false);
                    await writer.WriteAsync(family.FamilyId, NpgsqlDbType.Text, cancellationToken).ConfigureAwait(false);
                    await writer.WriteAsync(family.VersionLabel ?? "v1", NpgsqlDbType.Text, cancellationToken).ConfigureAwait(false);
                    await writer.WriteAsync(instance.ContentHash, NpgsqlDbType.Text, cancellationToken).ConfigureAwait(false);
                    await writer.WriteAsync(instance.Branch, NpgsqlDbType.Text, cancellationToken).ConfigureAwait(false);
                    await writer.WriteAsync(instance.Platform, NpgsqlDbType.Text, cancellationToken).ConfigureAwait(false);
                    await writer.WriteAsync(instance.Stem, NpgsqlDbType.Text, cancellationToken).ConfigureAwait(false);
                    await writer.WriteAsync(instance.Screen ?? "", NpgsqlDbType.Text, cancellationToken).ConfigureAwait(false);
                    await writer.WriteAsync(JsonSerializer.Serialize(instance.Choices.Select(choice => new { choiceId = choice.ChoiceId, label = choice.Label })), NpgsqlDbType.Jsonb, cancellationToken).ConfigureAwait(false);
                    await writer.WriteAsync(instance.CorrectChoice, NpgsqlDbType.Uuid, cancellationToken).ConfigureAwait(false);
                    await writer.WriteAsync(JsonSerializer.Serialize(instance.Panels.Select(panel => new { id = panel.Id, title = panel.Title, body = panel.Body, alwaysShow = panel.AlwaysShow })), NpgsqlDbType.Jsonb, cancellationToken).ConfigureAwait(false);
                    await writer.WriteAsync(instance.Probe.GetRawText(), NpgsqlDbType.Jsonb, cancellationToken).ConfigureAwait(false);
                    await writer.WriteAsync(releaseId, NpgsqlDbType.Uuid, cancellationToken).ConfigureAwait(false);
                }
            }

            await writer.CompleteAsync(cancellationToken).ConfigureAwait(false);
        }

        int inserted;
        await using (var move = new NpgsqlCommand(
            """
            INSERT INTO assessment.instance (instance_id, family_id, version_label, content_hash, branch, platform, stem, screen,
                                             choices, correct_choice, panels, probe, release_id)
            SELECT instance_id, family_id, version_label, content_hash, branch, platform, stem, screen,
                   choices, correct_choice, panels, probe, release_id
            FROM instance_stage
            ON CONFLICT DO NOTHING
            """,
            connection,
            transaction))
        {
            inserted = await move.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        var followUps = await ImportFollowUps(connection, transaction, families, cancellationToken).ConfigureAwait(false);

        await Audit(connection, transaction, actor, "content.imported", releaseId.ToString(), new
        {
            contentVersion = manifest.ContentVersion,
            manifestSha256 = manifestHash,
            families = families.Count,
            instances = inserted,
            skipped = instanceCount - inserted,
            followUpFamilies = followUps.Families,
            optionsMapped = followUps.OptionsMapped,
            skillMap = map,
            unapproved = families.Count(family => family.Status != "approved")
        }, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new ImportResult(releaseId, manifest.ContentVersion ?? "unversioned", families.Count, inserted, instanceCount - inserted, []);
    }

    public async Task<(IReadOnlyList<FamilySummary> Families, IReadOnlyList<ContentReleaseView> Releases)> ListAsync(
        string bearer, string workspace, string correlationId, CancellationToken cancellationToken)
    {
        await _bank.RequireAuthor(bearer, workspace, correlationId, cancellationToken).ConfigureAwait(false);
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var families = new List<FamilySummary>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT family.family_id, family.skill_code, family.source_skill, family.facet, family.level, family.format, family.title,
                   family.status, family.open_limit, (SELECT count(*) FROM assessment.subject_family AS shown WHERE shown.family_id = family.family_id)::int,
                   COALESCE(pool.used, 0), COALESCE(pool.total, 0),
                   version.version_label, version.author_name, version.reviewer_name, version.status_label
            FROM assessment.family AS family
            LEFT JOIN LATERAL (
                SELECT count(*) FILTER (WHERE served_at IS NOT NULL)::int AS used, count(*)::int AS total
                FROM assessment.instance WHERE instance.family_id = family.family_id) AS pool ON true
            LEFT JOIN LATERAL (
                SELECT * FROM assessment.family_version AS v WHERE v.family_id = family.family_id
                ORDER BY v.version_label DESC LIMIT 1) AS version ON true
            ORDER BY family.level, family.family_id
            """,
            connection))
        {
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                families.Add(new FamilySummary(
                    reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetInt32(4),
                    reader.GetString(5), reader.GetString(6), reader.GetString(7), reader.GetInt32(8), reader.GetInt32(9),
                    reader.GetInt32(10), reader.GetInt32(11),
                    reader.IsDBNull(12) ? "" : reader.GetString(12),
                    reader.IsDBNull(13) ? "" : reader.GetString(13),
                    reader.IsDBNull(14) ? "" : reader.GetString(14),
                    reader.IsDBNull(15) ? "" : reader.GetString(15)));
            }
        }

        var releases = new List<ContentReleaseView>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT release_id, content_version, imported_by, imported_at, family_count, instance_count, skill_map::text
            FROM assessment.content_release ORDER BY imported_at DESC
            """,
            connection))
        {
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                releases.Add(new ContentReleaseView(reader.GetGuid(0), reader.GetString(1), reader.GetString(2),
                    reader.GetFieldValue<DateTimeOffset>(3), reader.GetInt32(4), reader.GetInt32(5), reader.GetString(6)));
            }
        }

        return (families, releases);
    }

    /// <summary>
    /// Shows one version to an author, with its key. That version is taken out
    /// of the pool, so nobody who sits the assessment can be served it.
    /// </summary>
    public async Task<FamilyPreview> PreviewAsync(string familyId, string bearer, string workspace, string correlationId, CancellationToken cancellationToken)
    {
        await _bank.RequireAuthor(bearer, workspace, correlationId, cancellationToken).ConfigureAwait(false);
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            UPDATE assessment.instance AS instance SET served_at = now()
            FROM assessment.family AS family
            WHERE instance.instance_id = (
                SELECT instance_id FROM assessment.instance WHERE family_id = $1 AND served_at IS NULL
                ORDER BY instance_id LIMIT 1 FOR UPDATE SKIP LOCKED)
              AND family.family_id = instance.family_id
            RETURNING instance.instance_id, instance.branch, instance.platform, instance.stem, instance.screen,
                      instance.choices::text, instance.correct_choice, instance.panels::text, instance.probe::text, family.open_limit
            """,
            connection);
        command.Parameters.AddWithValue(familyId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("That family has no unused version left to preview.");
        var correct = reader.GetGuid(6);
        var choices = (JsonSerializer.Deserialize<List<SittingChoice>>(reader.GetString(5), Json) ?? [])
            .Select(choice => new PreviewChoice(choice.ChoiceId, choice.Label, choice.ChoiceId == correct)).ToList();
        var panels = (JsonSerializer.Deserialize<List<StoredPanel>>(reader.GetString(7), Json) ?? [])
            .Select(panel => new PreviewPanel(panel.Id, panel.Title, panel.Body, panel.AlwaysShow)).ToList();
        using var probe = JsonDocument.Parse(reader.GetString(8));
        return new FamilyPreview(familyId, reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4),
            choices, panels, reader.GetInt32(9), probe.RootElement.Clone());
    }

    public async Task RetireAsync(string familyId, string bearer, string workspace, string correlationId, CancellationToken cancellationToken)
    {
        await _bank.RequireAuthor(bearer, workspace, correlationId, cancellationToken).ConfigureAwait(false);
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (var command = new NpgsqlCommand(
            "UPDATE assessment.family SET status = 'retired', retired_at = now() WHERE family_id = $1 AND status = 'approved'",
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(familyId);
            if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0)
                throw new InvalidOperationException("That family is not live.");
        }

        await Audit(connection, transaction, SubjectOf(bearer), "family.retired", familyId, new { familyId }, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>19.7. Right-answer rate per branch, time taken and panel opens, kept as a snapshot.</summary>
    public async Task<IReadOnlyList<FamilyStatisticRow>> SnapshotAsync(string bearer, string workspace, string correlationId, CancellationToken cancellationToken)
    {
        await _bank.RequireAuthor(bearer, workspace, correlationId, cancellationToken).ConfigureAwait(false);
        var snapshotId = Guid.NewGuid();
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using (var insert = new NpgsqlCommand(
            """
            INSERT INTO assessment.family_statistic (snapshot_id, family_id, branch, served_count, right_count, median_seconds, mean_opens, as_of)
            SELECT $1, instance.family_id, instance.branch,
                   count(*)::int,
                   count(*) FILTER (WHERE served.outcome = 'right')::int,
                   COALESCE(percentile_disc(0.5) WITHIN GROUP (ORDER BY served.seconds), 0)::int,
                   COALESCE(avg(COALESCE(opens.opened, 0)), 0),
                   now()
            FROM assessment.served AS served
            JOIN assessment.instance AS instance ON instance.instance_id = served.instance_id
            LEFT JOIN (
                SELECT served_id, count(*) AS opened FROM assessment.panel_open GROUP BY served_id) AS opens
                ON opens.served_id = served.served_id
            WHERE served.closed_at IS NOT NULL AND served.outcome <> 'voided'
            GROUP BY instance.family_id, instance.branch
            """,
            connection))
        {
            insert.Parameters.AddWithValue(snapshotId);
            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        return await Statistics(connection, snapshotId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<FamilyStatisticRow>> LatestStatisticsAsync(string bearer, string workspace, string correlationId, CancellationToken cancellationToken)
    {
        await _bank.RequireAuthor(bearer, workspace, correlationId, cancellationToken).ConfigureAwait(false);
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var latest = new NpgsqlCommand("SELECT snapshot_id FROM assessment.family_statistic ORDER BY as_of DESC LIMIT 1", connection);
        return await latest.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is Guid snapshotId
            ? await Statistics(connection, snapshotId, cancellationToken).ConfigureAwait(false)
            : [];
    }

    /// <summary>
    /// 19.6. For a validator: what a person was served in a sitting, which
    /// evidence they opened, and the probe to ask them. The answer key is not here.
    /// </summary>
    public async Task<IReadOnlyList<ValidatorItem>> ValidatorViewAsync(Guid sittingId, string bearer, string workspace, string correlationId, CancellationToken cancellationToken)
    {
        await _bank.RequireAuthor(bearer, workspace, correlationId, cancellationToken).ConfigureAwait(false);
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT instance.family_id, served.skill_code, instance.stem, served.outcome,
                   COALESCE((SELECT array_agg(opened.panel_id ORDER BY opened.opened_at) FROM assessment.panel_open AS opened WHERE opened.served_id = served.served_id), '{}'),
                   instance.probe::text
            FROM assessment.served AS served
            JOIN assessment.instance AS instance ON instance.instance_id = served.instance_id
            WHERE served.sitting_id = $1
            ORDER BY served.served_at
            """,
            connection);
        command.Parameters.AddWithValue(sittingId);
        var rows = new List<ValidatorItem>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            using var probe = JsonDocument.Parse(reader.GetString(5));
            var outcome = reader.IsDBNull(3) ? null : reader.GetString(3);
            rows.Add(new ValidatorItem(reader.GetString(0), reader.GetString(1), reader.GetString(2),
                outcome is "voided" ? "set aside" : outcome is null ? "open" : "answered",
                reader.GetFieldValue<string[]>(4), probe.RootElement.Clone()));
        }

        return rows;
    }

    private static async Task<IReadOnlyList<FamilyStatisticRow>> Statistics(NpgsqlConnection connection, Guid snapshotId, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT statistic.family_id, family.level, statistic.branch, statistic.served_count, statistic.right_count,
                   statistic.median_seconds, round(statistic.mean_opens, 2)
            FROM assessment.family_statistic AS statistic
            JOIN assessment.family AS family ON family.family_id = statistic.family_id
            WHERE statistic.snapshot_id = $1
            ORDER BY family.level, statistic.family_id, statistic.branch
            """,
            connection);
        command.Parameters.AddWithValue(snapshotId);
        var rows = new List<FamilyStatisticRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new FamilyStatisticRow(reader.GetString(0), reader.GetInt32(1), reader.GetString(2), reader.GetInt32(3),
                reader.GetInt32(4), reader.GetInt32(5), reader.GetDecimal(6)));
        }

        return rows;
    }

    /// <summary>
    /// Fills the follow-up tables from the bundle. Structure (branches, which option is right
    /// where, which choice is which option) always follows the bundle. Content (reasons, checks,
    /// proof question, weak check) only fills what is empty, so an edit made in Studio is kept.
    /// </summary>
    private static async Task<(int Families, int OptionsMapped)> ImportFollowUps(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        IReadOnlyList<BundleFamily> families,
        CancellationToken cancellationToken)
    {
        foreach (var family in families)
        {
            foreach (var text in FollowUpTexts(family))
                if (text.Contains('{', StringComparison.Ordinal))
                    throw new InvalidOperationException($"{family.FamilyId} has follow-up text with a placeholder; follow-up text is the same on every platform.");
        }

        var switched = 0;
        foreach (var family in families)
        {
            var followUp = family.Followup;
            foreach (var branch in family.Branches ?? [])
            {
                string? check = null;
                followUp?.Proof?.TryGetValue(branch.Id, out check);
                await using var upsert = new NpgsqlCommand(
                    """
                    INSERT INTO assessment.family_branch (family_id, branch, label, correct_option, check_text)
                    VALUES ($1, $2, $3, $4, $5)
                    ON CONFLICT (family_id, branch) DO UPDATE SET
                        label = EXCLUDED.label,
                        correct_option = EXCLUDED.correct_option,
                        check_text = COALESCE(NULLIF(assessment.family_branch.check_text, ''), EXCLUDED.check_text)
                    """,
                    connection,
                    transaction);
                upsert.Parameters.AddWithValue(family.FamilyId);
                upsert.Parameters.AddWithValue(branch.Id);
                upsert.Parameters.AddWithValue(branch.Label);
                upsert.Parameters.AddWithValue(branch.Correct);
                upsert.Parameters.Add(new NpgsqlParameter { Value = (object?)check ?? DBNull.Value, NpgsqlDbType = NpgsqlDbType.Text });
                await upsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            foreach (var key in (family.Options ?? []).Union(followUp?.Belief?.Keys ?? Enumerable.Empty<string>()))
            {
                string? belief = null;
                followUp?.Belief?.TryGetValue(key, out belief);
                await using var upsert = new NpgsqlCommand(
                    """
                    INSERT INTO assessment.family_option (family_id, option_key, reason)
                    VALUES ($1, $2, $3)
                    ON CONFLICT (family_id, option_key) DO UPDATE SET
                        reason = COALESCE(NULLIF(assessment.family_option.reason, ''), EXCLUDED.reason)
                    """,
                    connection,
                    transaction);
                upsert.Parameters.AddWithValue(family.FamilyId);
                upsert.Parameters.AddWithValue(key);
                upsert.Parameters.Add(new NpgsqlParameter { Value = (object?)belief ?? DBNull.Value, NpgsqlDbType = NpgsqlDbType.Text });
                await upsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            if (followUp is null)
                continue;
            switched++;
            await using (var upsert = new NpgsqlCommand(
                """
                INSERT INTO assessment.followup_family (family_id, enabled, proof_question, weak_check)
                VALUES ($1, true, $2, $3)
                ON CONFLICT (family_id) DO UPDATE SET
                    proof_question = COALESCE(NULLIF(assessment.followup_family.proof_question, ''), EXCLUDED.proof_question),
                    weak_check = COALESCE(NULLIF(assessment.followup_family.weak_check, ''), EXCLUDED.weak_check)
                """,
                connection,
                transaction))
            {
                upsert.Parameters.AddWithValue(family.FamilyId);
                upsert.Parameters.Add(new NpgsqlParameter { Value = (object?)followUp.ProofQuestion ?? DBNull.Value, NpgsqlDbType = NpgsqlDbType.Text });
                upsert.Parameters.Add(new NpgsqlParameter { Value = (object?)followUp.Weak ?? DBNull.Value, NpgsqlDbType = NpgsqlDbType.Text });
                await upsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        // Which family option each choice is. Versions already in the pool keep their choice ids,
        // so the match is on the version's content hash and the choice's label.
        await using (var stage = new NpgsqlCommand(
            "CREATE TEMP TABLE option_stage (content_hash text NOT NULL, label text NOT NULL, option_key text NOT NULL) ON COMMIT DROP",
            connection,
            transaction))
        {
            await stage.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await using (var writer = await connection.BeginBinaryImportAsync(
            "COPY option_stage (content_hash, label, option_key) FROM STDIN (FORMAT BINARY)",
            cancellationToken).ConfigureAwait(false))
        {
            foreach (var family in families)
            {
                foreach (var instance in family.Instances ?? [])
                {
                    foreach (var choice in instance.Choices.Where(choice => !string.IsNullOrEmpty(choice.OptionKey)))
                    {
                        await writer.StartRowAsync(cancellationToken).ConfigureAwait(false);
                        await writer.WriteAsync(instance.ContentHash, NpgsqlDbType.Text, cancellationToken).ConfigureAwait(false);
                        await writer.WriteAsync(choice.Label, NpgsqlDbType.Text, cancellationToken).ConfigureAwait(false);
                        await writer.WriteAsync(choice.OptionKey!, NpgsqlDbType.Text, cancellationToken).ConfigureAwait(false);
                    }
                }
            }

            await writer.CompleteAsync(cancellationToken).ConfigureAwait(false);
        }

        await using var map = new NpgsqlCommand(
            """
            INSERT INTO assessment.instance_option (instance_id, choice_id, option_key)
            SELECT instance.instance_id, (choice ->> 'choiceId')::uuid, stage.option_key
            FROM option_stage AS stage
            JOIN assessment.instance AS instance ON instance.content_hash = stage.content_hash
            CROSS JOIN LATERAL jsonb_array_elements(instance.choices) AS choice
            WHERE choice ->> 'label' = stage.label
            ON CONFLICT (instance_id, choice_id) DO UPDATE SET option_key = EXCLUDED.option_key
            """,
            connection,
            transaction);
        var mapped = await map.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return (switched, mapped);
    }

    private static IEnumerable<string> FollowUpTexts(BundleFamily family)
    {
        var followUp = family.Followup;
        if (followUp is null)
            yield break;
        foreach (var text in (followUp.Belief?.Values ?? Enumerable.Empty<string>()).Concat(followUp.Proof?.Values ?? Enumerable.Empty<string>()))
            yield return text;
        if (followUp.ProofQuestion is { } question)
            yield return question;
        if (followUp.Weak is { } weak)
            yield return weak;
        foreach (var branch in family.Branches ?? [])
            yield return branch.Label;
    }

    private static async Task Audit(NpgsqlConnection connection, NpgsqlTransaction transaction, string actor, string action, string target, object detail, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO assessment.content_audit (audit_id, actor_id, action, target, detail, recorded_at)
            VALUES ($1, $2, $3, $4, $5::jsonb, now())
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(Guid.NewGuid());
        command.Parameters.AddWithValue(actor);
        command.Parameters.AddWithValue(action);
        command.Parameters.AddWithValue(target);
        command.Parameters.AddWithValue(JsonSerializer.Serialize(detail, Json));
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>"C-01:e-01,C-02:e-02" maps a bundle's skill codes onto this zone's benchmark skills.</summary>
    private static Dictionary<string, string> ParseMap(string? raw)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in (raw ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = pair.Split(':', StringSplitOptions.TrimEntries);
            if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0)
                throw new InvalidOperationException("A skill map is from:to pairs separated by commas.");
            map[parts[0]] = parts[1];
        }

        return map;
    }

    /// <summary>The subject of a bearer core has already accepted, for the audit row.</summary>
    internal static string SubjectOf(string bearer)
    {
        try
        {
            var parts = bearer.Split('.');
            if (parts.Length < 2)
                return "unknown";
            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
            using var document = JsonDocument.Parse(Convert.FromBase64String(payload));
            return document.RootElement.TryGetProperty("sub", out var sub) ? sub.GetString() ?? "unknown" : "unknown";
        }
        catch (Exception exception) when (exception is FormatException or JsonException)
        {
            return "unknown";
        }
    }

    private static byte[] Read(ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    private sealed record StoredPanel(string Id, string Title, string Body, bool AlwaysShow);

    private sealed class Manifest
    {
        public string? ContentVersion { get; set; }

        public List<ManifestFile>? Files { get; set; }
    }

    private sealed class ManifestFile
    {
        public string Path { get; set; } = "";

        public string Sha256 { get; set; } = "";
    }

    private sealed class BundleFamily
    {
        public string FamilyId { get; set; } = "";

        public string Skill { get; set; } = "";

        public string Facet { get; set; } = "";

        public int Level { get; set; }

        public string Format { get; set; } = "standard";

        public string Type { get; set; } = "";

        public string Title { get; set; } = "";

        public int OpenLimit { get; set; }

        public string Status { get; set; } = "";

        public string? VersionLabel { get; set; }

        public string? ContentHash { get; set; }

        public BundleRecord? Record { get; set; }

        public List<BundleInstance>? Instances { get; set; }

        public List<BundleBranch>? Branches { get; set; }

        public List<string>? Options { get; set; }

        public BundleFollowUp? Followup { get; set; }
    }

    private sealed class BundleBranch
    {
        public string Id { get; set; } = "";

        public string Label { get; set; } = "";

        public string Correct { get; set; } = "";
    }

    /// <summary>The first load of follow-up content. After import L&amp;D edit it in Studio.</summary>
    private sealed class BundleFollowUp
    {
        public Dictionary<string, string>? Belief { get; set; }

        public string? ProofQuestion { get; set; }

        public Dictionary<string, string>? Proof { get; set; }

        public string? Weak { get; set; }
    }

    private sealed class BundleRecord
    {
        public string? Author { get; set; }

        public string? Reviewer { get; set; }

        public string? RubricReference { get; set; }

        public List<JsonElement>? History { get; set; }
    }

    private sealed class BundleInstance
    {
        public Guid InstanceId { get; set; }

        public string ContentHash { get; set; } = "";

        public string Branch { get; set; } = "";

        public string Platform { get; set; } = "";

        public string Stem { get; set; } = "";

        public string? Screen { get; set; }

        public List<BundleChoice> Choices { get; set; } = [];

        public Guid CorrectChoice { get; set; }

        public List<BundlePanel> Panels { get; set; } = [];

        public JsonElement Probe { get; set; }
    }

    private sealed class BundleChoice
    {
        public Guid ChoiceId { get; set; }

        public string Label { get; set; } = "";

        public string? OptionKey { get; set; }
    }

    private sealed class BundlePanel
    {
        public string Id { get; set; } = "";

        public string Title { get; set; } = "";

        public string Body { get; set; } = "";

        public bool AlwaysShow { get; set; }
    }
}
