using System.Text.Json;
using Npgsql;

namespace SkillHorizon.JobRoles;

public sealed partial class PostgresJobRoles : IJobRoles
{
    private readonly NpgsqlDataSource _dataSource;

    public PostgresJobRoles(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<RoleList> ListAsync(string? status, string? competency, string? query, CancellationToken cancellationToken)
    {
        await EnsureLifecycleBackfillAsync(cancellationToken).ConfigureAwait(false);
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var families = await LoadLatestAsync(connection, null, cancellationToken).ConfigureAwait(false);
        var wanted = DisplayStatus(status);
        var competencyFilter = competency?.Trim() ?? "";
        var needle = query?.Trim() ?? "";
        var items = families.Where(family => Matches(family, wanted, competencyFilter, needle)).ToList();
        return new RoleList(items);
    }

    public async Task<RoleDetail> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await LoadDetailAsync(connection, null, id, cancellationToken).ConfigureAwait(false);
    }

    public async Task<RoleSaveResult> CreateAsync(RoleWrite write, string actor, CancellationToken cancellationToken)
    {
        var draft = Normalize(write, requireVersion: false);
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        if (await ScalarAsync(connection, transaction, "SELECT 1 FROM job_roles.role_family WHERE code = $1", cancellationToken, draft.Code) is not null)
            throw Conflict($"A role with code {draft.Code} already exists.");
        var id = Guid.NewGuid();
        await InsertFamilyAsync(connection, transaction, id, draft, 1, "Draft", null, actor, cancellationToken).ConfigureAwait(false);
        var validation = await InspectAsync(connection, transaction, draft, cancellationToken).ConfigureAwait(false);
        await EventAsync(connection, transaction, id, null, "create", null, "Draft", actor, null, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new RoleSaveResult(id, 1, "Draft", validation);
    }

    public async Task<RoleSaveResult> UpdateAsync(Guid id, RoleWrite write, string actor, CancellationToken cancellationToken)
    {
        var draft = Normalize(write, requireVersion: true);
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var current = await FamilyHeadAsync(connection, transaction, id, cancellationToken).ConfigureAwait(false);
        if (current.Version != draft.Version)
            throw Conflict("The role changed. Reload it and save again.");
        if (current.Code != draft.Code)
            throw Bad("The role code cannot change.");
        RoleSaveResult result;
        if (current.Status == "Active")
        {
            if (await ScalarAsync(connection, transaction, "SELECT 1 FROM job_roles.role_family WHERE code = $1 AND status = 'Draft'", cancellationToken, draft.Code) is not null)
                throw Conflict("A draft of this role is already open.");
            var version = current.Version + 1;
            var next = Guid.NewGuid();
            await InsertFamilyAsync(connection, transaction, next, draft, version, "Draft", id, actor, cancellationToken).ConfigureAwait(false);
            await EventAsync(connection, transaction, next, null, "new_version", "Active", "Draft", actor, null, cancellationToken).ConfigureAwait(false);
            var validation = await InspectAsync(connection, transaction, draft, cancellationToken).ConfigureAwait(false);
            result = new RoleSaveResult(next, version, "Draft", validation);
        }
        else if (current.Status == "Draft")
        {
            await ReplaceDraftAsync(connection, transaction, id, draft, cancellationToken).ConfigureAwait(false);
            await EventAsync(connection, transaction, id, null, "edit", "Draft", "Draft", actor, null, cancellationToken).ConfigureAwait(false);
            var validation = await InspectAsync(connection, transaction, draft, cancellationToken).ConfigureAwait(false);
            result = new RoleSaveResult(id, current.Version, "Draft", validation);
        }
        else
        {
            throw Conflict("A retired role cannot be edited.");
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return result;
    }

    public async Task<SubmitResult> SubmitAsync(Guid id, IReadOnlyList<Guid> variantIds, string? comment, string actor, CancellationToken cancellationToken)
    {
        if (variantIds.Count == 0)
            throw Bad("Choose at least one competency variant to submit.");
        await EnsureLifecycleBackfillAsync(cancellationToken).ConfigureAwait(false);
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var versionIds = new List<Guid>();
        foreach (var variantId in variantIds.Distinct())
        {
            var versionId = await ScalarAsync(connection, null,
                "SELECT COALESCE(working_version_id, (SELECT variant_version_id FROM job_roles.variant_version WHERE variant_id = $1 ORDER BY version_number DESC LIMIT 1)) FROM job_roles.role_variant WHERE variant_id = $1",
                cancellationToken,
                variantId) as Guid?;
            if (versionId is null)
                throw Missing("That competency variant is not on this role.");
            versionIds.Add(versionId.Value);
        }

        return await SubmitVersionsAsync(versionIds, comment, actor, cancellationToken).ConfigureAwait(false);
    }

    public async Task<VariantStatusResult> DecideAsync(Guid variantId, string decision, string? comment, string actor, CancellationToken cancellationToken)
    {
        var normalized = decision.Trim().ToLowerInvariant();
        var approve = normalized is "approve" or "approved";
        var approveWithComments = normalized is "approve_with_comments";
        var changes = normalized is "reject" or "changes_requested" or "changes-requested";
        if (!approve && !approveWithComments && !changes)
            throw Bad("Decision must be approve, approve_with_comments, or changes_requested.");
        if (changes && string.IsNullOrWhiteSpace(comment))
            throw Bad("Requesting changes needs a comment.");
        await EnsureLifecycleBackfillAsync(cancellationToken).ConfigureAwait(false);
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var head = await VariantHeadAsync(connection, transaction, variantId, cancellationToken).ConfigureAwait(false);
        if (await ScalarAsync(connection, transaction, "SELECT working_version_id FROM job_roles.role_variant WHERE variant_id = $1", cancellationToken, variantId) is not Guid workingVersionId)
            throw Conflict("No working version is in review for this competency.");
        var version = await VersionHeadAsync(connection, transaction, workingVersionId, cancellationToken).ConfigureAwait(false);
        if (version.Status != "in_review")
            throw Conflict("Only a variant that is in review can be decided.");
        if (!await LeadOwnsAsync(connection, transaction, actor, head.Competency, cancellationToken).ConfigureAwait(false))
            throw Denied("This competency variant belongs to another competency lead.");
        var detail = await LoadDetailAsync(connection, transaction, head.FamilyId, cancellationToken).ConfigureAwait(false);
        var variant = detail.Variants.Single(v => v.Id == variantId);
        JobRoleRules.RequireClear(await ValidateVariantAsync(connection, transaction, detail, variant, cancellationToken).ConfigureAwait(false), "Approve");
        var requestStatus = changes ? "changes_requested" : approveWithComments ? "approved_with_comments" : "approved";
        var newVersionStatus = changes ? "changes_requested" : "approved";
        await ExecuteAsync(
            connection,
            transaction,
            """
            UPDATE job_roles.review_request
            SET status = $2, decision_note = $3, decided_by = $4, decided_at = now()
            WHERE variant_version_id = $1 AND status = 'open'
            """,
            cancellationToken,
            workingVersionId,
            requestStatus,
            comment ?? "",
            actor).ConfigureAwait(false);
        if (changes && !string.IsNullOrWhiteSpace(comment))
        {
            await ExecuteAsync(
                connection,
                transaction,
                """
                INSERT INTO job_roles.review_comment (review_comment_id, review_request_id, author_id, comment_type, comment_text, status)
                SELECT $1, review_request_id, $2, 'general', $3, 'open'
                FROM job_roles.review_request
                WHERE variant_version_id = $4 AND round_number = (SELECT MAX(round_number) FROM job_roles.review_request WHERE variant_version_id = $4)
                LIMIT 1
                """,
                cancellationToken,
                Guid.NewGuid(),
                actor,
                comment!,
                workingVersionId).ConfigureAwait(false);
        }

        if (newVersionStatus == "approved")
        {
            await ExecuteAsync(
                connection,
                transaction,
                """
                UPDATE job_roles.variant_version
                SET status = 'approved', approved_by = $2, approved_at = now()
                WHERE variant_version_id = $1
                """,
                cancellationToken,
                workingVersionId,
                actor).ConfigureAwait(false);
            await LogStatusAsync(connection, transaction, workingVersionId, "in_review", "approved", actor, comment ?? requestStatus, cancellationToken).ConfigureAwait(false);
            await ExecuteAsync(connection, transaction, "UPDATE job_roles.role_variant SET status = 'Approved', approved_by = $2, approved_at = now() WHERE variant_id = $1", cancellationToken, variantId, actor).ConfigureAwait(false);
        }
        else
        {
            await TransitionVersionAsync(connection, transaction, workingVersionId, "in_review", newVersionStatus, actor, comment ?? requestStatus, cancellationToken).ConfigureAwait(false);
            await ExecuteAsync(connection, transaction, "UPDATE job_roles.role_variant SET status = 'Draft' WHERE variant_id = $1", cancellationToken, variantId).ConfigureAwait(false);
        }

        await EventAsync(connection, transaction, head.FamilyId, variantId, changes ? "reject" : "approve", "Submitted", newVersionStatus, actor, comment, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new VariantStatusResult(variantId, changes ? "Changes requested" : "Approved");
    }

    public async Task<BulkDecideResult> DecideBulkAsync(IReadOnlyList<Guid> variantIds, string decision, string? comment, string actor, CancellationToken cancellationToken)
    {
        if (variantIds.Count == 0)
            throw Bad("Choose at least one role to approve.");
        var approved = 0;
        var errors = new List<string>();
        foreach (var id in variantIds.Distinct())
        {
            try
            {
                var result = await DecideAsync(id, decision, comment, actor, cancellationToken).ConfigureAwait(false);
                if (result.Status is "Approved" or "Changes requested")
                    approved++;
            }
            catch (JobRoleException exception)
            {
                errors.Add($"{id}: {exception.Message}");
            }
            catch (InvalidOperationException exception)
            {
                errors.Add($"{id}: {exception.Message}");
            }
        }

        return new BulkDecideResult(approved, variantIds.Count - approved - errors.Count, errors);
    }

    public async Task<ActivateResult> ActivateAsync(Guid variantId, DateOnly effectiveFrom, string actor, CancellationToken cancellationToken)
    {
        await EnsureLifecycleBackfillAsync(cancellationToken).ConfigureAwait(false);
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        if (await ScalarAsync(connection, null,
            """
            SELECT variant_version_id FROM job_roles.variant_version
            WHERE variant_id = $1 AND status = 'approved'
            ORDER BY version_number DESC
            LIMIT 1
            """,
            cancellationToken,
            variantId) is not Guid approvedVersionId)
            throw Conflict("Only an approved variant can be activated.");
        await ActivateVersionAsync(approvedVersionId, effectiveFrom, actor, cancellationToken).ConfigureAwait(false);
        var status = effectiveFrom > DateOnly.FromDateTime(DateTime.UtcNow) ? "Scheduled" : "Active";
        return new ActivateResult(variantId, status, effectiveFrom, 0);
    }

    public async Task<AssignmentResult> AssignAsync(AssignmentWrite write, string actor, bool learningAndDevelopment, CancellationToken cancellationToken)
    {
        var employeeId = (write.PersonId ?? "").Trim();
        if (employeeId.Length == 0)
            throw Bad("Name the person to assign.");
        var type = string.Equals(write.AssignmentType, "growth", StringComparison.OrdinalIgnoreCase) ? "growth" : "primary";
        if (write.AssignmentType is not null && type == "primary" && !string.Equals(write.AssignmentType, "primary", StringComparison.OrdinalIgnoreCase))
            throw Bad("Assignment type must be primary or growth.");
        var effective = write.EffectiveFrom ?? throw Bad("An assignment needs an effective date.");
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        if (!learningAndDevelopment)
        {
            var manager = await ScalarAsync(connection, transaction, "SELECT manager_employee_id FROM workforce.person WHERE employee_id = $1", cancellationToken, employeeId);
            if (manager is null)
                throw Missing("That person is not in the workforce.");
            if (!string.Equals(manager as string, actor, StringComparison.Ordinal))
                throw Denied("Assign a job role only for a direct report.");
            var profile = await ScalarAsync(connection, transaction, "SELECT status FROM job_roles.skill_profile WHERE employee_id = $1", cancellationToken, employeeId) as string;
            if (!string.Equals(profile, "done", StringComparison.Ordinal))
                throw Conflict("A skill profile has to be done before a role can be assigned.");
        }
        else if (await ScalarAsync(connection, transaction, "SELECT 1 FROM workforce.person WHERE employee_id = $1", cancellationToken, employeeId) is null)
        {
            throw Missing("That person is not in the workforce.");
        }

        var variant = await VariantHeadAsync(connection, transaction, write.VariantId, cancellationToken).ConfigureAwait(false);
        var activeStatus = await ScalarAsync(connection, transaction,
            """
            SELECT vv.status FROM job_roles.role_variant v
            LEFT JOIN job_roles.variant_version vv ON vv.variant_version_id = v.active_version_id
            WHERE v.variant_id = $1
            """,
            cancellationToken,
            write.VariantId) as string;
        if (!string.Equals(activeStatus, "active", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(variant.Status, "Active", StringComparison.OrdinalIgnoreCase))
            throw Conflict("Only an active competency variant can be assigned.");
        var levelId = await LevelIdAsync(connection, transaction, variant.FamilyId, write.Level, cancellationToken).ConfigureAwait(false);
        var tracks = await TrackMapAsync(connection, transaction, variant.FamilyId, cancellationToken).ConfigureAwait(false);
        Guid? trackId = null;
        Guid? secondaryId = null;
        if (tracks.Count > 0)
        {
            var track = (write.Track ?? "").Trim();
            if (!tracks.TryGetValue(track, out var found))
                throw new JobRoleException(422, "validation", "Choose a track that this competency enables.");
            if (!await TrackEnabledAsync(connection, transaction, write.VariantId, found, cancellationToken).ConfigureAwait(false))
                throw new JobRoleException(422, "validation", "That track is switched off for this competency.");
            trackId = found;
            var secondary = (write.SecondaryTrack ?? "").Trim();
            if (secondary.Length > 0)
            {
                if (!tracks.TryGetValue(secondary, out var second) || second == found)
                    throw Bad("The secondary track must be a different track of this role.");
                secondaryId = second;
            }
        }

        await ExecuteAsync(
            connection,
            transaction,
            """
            UPDATE job_roles.employee_role_assignment
            SET effective_to = $3
            WHERE employee_id = $1 AND assignment_type = $2 AND effective_to IS NULL AND effective_from < $3
            """,
            cancellationToken,
            employeeId,
            type,
            effective).ConfigureAwait(false);
        await ExecuteAsync(
            connection,
            transaction,
            """
            DELETE FROM job_roles.employee_role_assignment
            WHERE employee_id = $1 AND assignment_type = $2 AND effective_to IS NULL AND effective_from >= $3
            """,
            cancellationToken,
            employeeId,
            type,
            effective).ConfigureAwait(false);
        var assignmentId = Guid.NewGuid();
        await ExecuteAsync(
            connection,
            transaction,
            """
            INSERT INTO job_roles.employee_role_assignment (
                assignment_id, employee_id, variant_id, role_level_id, track_id, secondary_track_id,
                assignment_type, effective_from, assigned_by, is_provisional, seen_version_id)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, false,
                (SELECT active_version_id FROM job_roles.role_variant WHERE variant_id = $3))
            """,
            cancellationToken,
            assignmentId,
            employeeId,
            write.VariantId,
            levelId,
            (object?)trackId ?? DBNull.Value,
            (object?)secondaryId ?? DBNull.Value,
            type,
            effective,
            actor).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new AssignmentResult(assignmentId, employeeId, type, effective);
    }

    public async Task<ReadinessResult> ReadinessAsync(string employeeId, DateOnly asOf, string type, string viewer, string workspace, CancellationToken cancellationToken)
    {
        var assignmentType = string.Equals(type, "growth", StringComparison.OrdinalIgnoreCase) ? "growth" : "primary";
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        if (!await CanSeeAsync(connection, employeeId, viewer, workspace, cancellationToken).ConfigureAwait(false))
            throw Denied("This readiness record is not visible here.");
        await using var command = new NpgsqlCommand(
            """
            SELECT a.variant_id, a.role_level_id, a.track_id, a.secondary_track_id, v.role_family_id, f.name, c.display_name, lv.level_code, tr.name, sec.name
            FROM job_roles.employee_role_assignment a
            JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            JOIN skill_language.competency c ON c.competency_id = v.competency_id
            JOIN job_roles.role_level lv ON lv.role_level_id = a.role_level_id
            LEFT JOIN job_roles.role_track tr ON tr.role_track_id = a.track_id
            LEFT JOIN job_roles.role_track sec ON sec.role_track_id = a.secondary_track_id
            WHERE a.employee_id = $1 AND a.assignment_type = $2
              AND a.effective_from <= $3 AND (a.effective_to IS NULL OR a.effective_to > $3)
            ORDER BY a.effective_from DESC
            LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(assignmentType);
        command.Parameters.AddWithValue(asOf);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw Missing("No job role is assigned for that date.");
        var variantId = reader.GetGuid(0);
        var familyId = reader.GetGuid(4);
        var roleName = reader.GetString(5);
        var competency = reader.GetString(6);
        var levelCode = reader.GetString(7);
        var trackName = reader.IsDBNull(8) ? null : reader.GetString(8);
        var secondaryName = reader.IsDBNull(9) ? null : reader.GetString(9);
        await reader.DisposeAsync().ConfigureAwait(false);
        var detail = await LoadDetailAsync(connection, null, familyId, cancellationToken).ConfigureAwait(false);
        var variant = detail.Variants.Single(item => item.Id == variantId);
        var current = await CurrentLevelsAsync(connection, employeeId, asOf, cancellationToken).ConfigureAwait(false);
        return Score(employeeId, asOf, roleName, competency, levelCode, trackName, secondaryName, detail, variant, current);
    }

    public async Task<int> SeedAsync(CancellationToken cancellationToken)
    {
        var assembly = typeof(PostgresJobRoles).Assembly;
        using var stream = assembly.GetManifestResourceStream("job_roles_catalog.json")
            ?? throw new JobRoleException(500, "seed", "The job role catalog is not embedded.");
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var existing = new HashSet<string>(StringComparer.Ordinal);
        await using (var command = new NpgsqlCommand("SELECT code FROM job_roles.role_family", connection))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                existing.Add(reader.GetString(0));
        }

        var inserted = 0;
        foreach (var family in document.RootElement.GetProperty("role_families").EnumerateArray())
        {
            var code = family.GetProperty("role_family_code").GetString() ?? "";
            if (existing.Contains(code))
                continue;
            await CreateAsync(CatalogWrite(family), "job-roles-seed", cancellationToken).ConfigureAwait(false);
            existing.Add(code);
            inserted++;
        }

        return inserted;
    }

    private static RoleWrite CatalogWrite(JsonElement family)
    {
        var levels = family.GetProperty("levels").EnumerateArray()
            .Select(level => new LevelWrite(level.GetProperty("level").GetString(), level.GetProperty("designation_band").GetString()))
            .ToList();
        var tracks = family.GetProperty("tracks").EnumerateArray()
            .Select(track => new TrackWrite(track.ValueKind == JsonValueKind.String ? track.GetString() : track.GetProperty("name").GetString()))
            .ToList();
        var skills = family.GetProperty("role_skills").EnumerateArray().Select(skill => new SkillWrite(
            skill.GetProperty("skill_id").GetString(),
            skill.GetProperty("track").ValueKind == JsonValueKind.Null ? null : skill.GetProperty("track").GetString(),
            skill.GetProperty("is_core").GetBoolean(),
            skill.GetProperty("choice_group_label").ValueKind == JsonValueKind.Null ? null : skill.GetProperty("choice_group_label").GetString(),
            Targets(skill.GetProperty("targets")))).ToList();
        var variants = family.GetProperty("variants").EnumerateArray().Select(variant =>
        {
            var enabled = variant.GetProperty("enabled_tracks").EnumerateArray().Select(item => item.GetString() ?? "").Where(item => item.Length > 0).ToList();
            var disabled = variant.GetProperty("disabled_tracks").EnumerateArray().Select(item => item.GetString() ?? "").Where(item => item.Length > 0).ToList();
            return new VariantWrite(
                null,
                variant.GetProperty("competency").GetString(),
                enabled,
                disabled,
                variant.GetProperty("overrides").EnumerateArray().Select(item => new OverrideWrite(
                    item.GetProperty("skill_id").GetString(),
                    item.GetProperty("level").GetString(),
                    item.GetProperty("target_level").GetInt32())).ToList(),
                variant.GetProperty("excluded_skills").EnumerateArray().Select(item => item.GetString() ?? "").ToList(),
                variant.GetProperty("extra_skills").EnumerateArray().Select(item => new ExtraSkillWrite(
                    item.GetProperty("skill_id").GetString(),
                    item.GetProperty("track").ValueKind == JsonValueKind.Null ? null : item.GetProperty("track").GetString(),
                    item.GetProperty("is_core").GetBoolean(),
                    Targets(item.GetProperty("targets")))).ToList(),
                variant.GetProperty("notes").GetString());
        }).ToList();
        return new RoleWrite(family.GetProperty("role_family_code").GetString(), family.GetProperty("name").GetString(), family.GetProperty("summary").GetString(), null, levels, tracks, skills, variants);
    }

    private static Dictionary<string, int> Targets(JsonElement element)
    {
        var targets = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
            targets[property.Name] = property.Value.GetInt32();
        return targets;
    }

    private static DraftFamily Normalize(RoleWrite write, bool requireVersion)
    {
        var code = (write.Code ?? "").Trim();
        var name = (write.Name ?? "").Trim();
        if (code.Length == 0 || name.Length == 0)
            throw Bad("A role needs a name and a short code.");
        if (requireVersion && write.Version is null)
            throw Bad("Send the role version you are editing.");
        var family = new DraftFamily { Code = code, Name = name, Summary = (write.Summary ?? "").Trim(), Version = write.Version ?? 1 };
        var seenLevels = new HashSet<string>(StringComparer.Ordinal);
        foreach (var level in write.Levels ?? [])
        {
            var levelName = (level.Level ?? "").Trim();
            if (!LevelCatalog.Bands.TryGetValue(levelName, out var known))
                throw Bad("Levels are Junior, Mid, Senior, Lead, and Principal.");
            if (!seenLevels.Add(levelName))
                throw Bad($"Level {levelName} is listed twice.");
            family.Levels.Add(new DraftLevel { Code = levelName, Rank = known.Rank, Band = string.IsNullOrWhiteSpace(level.DesignationBand) ? known.Band : level.DesignationBand.Trim() });
        }

        family.Levels.Sort((left, right) => left.Rank.CompareTo(right.Rank));
        var seenTracks = new HashSet<string>(StringComparer.Ordinal);
        foreach (var track in write.Tracks ?? [])
        {
            var trackName = (track.Name ?? "").Trim();
            if (trackName.Length == 0 || !seenTracks.Add(trackName))
                throw Bad("Each track needs its own name.");
            family.Tracks.Add(trackName);
        }

        var seenSkills = new HashSet<string>(StringComparer.Ordinal);
        foreach (var skill in write.RoleSkills ?? [])
        {
            var skillId = (skill.SkillId ?? "").Trim();
            if (skillId.Length == 0 || !seenSkills.Add(skillId))
                throw new JobRoleException(422, "validation", "Each skill can appear once on a role.");
            var track = string.IsNullOrWhiteSpace(skill.Track) ? null : skill.Track.Trim();
            if (track is not null && !seenTracks.Contains(track))
                throw Bad($"Skill {skillId} names a track that is not on the role.");
            var choice = string.IsNullOrWhiteSpace(skill.ChoiceGroup) ? null : skill.ChoiceGroup.Trim();
            if (choice is not null && (track is not null || !skill.IsCore))
                throw new JobRoleException(422, "validation", "A pick-any-1 option is a common core skill.");
            var row = new DraftSkill { Code = skillId, Track = track, IsCore = skill.IsCore, ChoiceGroup = choice };
            foreach (var level in family.Levels)
            {
                var target = skill.Targets is not null && skill.Targets.TryGetValue(level.Code, out var value) ? value : 0;
                if (target is < 0 or > 5)
                    throw Bad("A target is from 0 to 5.");
                row.Targets[level.Code] = target;
            }

            family.Skills.Add(row);
        }

        var seenCompetencies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var variant in write.Variants ?? [])
        {
            var competency = (variant.Competency ?? "").Trim();
            if (competency.Length == 0 || !seenCompetencies.Add(competency))
                throw Bad("Each competency is linked once.");
            var row = new DraftVariant { Competency = competency, Notes = (variant.Notes ?? "").Trim() };
            var disabled = new HashSet<string>(variant.DisabledTracks ?? [], StringComparer.Ordinal);
            var enabled = (variant.EnabledTracks ?? []).Where(track => !string.IsNullOrWhiteSpace(track)).Select(track => track.Trim()).ToList();
            if (enabled.Count == 0)
                enabled = family.Tracks.Where(track => !disabled.Contains(track)).ToList();
            foreach (var track in enabled)
            {
                if (!seenTracks.Contains(track))
                    throw Bad($"{competency} enables a track that is not on the role.");
                row.EnabledTracks.Add(track);
            }

            foreach (var excluded in variant.ExcludedSkills ?? [])
            {
                var skillId = excluded.Trim();
                if (!seenSkills.Contains(skillId))
                    throw new JobRoleException(422, "validation", $"{skillId} cannot be excluded because it is not on the role.");
                row.Excluded.Add(skillId);
            }

            foreach (var over in variant.Overrides ?? [])
            {
                var skillId = (over.SkillId ?? "").Trim();
                var level = (over.Level ?? "").Trim();
                if (!seenSkills.Contains(skillId) || family.Levels.All(item => item.Code != level))
                    throw new JobRoleException(422, "validation", "An override must name a skill and an enabled level on the role.");
                if (over.Target is < 0 or > 5)
                    throw Bad("A target is from 0 to 5.");
                row.Overrides.Add(new DraftOverride { SkillId = skillId, Level = level, Target = over.Target });
            }

            foreach (var extra in variant.ExtraSkills ?? [])
            {
                var skillId = (extra.SkillId ?? "").Trim();
                if (skillId.Length == 0 || seenSkills.Contains(skillId))
                    throw new JobRoleException(422, "validation", "An extra skill must be new to the role.");
                var track = string.IsNullOrWhiteSpace(extra.Track) ? null : extra.Track.Trim();
                if (track is not null && !row.EnabledTracks.Contains(track))
                    throw Bad("An extra skill's track must be enabled for that competency.");
                var rowExtra = new DraftExtra { SkillId = skillId, Track = track, IsCore = extra.IsCore };
                foreach (var level in family.Levels)
                {
                    var target = extra.Targets is not null && extra.Targets.TryGetValue(level.Code, out var value) ? value : 0;
                    if (target is < 0 or > 5)
                        throw Bad("A target is from 0 to 5.");
                    rowExtra.Targets[level.Code] = target;
                }

                row.Extras.Add(rowExtra);
            }

            family.Variants.Add(row);
        }

        return family;
    }

    private async Task InsertFamilyAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid id, DraftFamily draft, int version, string status, Guid? supersedes, string actor, CancellationToken cancellationToken)
    {
        await ExecuteAsync(
            connection,
            transaction,
            """
            INSERT INTO job_roles.role_family (role_family_id, code, version, name, summary, status, supersedes_id, created_by)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8)
            """,
            cancellationToken,
            id,
            draft.Code,
            version,
            draft.Name,
            draft.Summary,
            status,
            (object?)supersedes ?? DBNull.Value,
            actor).ConfigureAwait(false);
        await WriteChildrenAsync(connection, transaction, id, draft, keepVariants: null, cancellationToken).ConfigureAwait(false);
    }

    private async Task ReplaceDraftAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid id, DraftFamily draft, CancellationToken cancellationToken)
    {
        var locked = new List<(Guid Id, string Competency, string Status)>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT v.variant_id, c.display_name, COALESCE(wv.status, v.status)
            FROM job_roles.role_variant v
            JOIN skill_language.competency c ON c.competency_id = v.competency_id
            LEFT JOIN job_roles.variant_version wv ON wv.variant_version_id = v.working_version_id
            WHERE v.role_family_id = $1
            FOR UPDATE
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(id);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                locked.Add((reader.GetGuid(0), reader.GetString(1), reader.GetString(2)));
        }

        if (locked.Any(variant => variant.Status is "Submitted" or "in_review" or "Approved" or "Active" or "approved" or "active" or "scheduled"))
            throw Conflict("A competency variant is already in review. Finish the review before editing the draft.");
        await ExecuteAsync(connection, transaction, "UPDATE job_roles.role_family SET name = $2, summary = $3, updated_at = now() WHERE role_family_id = $1", cancellationToken, id, draft.Name, draft.Summary).ConfigureAwait(false);
        await ExecuteAsync(connection, transaction, "DELETE FROM job_roles.variant_override WHERE variant_id IN (SELECT variant_id FROM job_roles.role_variant WHERE role_family_id = $1)", cancellationToken, id).ConfigureAwait(false);
        await ExecuteAsync(connection, transaction, "DELETE FROM job_roles.variant_extra_skill WHERE variant_id IN (SELECT variant_id FROM job_roles.role_variant WHERE role_family_id = $1)", cancellationToken, id).ConfigureAwait(false);
        await ExecuteAsync(connection, transaction, "DELETE FROM job_roles.variant_track WHERE variant_id IN (SELECT variant_id FROM job_roles.role_variant WHERE role_family_id = $1)", cancellationToken, id).ConfigureAwait(false);
        await ExecuteAsync(connection, transaction, "DELETE FROM job_roles.role_skill WHERE role_family_id = $1", cancellationToken, id).ConfigureAwait(false);
        await ExecuteAsync(connection, transaction, "DELETE FROM job_roles.role_track WHERE role_family_id = $1", cancellationToken, id).ConfigureAwait(false);
        await ExecuteAsync(connection, transaction, "DELETE FROM job_roles.role_level WHERE role_family_id = $1", cancellationToken, id).ConfigureAwait(false);
        var kept = locked.ToDictionary(item => item.Competency, item => item.Id, StringComparer.OrdinalIgnoreCase);
        foreach (var existing in locked.Where(item => draft.Variants.All(variant => !string.Equals(variant.Competency, item.Competency, StringComparison.OrdinalIgnoreCase))))
            await ExecuteAsync(connection, transaction, "DELETE FROM job_roles.role_variant WHERE variant_id = $1", cancellationToken, existing.Id).ConfigureAwait(false);
        await WriteChildrenAsync(connection, transaction, id, draft, kept, cancellationToken).ConfigureAwait(false);
    }

    private async Task WriteChildrenAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid familyId, DraftFamily draft, Dictionary<string, Guid>? keepVariants, CancellationToken cancellationToken)
    {
        var skills = await SkillIdsAsync(connection, transaction, draft, cancellationToken).ConfigureAwait(false);
        var competencies = await CompetencyIdsAsync(connection, transaction, cancellationToken).ConfigureAwait(false);
        var levelIds = new Dictionary<string, Guid>(StringComparer.Ordinal);
        foreach (var level in draft.Levels)
        {
            var id = Guid.NewGuid();
            levelIds[level.Code] = id;
            await ExecuteAsync(connection, transaction, "INSERT INTO job_roles.role_level (role_level_id, role_family_id, level_code, rank, designation_band) VALUES ($1, $2, $3, $4, $5)", cancellationToken, id, familyId, level.Code, level.Rank, level.Band).ConfigureAwait(false);
        }

        var trackIds = new Dictionary<string, Guid>(StringComparer.Ordinal);
        for (var index = 0; index < draft.Tracks.Count; index++)
        {
            var id = Guid.NewGuid();
            trackIds[draft.Tracks[index]] = id;
            await ExecuteAsync(connection, transaction, "INSERT INTO job_roles.role_track (role_track_id, role_family_id, name, sort_order) VALUES ($1, $2, $3, $4)", cancellationToken, id, familyId, draft.Tracks[index], index).ConfigureAwait(false);
        }

        var roleSkills = new Dictionary<string, Guid>(StringComparer.Ordinal);
        for (var index = 0; index < draft.Skills.Count; index++)
        {
            var skill = draft.Skills[index];
            var id = Guid.NewGuid();
            roleSkills[skill.Code] = id;
            await ExecuteAsync(
                connection,
                transaction,
                """
                INSERT INTO job_roles.role_skill (role_skill_id, role_family_id, skill_id, track_id, is_core, choice_group_label, sort_order)
                VALUES ($1, $2, $3, $4, $5, $6, $7)
                """,
                cancellationToken,
                id,
                familyId,
                skills[skill.Code],
                skill.Track is null ? DBNull.Value : trackIds[skill.Track],
                skill.IsCore,
                (object?)skill.ChoiceGroup ?? DBNull.Value,
                index).ConfigureAwait(false);
            foreach (var level in draft.Levels)
            {
                await ExecuteAsync(
                    connection,
                    transaction,
                    "INSERT INTO job_roles.role_skill_target (role_skill_id, role_level_id, target_level) VALUES ($1, $2, $3)",
                    cancellationToken,
                    id,
                    levelIds[level.Code],
                    skill.Targets.GetValueOrDefault(level.Code)).ConfigureAwait(false);
            }
        }

        foreach (var variant in draft.Variants)
        {
            if (!competencies.TryGetValue(variant.Competency, out var competencyId))
                throw new JobRoleException(422, "validation", $"{variant.Competency} is not a known competency.");
            Guid variantId;
            if (keepVariants is not null && keepVariants.TryGetValue(variant.Competency, out var existing))
            {
                variantId = existing;
                await ExecuteAsync(connection, transaction, "UPDATE job_roles.role_variant SET notes = $2 WHERE variant_id = $1", cancellationToken, variantId, variant.Notes).ConfigureAwait(false);
            }
            else
            {
                variantId = Guid.NewGuid();
                await ExecuteAsync(
                    connection,
                    transaction,
                    """
                    INSERT INTO job_roles.role_variant (variant_id, role_family_id, competency_id, version, status, notes)
                    VALUES ($1, $2, $3, 1, 'Draft', $4)
                    """,
                    cancellationToken,
                    variantId,
                    familyId,
                    competencyId,
                    variant.Notes).ConfigureAwait(false);
            }

            foreach (var track in draft.Tracks)
            {
                await ExecuteAsync(
                    connection,
                    transaction,
                    "INSERT INTO job_roles.variant_track (variant_id, track_id, is_enabled) VALUES ($1, $2, $3)",
                    cancellationToken,
                    variantId,
                    trackIds[track],
                    variant.EnabledTracks.Contains(track)).ConfigureAwait(false);
            }

            foreach (var excluded in variant.Excluded)
            {
                await ExecuteAsync(
                    connection,
                    transaction,
                    "INSERT INTO job_roles.variant_override (override_id, variant_id, role_skill_id, is_excluded) VALUES ($1, $2, $3, true)",
                    cancellationToken,
                    Guid.NewGuid(),
                    variantId,
                    roleSkills[excluded]).ConfigureAwait(false);
            }

            foreach (var over in variant.Overrides)
            {
                await ExecuteAsync(
                    connection,
                    transaction,
                    """
                    INSERT INTO job_roles.variant_override (override_id, variant_id, role_skill_id, role_level_id, target_level, is_excluded)
                    VALUES ($1, $2, $3, $4, $5, false)
                    """,
                    cancellationToken,
                    Guid.NewGuid(),
                    variantId,
                    roleSkills[over.SkillId],
                    levelIds[over.Level],
                    over.Target).ConfigureAwait(false);
            }

            foreach (var extra in variant.Extras)
            {
                foreach (var level in draft.Levels)
                {
                    await ExecuteAsync(
                        connection,
                        transaction,
                        """
                        INSERT INTO job_roles.variant_extra_skill (extra_id, variant_id, skill_id, track_id, role_level_id, target_level, is_core)
                        VALUES ($1, $2, $3, $4, $5, $6, $7)
                        """,
                        cancellationToken,
                        Guid.NewGuid(),
                        variantId,
                        skills[extra.SkillId],
                        extra.Track is null ? DBNull.Value : trackIds[extra.Track],
                        levelIds[level.Code],
                        extra.Targets.GetValueOrDefault(level.Code),
                        extra.IsCore).ConfigureAwait(false);
                }
            }
        }

        await SyncWorkingVersionsAsync(connection, transaction, familyId, "", cancellationToken).ConfigureAwait(false);
    }

    private static async Task<Dictionary<string, Guid>> SkillIdsAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, DraftFamily draft, CancellationToken cancellationToken)
    {
        var codes = draft.Skills.Select(skill => skill.Code).Concat(draft.Variants.SelectMany(variant => variant.Extras.Select(extra => extra.SkillId))).Distinct(StringComparer.Ordinal).ToArray();
        var found = new Dictionary<string, Guid>(StringComparer.Ordinal);
        if (codes.Length == 0)
            return found;
        await using var command = new NpgsqlCommand("SELECT public_code, skill_id FROM skill_language.skill WHERE public_code = ANY ($1)", connection, transaction);
        command.Parameters.AddWithValue(codes);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            found[reader.GetString(0)] = reader.GetGuid(1);
        var missing = codes.FirstOrDefault(code => !found.ContainsKey(code));
        if (missing is not null)
            throw new JobRoleException(422, "validation", $"Skill {missing} is not in the skill taxonomy.");
        return found;
    }

    private static async Task<Dictionary<string, Guid>> CompetencyIdsAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        var found = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        await using var command = new NpgsqlCommand("SELECT display_name, competency_id FROM skill_language.competency", connection, transaction);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            found[reader.GetString(0)] = reader.GetGuid(1);
        return found;
    }

    private async Task<RoleValidation> InspectAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, DraftFamily draft, CancellationToken cancellationToken)
    {
        var mode = await ScalarAsync(connection, transaction, "SELECT value FROM job_roles.setting WHERE key = 'fairness_mode'", cancellationToken) as string ?? "warn";
        return JobRoleRules.Inspect(draft, string.Equals(mode, "block", StringComparison.OrdinalIgnoreCase));
    }

    private async Task<List<RoleListItem>> LoadLatestAsync(NpgsqlConnection connection, NpgsqlTransaction? transaction, CancellationToken cancellationToken)
    {
        var heads = new List<(Guid Id, string Code, string Name, string Summary, int Version, string Status)>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT DISTINCT ON (code) role_family_id, code, name, summary, version, status
            FROM job_roles.role_family
            ORDER BY code, version DESC
            """,
            connection,
            transaction))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                heads.Add((reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetInt32(4), reader.GetString(5)));
        }

        if (heads.Count == 0)
            return [];
        var ids = heads.Select(head => head.Id).ToArray();
        var levels = await GroupStringsAsync(connection, transaction, "SELECT role_family_id, level_code FROM job_roles.role_level WHERE role_family_id = ANY ($1) ORDER BY rank", ids, cancellationToken).ConfigureAwait(false);
        var tracks = await GroupStringsAsync(connection, transaction, "SELECT role_family_id, name FROM job_roles.role_track WHERE role_family_id = ANY ($1) ORDER BY sort_order", ids, cancellationToken).ConfigureAwait(false);
        var counts = new Dictionary<Guid, int>();
        var picks = new Dictionary<Guid, string?>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT role_family_id, count(*), min(choice_group_label)
            FROM job_roles.role_skill
            WHERE role_family_id = ANY ($1)
            GROUP BY role_family_id
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(ids);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                counts[reader.GetGuid(0)] = reader.GetInt32(1);
                picks[reader.GetGuid(0)] = reader.IsDBNull(2) ? null : reader.GetString(2);
            }
        }

        var variants = new Dictionary<Guid, List<VariantSummary>>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT v.role_family_id, v.variant_id, c.display_name, v.status, v.version, t.name, vt.is_enabled
            FROM job_roles.role_variant v
            JOIN skill_language.competency c ON c.competency_id = v.competency_id
            LEFT JOIN job_roles.variant_track vt ON vt.variant_id = v.variant_id
            LEFT JOIN job_roles.role_track t ON t.role_track_id = vt.track_id
            WHERE v.role_family_id = ANY ($1)
            ORDER BY c.display_name, t.sort_order
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(ids);
            var bucket = new Dictionary<Guid, (Guid Family, string Competency, string Status, int Version, List<string> Tracks)>();
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
            {
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    var variantId = reader.GetGuid(1);
                    if (!bucket.TryGetValue(variantId, out var row))
                    {
                        row = (reader.GetGuid(0), reader.GetString(2), reader.GetString(3), reader.GetInt32(4), []);
                        bucket[variantId] = row;
                    }

                    if (!reader.IsDBNull(5) && reader.GetBoolean(6))
                        row.Tracks.Add(reader.GetString(5));
                }
            }

            foreach (var row in bucket)
            {
                if (!variants.TryGetValue(row.Value.Family, out var list))
                    variants[row.Value.Family] = list = [];
                var lines = await LoadVersionLinesAsync(connection, transaction, row.Key, cancellationToken).ConfigureAwait(false);
                var primary = lines.FirstOrDefault() ?? new VariantVersionSummary(Guid.Empty, row.Value.Version, MapLegacyStatus(row.Value.Status), 0, null, null);
                var display = DisplayLineStatus(primary);
                list.Add(new VariantSummary(row.Key, row.Value.Competency, display, primary.Version, row.Value.Tracks, lines));
            }
        }

        var items = new List<RoleListItem>();
        foreach (var head in heads)
        {
            var familyVariants = variants.GetValueOrDefault(head.Id) ?? [];
            items.Add(new RoleListItem(
                head.Id,
                head.Code,
                head.Name,
                head.Summary,
                head.Version,
                head.Status,
                levels.GetValueOrDefault(head.Id) ?? [],
                tracks.GetValueOrDefault(head.Id) ?? [],
                counts.GetValueOrDefault(head.Id),
                picks.GetValueOrDefault(head.Id),
                familyVariants));
        }

        return items;
    }

    private async Task<RoleDetail> LoadDetailAsync(NpgsqlConnection connection, NpgsqlTransaction? transaction, Guid id, CancellationToken cancellationToken)
    {
        string code;
        string name;
        string summary;
        int version;
        string status;
        await using (var command = new NpgsqlCommand("SELECT code, name, summary, version, status FROM job_roles.role_family WHERE role_family_id = $1", connection, transaction))
        {
            command.Parameters.AddWithValue(id);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw Missing("That job role was not found.");
            code = reader.GetString(0);
            name = reader.GetString(1);
            summary = reader.GetString(2);
            version = reader.GetInt32(3);
            status = reader.GetString(4);
        }

        var levels = new List<LevelView>();
        await using (var command = new NpgsqlCommand("SELECT level_code, rank, designation_band FROM job_roles.role_level WHERE role_family_id = $1 ORDER BY rank", connection, transaction))
        {
            command.Parameters.AddWithValue(id);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                levels.Add(new LevelView(reader.GetString(0), reader.GetInt16(1), reader.GetString(2)));
        }

        var tracks = new List<TrackView>();
        var trackNames = new Dictionary<Guid, string>();
        await using (var command = new NpgsqlCommand("SELECT role_track_id, name FROM job_roles.role_track WHERE role_family_id = $1 ORDER BY sort_order", connection, transaction))
        {
            command.Parameters.AddWithValue(id);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                trackNames[reader.GetGuid(0)] = reader.GetString(1);
                tracks.Add(new TrackView(reader.GetString(1)));
            }
        }

        var levelNames = new Dictionary<Guid, string>();
        await using (var command = new NpgsqlCommand("SELECT role_level_id, level_code FROM job_roles.role_level WHERE role_family_id = $1", connection, transaction))
        {
            command.Parameters.AddWithValue(id);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                levelNames[reader.GetGuid(0)] = reader.GetString(1);
        }

        var skills = new List<SkillView>();
        var roleSkillCodes = new Dictionary<Guid, string>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT rs.role_skill_id, s.public_code, s.display_name, rs.track_id, rs.is_core, rs.choice_group_label, t.role_level_id, t.target_level
            FROM job_roles.role_skill rs
            JOIN skill_language.skill s ON s.skill_id = rs.skill_id
            LEFT JOIN job_roles.role_skill_target t ON t.role_skill_id = rs.role_skill_id
            WHERE rs.role_family_id = $1
            ORDER BY rs.sort_order
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(id);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            var built = new Dictionary<Guid, (string Code, string Name, string? Track, bool Core, string? Choice, Dictionary<string, int> Targets)>();
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var roleSkillId = reader.GetGuid(0);
                if (!built.TryGetValue(roleSkillId, out var row))
                {
                    var track = reader.IsDBNull(3) ? null : trackNames[reader.GetGuid(3)];
                    row = (reader.GetString(1), reader.GetString(2), track, reader.GetBoolean(4), reader.IsDBNull(5) ? null : reader.GetString(5), new Dictionary<string, int>(StringComparer.Ordinal));
                    built[roleSkillId] = row;
                    roleSkillCodes[roleSkillId] = row.Code;
                }

                if (!reader.IsDBNull(6))
                    row.Targets[levelNames[reader.GetGuid(6)]] = reader.GetInt16(7);
            }

            skills.AddRange(built.Values.Select(row => new SkillView(row.Code, row.Name, row.Track, row.Core, row.Choice, row.Targets)));
        }

        var variants = await LoadVariantsAsync(connection, transaction, id, trackNames, levelNames, roleSkillCodes, cancellationToken).ConfigureAwait(false);
        var draft = new DraftFamily { Code = code, Name = name, Summary = summary };
        foreach (var level in levels)
            draft.Levels.Add(new DraftLevel { Code = level.Level, Rank = level.Rank, Band = level.DesignationBand });
        draft.Tracks.AddRange(tracks.Select(track => track.Name));
        foreach (var skill in skills)
        {
            var row = new DraftSkill { Code = skill.SkillId, Track = skill.Track, IsCore = skill.IsCore, ChoiceGroup = skill.ChoiceGroup };
            foreach (var pair in skill.Targets)
                row.Targets[pair.Key] = pair.Value;
            draft.Skills.Add(row);
        }

        foreach (var variant in variants)
        {
            var row = new DraftVariant { Competency = variant.Competency, Notes = variant.Notes };
            foreach (var track in variant.EnabledTracks)
                row.EnabledTracks.Add(track);
            foreach (var excluded in variant.ExcludedSkills)
                row.Excluded.Add(excluded);
            row.Overrides.AddRange(variant.Overrides.Select(item => new DraftOverride { SkillId = item.SkillId, Level = item.Level, Target = item.Target }));
            foreach (var extra in variant.ExtraSkills)
            {
                var extraRow = new DraftExtra { SkillId = extra.SkillId, Track = extra.Track, IsCore = extra.IsCore };
                foreach (var pair in extra.Targets)
                    extraRow.Targets[pair.Key] = pair.Value;
                row.Extras.Add(extraRow);
            }

            draft.Variants.Add(row);
        }

        var mode = await ScalarAsync(connection, transaction, "SELECT value FROM job_roles.setting WHERE key = 'fairness_mode'", cancellationToken) as string ?? "warn";
        var validation = JobRoleRules.Inspect(draft, string.Equals(mode, "block", StringComparison.OrdinalIgnoreCase));
        return new RoleDetail(id, code, name, summary, version, status, mode, levels, tracks, skills, variants, validation);
    }

    private static async Task<List<VariantView>> LoadVariantsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        Guid familyId,
        Dictionary<Guid, string> trackNames,
        Dictionary<Guid, string> levelNames,
        Dictionary<Guid, string> roleSkillCodes,
        CancellationToken cancellationToken)
    {
        var variants = new List<(Guid Id, string Competency, int Version, string Status, string Notes)>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT v.variant_id, c.display_name, v.version, v.status, v.notes
            FROM job_roles.role_variant v
            JOIN skill_language.competency c ON c.competency_id = v.competency_id
            WHERE v.role_family_id = $1
            ORDER BY c.display_name
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(familyId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                variants.Add((reader.GetGuid(0), reader.GetString(1), reader.GetInt32(2), reader.GetString(3), reader.GetString(4)));
        }

        var enabled = new Dictionary<Guid, List<string>>();
        var disabled = new Dictionary<Guid, List<string>>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT vt.variant_id, vt.track_id, vt.is_enabled
            FROM job_roles.variant_track vt
            JOIN job_roles.role_variant v ON v.variant_id = vt.variant_id
            WHERE v.role_family_id = $1
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(familyId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var list = reader.GetBoolean(2) ? enabled : disabled;
                var id = reader.GetGuid(0);
                if (!list.TryGetValue(id, out var names))
                    list[id] = names = [];
                names.Add(trackNames[reader.GetGuid(1)]);
            }
        }

        var overrides = new Dictionary<Guid, List<OverrideView>>();
        var excluded = new Dictionary<Guid, List<string>>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT o.variant_id, o.role_skill_id, o.role_level_id, o.target_level, o.is_excluded
            FROM job_roles.variant_override o
            JOIN job_roles.role_variant v ON v.variant_id = o.variant_id
            WHERE v.role_family_id = $1
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(familyId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var id = reader.GetGuid(0);
                var skill = roleSkillCodes[reader.GetGuid(1)];
                if (reader.GetBoolean(4))
                {
                    if (!excluded.TryGetValue(id, out var list))
                        excluded[id] = list = [];
                    list.Add(skill);
                }
                else
                {
                    if (!overrides.TryGetValue(id, out var list))
                        overrides[id] = list = [];
                    list.Add(new OverrideView(skill, levelNames[reader.GetGuid(2)], reader.GetInt16(3)));
                }
            }
        }

        var extras = new Dictionary<Guid, Dictionary<string, (string? Track, bool Core, Dictionary<string, int> Targets, string Name)>>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT e.variant_id, s.public_code, s.display_name, e.track_id, e.role_level_id, e.target_level, e.is_core
            FROM job_roles.variant_extra_skill e
            JOIN job_roles.role_variant v ON v.variant_id = e.variant_id
            JOIN skill_language.skill s ON s.skill_id = e.skill_id
            WHERE v.role_family_id = $1
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(familyId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var id = reader.GetGuid(0);
                if (!extras.TryGetValue(id, out var map))
                    extras[id] = map = new Dictionary<string, (string?, bool, Dictionary<string, int>, string)>(StringComparer.Ordinal);
                var code = reader.GetString(1);
                if (!map.TryGetValue(code, out var row))
                {
                    var track = reader.IsDBNull(3) ? null : trackNames[reader.GetGuid(3)];
                    row = (track, reader.GetBoolean(6), new Dictionary<string, int>(StringComparer.Ordinal), reader.GetString(2));
                    map[code] = row;
                }

                row.Targets[levelNames[reader.GetGuid(4)]] = reader.GetInt16(5);
            }
        }

        return variants.Select(variant => new VariantView(
            variant.Id,
            variant.Competency,
            variant.Version,
            variant.Status,
            enabled.GetValueOrDefault(variant.Id) ?? [],
            disabled.GetValueOrDefault(variant.Id) ?? [],
            overrides.GetValueOrDefault(variant.Id) ?? [],
            excluded.GetValueOrDefault(variant.Id) ?? [],
            (extras.GetValueOrDefault(variant.Id) ?? new Dictionary<string, (string? Track, bool Core, Dictionary<string, int> Targets, string Name)>())
                .Select(item => new ExtraSkillView(item.Key, item.Value.Name, item.Value.Track, item.Value.Core, item.Value.Targets))
                .ToList(),
            variant.Notes)).ToList();
    }

    private static DraftFamily DetailToDraft(RoleDetail detail)
    {
        var draft = new DraftFamily { Code = detail.Code, Name = detail.Name, Summary = detail.Summary, Version = detail.Version };
        foreach (var level in detail.Levels)
            draft.Levels.Add(new DraftLevel { Code = level.Level, Rank = level.Rank, Band = level.DesignationBand });
        draft.Tracks.AddRange(detail.Tracks.Select(track => track.Name));
        foreach (var skill in detail.RoleSkills)
        {
            var row = new DraftSkill { Code = skill.SkillId, Track = skill.Track, IsCore = skill.IsCore, ChoiceGroup = skill.ChoiceGroup };
            foreach (var pair in skill.Targets)
                row.Targets[pair.Key] = pair.Value;
            draft.Skills.Add(row);
        }

        foreach (var variant in detail.Variants)
        {
            var row = new DraftVariant { Competency = variant.Competency, Notes = variant.Notes };
            foreach (var track in variant.EnabledTracks)
                row.EnabledTracks.Add(track);
            foreach (var skill in variant.ExcludedSkills)
                row.Excluded.Add(skill);
            row.Overrides.AddRange(variant.Overrides.Select(item => new DraftOverride { SkillId = item.SkillId, Level = item.Level, Target = item.Target }));
            foreach (var extra in variant.ExtraSkills)
            {
                var extraRow = new DraftExtra { SkillId = extra.SkillId, Track = extra.Track, IsCore = extra.IsCore };
                foreach (var pair in extra.Targets)
                    extraRow.Targets[pair.Key] = pair.Value;
                row.Extras.Add(extraRow);
            }

            draft.Variants.Add(row);
        }

        return draft;
    }

    private static async Task<Dictionary<Guid, List<string>>> GroupStringsAsync(NpgsqlConnection connection, NpgsqlTransaction? transaction, string sql, Guid[] ids, CancellationToken cancellationToken)
    {
        var grouped = new Dictionary<Guid, List<string>>();
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue(ids);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var id = reader.GetGuid(0);
            if (!grouped.TryGetValue(id, out var list))
                grouped[id] = list = [];
            list.Add(reader.GetString(1));
        }

        return grouped;
    }

    private static async Task<(Guid FamilyId, string Code, int Version, string Status)> FamilyHeadAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid id, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("SELECT role_family_id, code, version, status FROM job_roles.role_family WHERE role_family_id = $1 FOR UPDATE", connection, transaction);
        command.Parameters.AddWithValue(id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw Missing("That job role was not found.");
        return (reader.GetGuid(0), reader.GetString(1), reader.GetInt32(2), reader.GetString(3));
    }

    private static async Task<(Guid FamilyId, string Code, Guid CompetencyId, string Competency, string Status)> VariantHeadAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid id, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT v.role_family_id, f.code, v.competency_id, c.display_name, v.status
            FROM job_roles.role_variant v
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            JOIN skill_language.competency c ON c.competency_id = v.competency_id
            WHERE v.variant_id = $1
            FOR UPDATE
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw Missing("That competency variant was not found.");
        return (reader.GetGuid(0), reader.GetString(1), reader.GetGuid(2), reader.GetString(3), reader.GetString(4));
    }

    private static async Task<bool> LeadOwnsAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, string actor, string competency, CancellationToken cancellationToken)
    {
        if (!LevelCatalog.PracticeCodes.TryGetValue(competency, out var codes))
            return false;
        await using var command = new NpgsqlCommand("SELECT practice_code FROM access.practice_scope WHERE subject_id = $1", connection, transaction);
        command.Parameters.AddWithValue(actor);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            if (codes.Contains(reader.GetString(0), StringComparer.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static async Task<List<Guid>> PreviousActiveAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, string code, Guid competencyId, Guid except, CancellationToken cancellationToken)
    {
        var ids = new List<Guid>();
        await using var command = new NpgsqlCommand(
            """
            SELECT v.variant_id
            FROM job_roles.role_variant v
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            WHERE f.code = $1 AND v.competency_id = $2 AND v.status = 'Active' AND v.variant_id <> $3
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(code);
        command.Parameters.AddWithValue(competencyId);
        command.Parameters.AddWithValue(except);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            ids.Add(reader.GetGuid(0));
        return ids;
    }

    private static async Task<int> MigrateAssignmentsAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid oldVariant, Guid newVariant, Guid newFamily, DateOnly effective, string actor, CancellationToken cancellationToken)
    {
        var rows = new List<(Guid Id, string Employee, string Type, string Level, string? Track, string? Secondary, DateOnly From)>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT a.assignment_id, a.employee_id, a.assignment_type, lv.level_code, tr.name, sec.name, a.effective_from
            FROM job_roles.employee_role_assignment a
            JOIN job_roles.role_level lv ON lv.role_level_id = a.role_level_id
            LEFT JOIN job_roles.role_track tr ON tr.role_track_id = a.track_id
            LEFT JOIN job_roles.role_track sec ON sec.role_track_id = a.secondary_track_id
            WHERE a.variant_id = $1 AND a.effective_to IS NULL
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(oldVariant);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                rows.Add((reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.IsDBNull(4) ? null : reader.GetString(4), reader.IsDBNull(5) ? null : reader.GetString(5), reader.GetFieldValue<DateOnly>(6)));
        }

        var levels = await TrackMapAsync(connection, transaction, newFamily, cancellationToken, levels: true).ConfigureAwait(false);
        var tracks = await TrackMapAsync(connection, transaction, newFamily, cancellationToken).ConfigureAwait(false);
        var migrated = 0;
        foreach (var row in rows)
        {
            if (!levels.TryGetValue(row.Level, out var levelId))
                continue;
            Guid? trackId = row.Track is not null && tracks.TryGetValue(row.Track, out var found) ? found : null;
            Guid? secondaryId = row.Secondary is not null && tracks.TryGetValue(row.Secondary, out var second) ? second : null;
            if (row.From < effective)
            {
                await ExecuteAsync(connection, transaction, "UPDATE job_roles.employee_role_assignment SET effective_to = $2 WHERE assignment_id = $1", cancellationToken, row.Id, effective).ConfigureAwait(false);
                await ExecuteAsync(
                    connection,
                    transaction,
                    """
                    INSERT INTO job_roles.employee_role_assignment (
                        assignment_id, employee_id, variant_id, role_level_id, track_id, secondary_track_id,
                        assignment_type, effective_from, assigned_by)
                    VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9)
                    """,
                    cancellationToken,
                    Guid.NewGuid(),
                    row.Employee,
                    newVariant,
                    levelId,
                    (object?)trackId ?? DBNull.Value,
                    (object?)secondaryId ?? DBNull.Value,
                    row.Type,
                    effective,
                    actor).ConfigureAwait(false);
            }
            else
            {
                await ExecuteAsync(
                    connection,
                    transaction,
                    "UPDATE job_roles.employee_role_assignment SET variant_id = $2, role_level_id = $3, track_id = $4, secondary_track_id = $5 WHERE assignment_id = $1",
                    cancellationToken,
                    row.Id,
                    newVariant,
                    levelId,
                    (object?)trackId ?? DBNull.Value,
                    (object?)secondaryId ?? DBNull.Value).ConfigureAwait(false);
            }

            migrated++;
        }

        return migrated;
    }

    private static async Task RetireFamilyIfIdleAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid oldVariant, CancellationToken cancellationToken)
    {
        await ExecuteAsync(
            connection,
            transaction,
            """
            UPDATE job_roles.role_family f
            SET status = 'Retired', effective_to = CURRENT_DATE, updated_at = now()
            WHERE f.role_family_id = (SELECT role_family_id FROM job_roles.role_variant WHERE variant_id = $1)
              AND NOT EXISTS (
                SELECT 1 FROM job_roles.role_variant v
                WHERE v.role_family_id = f.role_family_id AND v.status = 'Active')
            """,
            cancellationToken,
            oldVariant).ConfigureAwait(false);
    }

    private static async Task<Guid> LevelIdAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid familyId, string? level, CancellationToken cancellationToken)
    {
        var name = (level ?? "").Trim();
        var id = await ScalarAsync(connection, transaction, "SELECT role_level_id FROM job_roles.role_level WHERE role_family_id = $1 AND level_code = $2", cancellationToken, familyId, name).ConfigureAwait(false);
        if (id is not Guid found)
            throw new JobRoleException(422, "validation", "That level is not enabled on the role.");
        return found;
    }

    private static async Task<Dictionary<string, Guid>> TrackMapAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid familyId, CancellationToken cancellationToken, bool levels = false)
    {
        var map = new Dictionary<string, Guid>(StringComparer.Ordinal);
        var sql = levels
            ? "SELECT level_code, role_level_id FROM job_roles.role_level WHERE role_family_id = $1"
            : "SELECT name, role_track_id FROM job_roles.role_track WHERE role_family_id = $1";
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue(familyId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            map[reader.GetString(0)] = reader.GetGuid(1);
        return map;
    }

    private static async Task<bool> TrackEnabledAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid variantId, Guid trackId, CancellationToken cancellationToken)
    {
        var found = await ScalarAsync(connection, transaction, "SELECT is_enabled FROM job_roles.variant_track WHERE variant_id = $1 AND track_id = $2", cancellationToken, variantId, trackId).ConfigureAwait(false);
        return found is bool enabled && enabled;
    }

    private static async Task<bool> CanSeeAsync(NpgsqlConnection connection, string employeeId, string viewer, string workspace, CancellationToken cancellationToken)
    {
        if (string.Equals(workspace, "learning_and_development", StringComparison.Ordinal) || string.Equals(viewer, employeeId, StringComparison.Ordinal))
            return true;
        if (string.Equals(workspace, "competency_lead", StringComparison.Ordinal))
            return true;
        await using var command = new NpgsqlCommand(
            """
            WITH RECURSIVE chain AS (
                SELECT employee_id, manager_employee_id FROM workforce.person WHERE employee_id = $1
                UNION ALL
                SELECT person.employee_id, person.manager_employee_id
                FROM workforce.person person
                JOIN chain ON person.employee_id = chain.manager_employee_id
                WHERE chain.manager_employee_id IS NOT NULL
            )
            SELECT 1 FROM chain WHERE manager_employee_id = $2 LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(viewer);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null;
    }

    private static async Task<Dictionary<string, int>> CurrentLevelsAsync(NpgsqlConnection connection, string employeeId, DateOnly asOf, CancellationToken cancellationToken)
    {
        var rows = new List<(string Code, int Level, DateOnly On, int Rank)>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT s.public_code, d.proficiency_rank, d.recorded_at::date
            FROM workforce.person_declared_skill d
            JOIN skill_language.skill s ON s.public_code = d.skill_code
            WHERE d.employee_id = $1 AND d.recorded_at::date <= $2
            """,
            connection))
        {
            command.Parameters.AddWithValue(employeeId);
            command.Parameters.AddWithValue(asOf);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                rows.Add((reader.GetString(0), reader.GetInt16(1), reader.GetFieldValue<DateOnly>(2), 4));
        }

        await using (var command = new NpgsqlCommand(
            """
            SELECT s.public_code, p.current_level, p.assessed_on,
                   CASE p.source WHEN 'assessment' THEN 1 WHEN 'manager' THEN 2 WHEN 'certification' THEN 3 ELSE 4 END
            FROM job_roles.person_skill_level p
            JOIN skill_language.skill s ON s.skill_id = p.skill_id
            WHERE p.employee_id = $1 AND p.assessed_on <= $2
            """,
            connection))
        {
            command.Parameters.AddWithValue(employeeId);
            command.Parameters.AddWithValue(asOf);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                rows.Add((reader.GetString(0), reader.GetInt16(1), reader.GetFieldValue<DateOnly>(2), reader.GetInt32(3)));
        }

        return rows
            .GroupBy(row => row.Code, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.OrderByDescending(row => row.On).ThenBy(row => row.Rank).First().Level,
                StringComparer.Ordinal);
    }

    internal static ReadinessResult Score(
        string employeeId,
        DateOnly asOf,
        string role,
        string competency,
        string level,
        string? track,
        string? secondary,
        RoleDetail detail,
        VariantView variant,
        Dictionary<string, int> currentByCode)
    {
        var resolved = RoleSkillResolution.ResolveTargets(level, track, secondary, detail, variant);
        var scored = resolved.Select(row =>
        {
            var current = currentByCode.GetValueOrDefault(row.SkillCode);
            return (row.SkillCode, row.Name, row.IsCore, row.ChoiceGroupLabel, row.TargetLevel, Current: current, Gap: Math.Max(0, row.TargetLevel - current), row.IsSecondaryTrack);
        }).ToList();
        var counted = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in scored.Where(row => row.IsCore && !row.IsSecondaryTrack && row.ChoiceGroupLabel is null))
            counted.Add(row.SkillCode);
        foreach (var group in scored.Where(row => row.IsCore && !row.IsSecondaryTrack && row.ChoiceGroupLabel is not null).GroupBy(row => row.ChoiceGroupLabel))
        {
            var best = group
                .OrderByDescending(row => Math.Min(row.Current, row.TargetLevel))
                .ThenBy(row => row.TargetLevel)
                .ThenBy(row => row.SkillCode, StringComparer.Ordinal)
                .First();
            counted.Add(best.SkillCode);
        }

        var achieved = scored.Where(row => counted.Contains(row.SkillCode)).Sum(row => Math.Min(row.Current, row.TargetLevel));
        var points = scored.Where(row => counted.Contains(row.SkillCode)).Sum(row => row.TargetLevel);
        var pct = points == 0 ? 0m : Math.Round(100m * achieved / points, 1);
        var skills = scored.Select(row => new ReadinessSkill(row.SkillCode, row.Name, row.IsCore, row.ChoiceGroupLabel, row.TargetLevel, row.Current, row.Gap, counted.Contains(row.SkillCode))).ToList();
        var gaps = scored.Where(row => row.Gap > 0 && (row.ChoiceGroupLabel is null || counted.Contains(row.SkillCode)))
            .OrderByDescending(row => row.Gap)
            .ThenBy(row => row.Name, StringComparer.Ordinal)
            .Select(row => new ReadinessGap(row.SkillCode, row.Name, row.TargetLevel, row.Current, row.Gap))
            .ToList();
        return new ReadinessResult(employeeId, asOf, role, competency, level, track, pct, achieved, points, skills, gaps);
    }

    private static bool Matches(RoleListItem family, string? status, string competency, string query)
    {
        if (competency.Length > 0 && competency != "All" && family.Variants.All(variant => !string.Equals(variant.Competency, competency, StringComparison.OrdinalIgnoreCase)))
            return false;
        if (status is not null && status != "All")
        {
            var pool = (competency.Length > 0 && competency != "All"
                ? family.Variants.Where(variant => string.Equals(variant.Competency, competency, StringComparison.OrdinalIgnoreCase))
                : family.Variants).Select(variant => DisplayStatus(variant.Status) ?? variant.Status).Append(DisplayStatus(family.Status) ?? family.Status);
            if (!pool.Contains(status, StringComparer.OrdinalIgnoreCase))
                return false;
        }

        if (query.Length == 0)
            return true;
        var haystack = string.Join(" ", new[] { family.Name, family.Code, family.Summary }.Concat(family.Tracks).Concat(family.Variants.Select(variant => variant.Competency)));
        return haystack.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private static string? DisplayStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status) || status == "All")
            return status;
        if (string.Equals(status, "in_review", StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, "In review", StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, "Submitted", StringComparison.OrdinalIgnoreCase))
            return "In review";
        if (string.Equals(status, "changes_requested", StringComparison.OrdinalIgnoreCase))
            return "Changes requested";
        if (string.Equals(status, "approved", StringComparison.OrdinalIgnoreCase))
            return "Approved";
        if (string.Equals(status, "active", StringComparison.OrdinalIgnoreCase))
            return "Active";
        if (string.Equals(status, "retired", StringComparison.OrdinalIgnoreCase))
            return "Retired";
        if (string.Equals(status, "draft", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Draft", StringComparison.OrdinalIgnoreCase))
            return "Draft";
        return status.Trim();
    }

    private static async Task EventAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid familyId, Guid? variantId, string action, string? from, string? to, string actor, string? comment, CancellationToken cancellationToken)
    {
        await ExecuteAsync(
            connection,
            transaction,
            """
            INSERT INTO job_roles.role_approval_event (event_id, role_family_id, variant_id, action, from_status, to_status, actor_id, comment)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8)
            """,
            cancellationToken,
            Guid.NewGuid(),
            familyId,
            (object?)variantId ?? DBNull.Value,
            action,
            (object?)from ?? DBNull.Value,
            (object?)to ?? DBNull.Value,
            actor,
            (object?)comment ?? DBNull.Value).ConfigureAwait(false);
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, NpgsqlTransaction? transaction, string sql, CancellationToken cancellationToken, params object[] values)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        foreach (var value in values)
            command.Parameters.AddWithValue(value);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<object?> ScalarAsync(NpgsqlConnection connection, NpgsqlTransaction? transaction, string sql, CancellationToken cancellationToken, params object[] values)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        foreach (var value in values)
            command.Parameters.AddWithValue(value);
        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return result is DBNull ? null : result;
    }

    private static JobRoleException Bad(string message) => new(400, "bad_request", message);

    private static JobRoleException Missing(string message) => new(404, "not_found", message);

    private static JobRoleException Conflict(string message) => new(409, "conflict", message);

    private static JobRoleException Denied(string message) => new(403, "forbidden", message);
}
