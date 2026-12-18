using System.Text.Json;
using Npgsql;

namespace SkillHorizon.JobRoles;

public sealed partial class PostgresJobRoles
{
    private static readonly JsonSerializerOptions SnapshotJson = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private async Task SyncWorkingVersionsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid familyId,
        string actor,
        CancellationToken cancellationToken)
    {
        var detail = await LoadDetailAsync(connection, transaction, familyId, cancellationToken).ConfigureAwait(false);
        foreach (var variant in detail.Variants)
        {
            var json = BuildSnapshotJson(detail, variant);
            var workingId = await ScalarAsync(connection, transaction, "SELECT working_version_id FROM job_roles.role_variant WHERE variant_id = $1", cancellationToken, variant.Id) as Guid?;
            if (workingId is null)
            {
                var newId = Guid.NewGuid();
                await ExecuteAsync(
                    connection,
                    transaction,
                    """
                    INSERT INTO job_roles.variant_version (variant_version_id, variant_id, version_number, status, role_data, created_by)
                    VALUES ($1, $2, 1, 'draft', $3::jsonb, $4)
                    """,
                    cancellationToken,
                    newId,
                    variant.Id,
                    json,
                    string.IsNullOrWhiteSpace(actor) ? "system" : actor).ConfigureAwait(false);
                await ExecuteAsync(connection, transaction, "UPDATE job_roles.role_variant SET working_version_id = $2 WHERE variant_id = $1", cancellationToken, variant.Id, newId).ConfigureAwait(false);
                continue;
            }

            var status = await ScalarAsync(connection, transaction, "SELECT status FROM job_roles.variant_version WHERE variant_version_id = $1", cancellationToken, workingId.Value) as string ?? "";
            if (status is "draft" or "changes_requested")
                await ExecuteAsync(connection, transaction, "UPDATE job_roles.variant_version SET role_data = $2::jsonb WHERE variant_version_id = $1", cancellationToken, workingId.Value, json).ConfigureAwait(false);
        }
    }

    public async Task EnsureLifecycleBackfillAsync(CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var pending = new List<(Guid VariantId, Guid FamilyId, int Version, string Status)>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT v.variant_id, v.role_family_id, v.version, v.status
            FROM job_roles.role_variant v
            WHERE NOT EXISTS (SELECT 1 FROM job_roles.variant_version vv WHERE vv.variant_id = v.variant_id)
            """,
            connection,
            transaction))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                pending.Add((reader.GetGuid(0), reader.GetGuid(1), reader.GetInt32(2), reader.GetString(3)));
        }

        foreach (var row in pending)
        {
            var detail = await LoadDetailAsync(connection, transaction, row.FamilyId, cancellationToken).ConfigureAwait(false);
            var variant = detail.Variants.FirstOrDefault(v => v.Id == row.VariantId);
            if (variant is null)
                continue;
            var versionId = Guid.NewGuid();
            var mapped = MapLegacyStatus(row.Status);
            var json = BuildSnapshotJson(detail, variant);
            await ExecuteAsync(
                connection,
                transaction,
                """
                INSERT INTO job_roles.variant_version (
                    variant_version_id, variant_id, version_number, status, role_data, created_by, effective_date, activated_at, activated_by, approved_at, approved_by)
                VALUES ($1, $2, $3, $4, $5::jsonb, '', $6, $7, $8, $9, $10)
                """,
                cancellationToken,
                versionId,
                row.VariantId,
                row.Version,
                mapped,
                json,
                mapped == "active" ? DateOnly.FromDateTime(DateTime.UtcNow) : DBNull.Value,
                mapped == "active" ? DateTime.UtcNow : DBNull.Value,
                mapped == "active" ? "seed" : DBNull.Value,
                mapped is "approved" or "active" ? DateTime.UtcNow : DBNull.Value,
                mapped is "approved" or "active" ? "seed" : DBNull.Value).ConfigureAwait(false);
            await SetVariantPointersAsync(connection, transaction, row.VariantId, versionId, mapped, cancellationToken).ConfigureAwait(false);
            await LogStatusAsync(connection, transaction, versionId, null, mapped, "seed", "Backfilled from legacy variant", cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<RoleListSummary> ListSummaryAsync(string? competency, CancellationToken cancellationToken)
    {
        await EnsureLifecycleBackfillAsync(cancellationToken).ConfigureAwait(false);
        var list = await ListAsync(null, competency, null, cancellationToken).ConfigureAwait(false);
        var filter = competency?.Trim() ?? "";
        var useAll = filter.Length == 0 || string.Equals(filter, "All", StringComparison.OrdinalIgnoreCase);
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["Draft"] = 0,
            ["In review"] = 0,
            ["Changes requested"] = 0,
            ["Approved"] = 0,
            ["Active"] = 0,
            ["Retired"] = 0,
            ["Scheduled"] = 0,
        };
        var fully = 0;
        foreach (var family in list.Items)
        {
            var variants = useAll
                ? family.Variants
                : family.Variants.Where(v => string.Equals(v.Competency, filter, StringComparison.OrdinalIgnoreCase)).ToList();
            if (variants.Count == 0)
                continue;
            foreach (var variant in variants)
            {
                foreach (var line in variant.Versions)
                {
                    var label = DisplayLineStatus(line);
                    if (counts.ContainsKey(label))
                        counts[label]++;
                }
            }

            if (variants.All(v => v.Versions.Any(line => line.Status is "active" or "approved" or "in_review")
                                   && !v.Versions.Any(line => line.Status is "draft" or "changes_requested")))
                fully++;
        }

        var total = useAll
            ? list.Items.Count
            : list.Items.Count(f => f.Variants.Any(v => string.Equals(v.Competency, filter, StringComparison.OrdinalIgnoreCase)));
        return new RoleListSummary(useAll ? null : filter, fully, total, counts);
    }

    public async Task<SubmitResult> SubmitVersionsAsync(IReadOnlyList<Guid> variantVersionIds, string? comment, string actor, CancellationToken cancellationToken)
    {
        if (variantVersionIds.Count == 0)
            throw Bad("Choose at least one competency variant to submit.");
        await EnsureLifecycleBackfillAsync(cancellationToken).ConfigureAwait(false);
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var results = new List<VariantStatusResult>();
        foreach (var versionId in variantVersionIds.Distinct())
        {
            var head = await VersionHeadAsync(connection, transaction, versionId, cancellationToken).ConfigureAwait(false);
            if (head.Status is not ("draft" or "changes_requested"))
                throw Conflict($"Version {head.VersionNumber} is already {DisplayStatus(head.Status)}.");
            var detail = await LoadDetailAsync(connection, transaction, head.FamilyId, cancellationToken).ConfigureAwait(false);
            var variant = detail.Variants.Single(v => v.Id == head.VariantId);
            JobRoleRules.RequireClear(await ValidateVariantAsync(connection, transaction, detail, variant, cancellationToken).ConfigureAwait(false), "Submit");
            var round = await NextRoundAsync(connection, transaction, versionId, cancellationToken).ConfigureAwait(false);
            var lead = await LeadForCompetencyAsync(connection, transaction, head.Competency, cancellationToken).ConfigureAwait(false);
            var requestId = Guid.NewGuid();
            await ExecuteAsync(
                connection,
                transaction,
                """
                INSERT INTO job_roles.review_request (
                    review_request_id, variant_version_id, competency, assigned_lead, round_number, status, submitted_by, submitted_at)
                VALUES ($1, $2, $3, $4, $5, 'open', $6, now())
                """,
                cancellationToken,
                requestId,
                versionId,
                head.Competency,
                lead,
                round,
                actor).ConfigureAwait(false);
            await TransitionVersionAsync(connection, transaction, versionId, head.Status, "in_review", actor, comment ?? "Submitted for review", cancellationToken).ConfigureAwait(false);
            await EventAsync(connection, transaction, head.FamilyId, head.VariantId, "submit", head.Status, "in_review", actor, comment, cancellationToken).ConfigureAwait(false);
            await ExecuteAsync(connection, transaction, "UPDATE job_roles.role_variant SET status = 'Submitted', submitted_at = now() WHERE variant_id = $1", cancellationToken, head.VariantId).ConfigureAwait(false);
            results.Add(new VariantStatusResult(head.VariantId, "In review"));
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new SubmitResult(results);
    }

    public async Task<VariantStatusResult> DecideReviewAsync(Guid variantId, string decision, string? comment, string actor, CancellationToken cancellationToken)
    {
        return await DecideAsync(variantId, decision, comment, actor, cancellationToken).ConfigureAwait(false);
    }

    public async Task<ActivationQueue> GetActivationQueueAsync(CancellationToken cancellationToken)
    {
        var centre = await GetActivationCentreAsync(cancellationToken).ConfigureAwait(false);
        static DateOnly? ToDate(DateTimeOffset? at) => at is null ? null : DateOnly.FromDateTime(at.Value.UtcDateTime);
        var ready = centre.Pending
            .Where(row => !row.Blocked)
            .Select(row => new ActivationQueueRow(
                row.VariantVersionId,
                row.VariantId,
                row.RoleName,
                row.RoleCode,
                row.Competency,
                row.Version,
                row.ApprovedBy,
                row.ApprovedAt,
                row.Replaces is null ? "New — no live version" : $"v{row.Replaces.Version} — live since {row.Replaces.EffectiveFrom:d MMM yyyy}",
                null))
            .ToList();
        var scheduled = centre.Scheduled
            .Select(row => new ActivationQueueRow(
                row.VariantVersionId,
                row.VariantId,
                row.RoleName,
                row.RoleCode,
                row.Competency,
                row.Version,
                null,
                null,
                null,
                ToDate(row.GoLiveAt)))
            .ToList();
        var recent = centre.Recent
            .Select(row => new ActivationQueueRow(
                row.VariantVersionId,
                Guid.Empty,
                row.RoleName,
                row.RoleCode,
                row.Competency,
                row.Version,
                row.ActivatedBy,
                row.GoLiveAt,
                null,
                ToDate(row.GoLiveAt)))
            .ToList();
        return new ActivationQueue(
            ready,
            scheduled,
            recent,
            centre.Summary.ReadyCount,
            centre.Summary.ScheduledCount,
            centre.Summary.RecentCount);
    }

    public async Task<ActivateResult> ActivateVersionAsync(Guid variantVersionId, DateOnly effectiveFrom, string actor, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var mode = effectiveFrom > today ? "scheduled" : "now";
        var goLive = mode == "scheduled"
            ? new DateTimeOffset(effectiveFrom.ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc))
            : (DateTimeOffset?)null;
        var result = await CommitActivationsAsync(
            new ActivationCommitRequest([variantVersionId], mode, goLive, "competency_managers", null),
            actor,
            cancellationToken).ConfigureAwait(false);
        if (result.Skipped.Count > 0)
            throw Conflict(result.Skipped[0].Reason);
        return new ActivateResult(variantVersionId, mode == "scheduled" ? "Scheduled" : "Active", effectiveFrom, 0);
    }

    public async Task<BulkActivateResult> ActivateVersionsAsync(IReadOnlyList<Guid> variantVersionIds, DateOnly effectiveFrom, string actor, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var mode = effectiveFrom > today ? "scheduled" : "now";
        var goLive = mode == "scheduled"
            ? new DateTimeOffset(effectiveFrom.ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc))
            : (DateTimeOffset?)null;
        var result = await CommitActivationsAsync(
            new ActivationCommitRequest(variantVersionIds, mode, goLive, "competency_managers", null),
            actor,
            cancellationToken).ConfigureAwait(false);
        return new BulkActivateResult(result.Activated, result.Scheduled, result.Skipped);
    }

    public Task CancelScheduledAsync(Guid variantVersionId, string actor, CancellationToken cancellationToken) =>
        CancelScheduledActivationForVersionAsync(variantVersionId, actor, cancellationToken);

    public async Task<Guid> ReviseVariantAsync(Guid variantId, string actor, CancellationToken cancellationToken)
    {
        await EnsureLifecycleBackfillAsync(cancellationToken).ConfigureAwait(false);
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var activeId = await ScalarAsync(connection, transaction, "SELECT active_version_id FROM job_roles.role_variant WHERE variant_id = $1", cancellationToken, variantId) as Guid?;
        if (activeId is null)
            throw Conflict("Only an active competency variant can be revised.");
        var head = await VersionHeadAsync(connection, transaction, activeId.Value, cancellationToken).ConfigureAwait(false);
        if (await ScalarAsync(connection, transaction, "SELECT working_version_id FROM job_roles.role_variant WHERE variant_id = $1", cancellationToken, variantId) is Guid existing)
        {
            var working = await VersionHeadAsync(connection, transaction, existing, cancellationToken).ConfigureAwait(false);
            if (working.Status is "draft" or "changes_requested")
                throw Conflict("A draft of this competency variant is already open.");
        }

        var nextVersion = head.VersionNumber + 1;
        var newId = Guid.NewGuid();
        await using (var cmd = new NpgsqlCommand(
            """
            INSERT INTO job_roles.variant_version (variant_version_id, variant_id, version_number, status, role_data, created_by)
            SELECT $1, variant_id, $2, 'draft', role_data, $3
            FROM job_roles.variant_version WHERE variant_version_id = $4
            """,
            connection,
            transaction))
        {
            cmd.Parameters.AddWithValue(newId);
            cmd.Parameters.AddWithValue(nextVersion);
            cmd.Parameters.AddWithValue(actor);
            cmd.Parameters.AddWithValue(activeId.Value);
            await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await ExecuteAsync(connection, transaction, "UPDATE job_roles.role_variant SET working_version_id = $2, status = 'Draft' WHERE variant_id = $1", cancellationToken, variantId, newId).ConfigureAwait(false);
        await LogStatusAsync(connection, transaction, newId, null, "draft", actor, $"Revised · draft v{nextVersion} created from v{head.VersionNumber}", cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return newId;
    }

    public async Task<BenchmarkCycleResult> StartBenchmarkCycleAsync(string name, DateOnly startDate, IReadOnlyList<string> competencies, string actor, CancellationToken cancellationToken)
    {
        await EnsureLifecycleBackfillAsync(cancellationToken).ConfigureAwait(false);
        var wanted = competencies.Where(c => c.Trim().Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var cycleId = Guid.NewGuid();
        await ExecuteAsync(
            connection,
            transaction,
            """
            INSERT INTO job_roles.benchmark_cycle (cycle_id, name, start_date, status, created_by)
            VALUES ($1, $2, $3, 'open', $4)
            """,
            cancellationToken,
            cycleId,
            name.Trim(),
            startDate,
            actor).ConfigureAwait(false);
        var created = 0;
        var skipped = 0;
        var activeRows = new List<(Guid VariantId, int VersionNumber, string RoleData, string Competency)>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT vv.variant_id, vv.version_number, vv.role_data::text, c.display_name
            FROM job_roles.variant_version vv
            JOIN job_roles.role_variant v ON v.variant_id = vv.variant_id
            JOIN skill_language.competency c ON c.competency_id = v.competency_id
            WHERE vv.status = 'active'
            """,
            connection,
            transaction))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                activeRows.Add((reader.GetGuid(0), reader.GetInt32(1), reader.GetString(2), reader.GetString(3)));
        }

        foreach (var row in activeRows)
        {
            if (wanted.Count > 0 && !wanted.Contains(row.Competency))
                continue;
            if (await ScalarAsync(connection, transaction,
                    "SELECT 1 FROM job_roles.role_variant WHERE variant_id = $1 AND working_version_id IS NOT NULL",
                    cancellationToken,
                    row.VariantId) is not null)
            {
                skipped++;
                continue;
            }

            var newId = Guid.NewGuid();
            var next = row.VersionNumber + 1;
            await ExecuteAsync(
                connection,
                transaction,
                """
                INSERT INTO job_roles.variant_version (variant_version_id, variant_id, version_number, cycle_id, status, role_data, created_by)
                VALUES ($1, $2, $3, $4, 'draft', $5::jsonb, $6)
                """,
                cancellationToken,
                newId,
                row.VariantId,
                next,
                cycleId,
                row.RoleData,
                actor).ConfigureAwait(false);
            await ExecuteAsync(connection, transaction, "UPDATE job_roles.role_variant SET working_version_id = $2 WHERE variant_id = $1", cancellationToken, row.VariantId, newId).ConfigureAwait(false);
            await LogStatusAsync(connection, transaction, newId, null, "draft", actor, $"Cycle {name.Trim()}", cancellationToken).ConfigureAwait(false);
            created++;
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new BenchmarkCycleResult(cycleId, name.Trim(), created, skipped);
    }

    public async Task<BenchmarkCycleList> ListBenchmarkCyclesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var heads = new List<(Guid Id, string Name, DateOnly StartDate, DateOnly? EndDate, string Status, DateTimeOffset CreatedAt, int VariantCount)>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT c.cycle_id, c.name, c.start_date, c.end_date, c.status, c.created_at,
                   COUNT(vv.variant_version_id)::int AS variant_count
            FROM job_roles.benchmark_cycle c
            LEFT JOIN job_roles.variant_version vv ON vv.cycle_id = c.cycle_id
            GROUP BY c.cycle_id, c.name, c.start_date, c.end_date, c.status, c.created_at
            ORDER BY c.start_date DESC, c.created_at DESC
            """,
            connection))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                heads.Add((
                    reader.GetGuid(0),
                    reader.GetString(1),
                    reader.GetFieldValue<DateOnly>(2),
                    reader.IsDBNull(3) ? null : reader.GetFieldValue<DateOnly>(3),
                    reader.GetString(4),
                    reader.GetFieldValue<DateTimeOffset>(5),
                    reader.GetInt32(6)));
            }
        }

        var items = new List<BenchmarkCycleListItem>();
        foreach (var head in heads)
        {
            var counts = await LoadCycleStatusCountsAsync(connection, null, head.Id, cancellationToken).ConfigureAwait(false);
            items.Add(new BenchmarkCycleListItem(head.Id, head.Name, head.StartDate, head.EndDate, head.Status, head.CreatedAt, head.VariantCount, counts));
        }

        return new BenchmarkCycleList(items);
    }

    public async Task<BenchmarkCycleDetail> GetBenchmarkCycleAsync(Guid cycleId, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        string name;
        DateOnly startDate;
        DateOnly? endDate;
        string status;
        DateTimeOffset createdAt;
        string createdBy;
        await using (var command = new NpgsqlCommand(
            "SELECT name, start_date, end_date, status, created_at, created_by FROM job_roles.benchmark_cycle WHERE cycle_id = $1",
            connection))
        {
            command.Parameters.AddWithValue(cycleId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw Missing("That benchmark cycle was not found.");
            name = reader.GetString(0);
            startDate = reader.GetFieldValue<DateOnly>(1);
            endDate = reader.IsDBNull(2) ? null : reader.GetFieldValue<DateOnly>(2);
            status = reader.GetString(3);
            createdAt = reader.GetFieldValue<DateTimeOffset>(4);
            createdBy = reader.GetString(5);
        }

        var variants = await LoadCycleVariantRowsAsync(connection, null, cycleId, cancellationToken).ConfigureAwait(false);
        return new BenchmarkCycleDetail(cycleId, name, startDate, endDate, status, createdAt, createdBy, variants);
    }

    public async Task<VariantVersionProfile> GetVariantVersionAsync(Guid variantVersionId, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        Guid familyId;
        Guid variantId;
        string roleName;
        string roleCode;
        string competency;
        int versionNumber;
        string versionStatus;
        DateOnly? scheduledFor;
        DateOnly? effectiveFrom;
        Guid? cycleId;
        string? cycleName;
        DateOnly? cycleStart;
        string? cycleStatus;
        int round;
        string roleData;
        await using (var command = new NpgsqlCommand(
            """
            SELECT f.role_family_id, v.variant_id, f.name, f.code, c.display_name,
                   vv.version_number, vv.status, vv.scheduled_for, vv.effective_date,
                   bc.cycle_id, bc.name, bc.start_date, bc.status,
                   vv.role_data::text,
                   COALESCE((SELECT MAX(r.round_number) FROM job_roles.review_request r WHERE r.variant_version_id = vv.variant_version_id), 0)
            FROM job_roles.variant_version vv
            JOIN job_roles.role_variant v ON v.variant_id = vv.variant_id
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            JOIN skill_language.competency c ON c.competency_id = v.competency_id
            LEFT JOIN job_roles.benchmark_cycle bc ON bc.cycle_id = vv.cycle_id
            WHERE vv.variant_version_id = $1
            """,
            connection))
        {
            command.Parameters.AddWithValue(variantVersionId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw Missing("That variant version was not found.");
            familyId = reader.GetGuid(0);
            variantId = reader.GetGuid(1);
            roleName = reader.GetString(2);
            roleCode = reader.GetString(3);
            competency = reader.GetString(4);
            versionNumber = reader.GetInt32(5);
            versionStatus = reader.GetString(6);
            scheduledFor = reader.IsDBNull(7) ? null : reader.GetFieldValue<DateOnly>(7);
            effectiveFrom = reader.IsDBNull(8) ? null : reader.GetFieldValue<DateOnly>(8);
            cycleId = reader.IsDBNull(9) ? null : reader.GetGuid(9);
            cycleName = reader.IsDBNull(10) ? null : reader.GetString(10);
            cycleStart = reader.IsDBNull(11) ? null : reader.GetFieldValue<DateOnly>(11);
            cycleStatus = reader.IsDBNull(12) ? null : reader.GetString(12);
            roleData = reader.GetString(13);
            round = reader.GetInt32(14);
        }

        var detail = await LoadDetailAsync(connection, null, familyId, cancellationToken).ConfigureAwait(false);
        detail = ApplyRoleDataSnapshot(detail, variantId, versionNumber, versionStatus, roleData);
        return new VariantVersionProfile(
            variantVersionId,
            familyId,
            roleName,
            roleCode,
            variantId,
            competency,
            versionNumber,
            versionStatus,
            round,
            scheduledFor,
            effectiveFrom,
            cycleId,
            cycleName,
            cycleStart,
            cycleStatus,
            detail);
    }

    public async Task<StatusHistoryList> GetStatusHistoryAsync(Guid variantId, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var items = new List<StatusHistoryEntry>();
        await using var command = new NpgsqlCommand(
            """
            SELECT h.status_history_id, h.changed_at, h.old_status, h.new_status, h.changed_by, h.note
            FROM job_roles.status_history h
            JOIN job_roles.variant_version vv ON vv.variant_version_id = h.variant_version_id
            WHERE vv.variant_id = $1
            ORDER BY h.changed_at DESC
            LIMIT 200
            """,
            connection);
        command.Parameters.AddWithValue(variantId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            items.Add(new StatusHistoryEntry(
                reader.GetGuid(0),
                reader.GetFieldValue<DateTimeOffset>(1),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5)));
        }

        return new StatusHistoryList(items);
    }

    public async Task<ReviewCommentList> GetOpenCommentsAsync(Guid variantVersionId, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var items = new List<ReviewComment>();
        await using var command = new NpgsqlCommand(
            """
            SELECT c.review_comment_id, c.comment_type, sk.public_code, sk.display_name, c.level_code,
                   c.current_target, c.suggested_target, c.comment_text, c.status, c.author_id, c.created_at
            FROM job_roles.review_comment c
            JOIN job_roles.review_request r ON r.review_request_id = c.review_request_id
            LEFT JOIN skill_language.skill sk ON sk.skill_id = c.skill_id
            WHERE r.variant_version_id = $1 AND c.status IN ('open', 'accepted')
            ORDER BY c.created_at
            """,
            connection);
        command.Parameters.AddWithValue(variantVersionId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            items.Add(new ReviewComment(
                reader.GetGuid(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.IsDBNull(5) ? null : reader.GetInt16(5),
                reader.IsDBNull(6) ? null : reader.GetInt16(6),
                reader.GetString(7),
                reader.GetString(8),
                reader.GetString(9),
                reader.GetFieldValue<DateTimeOffset>(10)));
        }

        return new ReviewCommentList(items);
    }

    public async Task AcceptCommentAsync(Guid commentId, string actor, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        Guid versionId;
        string? skillCode;
        string? level;
        int? suggested;
        await using (var command = new NpgsqlCommand(
            """
            SELECT r.variant_version_id, sk.public_code, c.level_code, c.suggested_target
            FROM job_roles.review_comment c
            JOIN job_roles.review_request r ON r.review_request_id = c.review_request_id
            LEFT JOIN skill_language.skill sk ON sk.skill_id = c.skill_id
            WHERE c.review_comment_id = $1 AND c.comment_type = 'suggestion'
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(commentId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw Missing("That suggestion was not found.");
            versionId = reader.GetGuid(0);
            skillCode = reader.IsDBNull(1) ? null : reader.GetString(1);
            level = reader.IsDBNull(2) ? null : reader.GetString(2);
            suggested = reader.IsDBNull(3) ? null : reader.GetInt16(3);
        }

        if (skillCode is null || level is null || suggested is null)
            throw Bad("That suggestion is incomplete.");
        var head = await VersionHeadAsync(connection, transaction, versionId, cancellationToken).ConfigureAwait(false);
        await ApplyTargetPatchAsync(connection, transaction, head.FamilyId, skillCode, level, suggested.Value, cancellationToken).ConfigureAwait(false);
        var detail = await LoadDetailAsync(connection, transaction, head.FamilyId, cancellationToken).ConfigureAwait(false);
        var variant = detail.Variants.Single(v => v.Id == head.VariantId);
        JobRoleRules.RequireClear(await ValidateVariantAsync(connection, transaction, detail, variant, cancellationToken).ConfigureAwait(false), "Accept suggestion");
        var json = BuildSnapshotJson(detail, variant);
        await ExecuteAsync(connection, transaction, "UPDATE job_roles.variant_version SET role_data = $2::jsonb WHERE variant_version_id = $1", cancellationToken, versionId, json).ConfigureAwait(false);
        await ExecuteAsync(connection, transaction, "UPDATE job_roles.review_comment SET status = 'accepted', resolved_by = $2, resolved_at = now() WHERE review_comment_id = $1", cancellationToken, commentId, actor).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task ResolveCommentAsync(Guid commentId, string actor, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        if (await ScalarAsync(connection, null, "SELECT 1 FROM job_roles.review_comment WHERE review_comment_id = $1", cancellationToken, commentId) is null)
            throw Missing("That comment was not found.");
        await ExecuteAsync(connection, null,
            "UPDATE job_roles.review_comment SET status = 'resolved', resolved_by = $2, resolved_at = now() WHERE review_comment_id = $1",
            cancellationToken, commentId, actor).ConfigureAwait(false);
    }

    private static async Task ApplyTargetPatchAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid familyId,
        string skillCode,
        string level,
        int target,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            UPDATE job_roles.role_skill_target rst
            SET target_level = $4
            FROM job_roles.role_skill rs
            JOIN skill_language.skill sk ON sk.skill_id = rs.skill_id
            JOIN job_roles.role_level rl ON rl.role_family_id = rs.role_family_id AND rl.level_code = $3
            WHERE rst.role_skill_id = rs.role_skill_id AND rst.role_level_id = rl.role_level_id
              AND rs.role_family_id = $1 AND sk.public_code = $2
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(familyId);
        command.Parameters.AddWithValue(skillCode);
        command.Parameters.AddWithValue(level);
        command.Parameters.AddWithValue(target);
        if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0)
            throw new JobRoleException(422, "validation", "That skill and level are not on the role.");
    }

    private async Task ActivateVersionNowAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        VersionHead head,
        Guid versionId,
        DateOnly effectiveFrom,
        string actor,
        CancellationToken cancellationToken)
    {
        var previous = await ScalarAsync(connection, transaction, "SELECT active_version_id FROM job_roles.role_variant WHERE variant_id = $1", cancellationToken, head.VariantId) as Guid?;
        if (previous is Guid prev && prev != versionId)
        {
            await TransitionVersionAsync(connection, transaction, prev, "active", "retired", actor, $"Replaced on {effectiveFrom:yyyy-MM-dd}", cancellationToken).ConfigureAwait(false);
            await ExecuteAsync(connection, transaction, "UPDATE job_roles.variant_version SET effective_date = $2 WHERE variant_version_id = $1", cancellationToken, prev, effectiveFrom).ConfigureAwait(false);
        }

        await ExecuteAsync(
            connection,
            transaction,
            """
            UPDATE job_roles.variant_version
            SET status = 'active',
                effective_date = $2,
                scheduled_for = NULL,
                activated_by = $3,
                activated_at = now()
            WHERE variant_version_id = $1
            """,
            cancellationToken,
            versionId,
            effectiveFrom,
            actor).ConfigureAwait(false);
        await LogStatusAsync(connection, transaction, versionId, "approved", "active", actor, "Activated", cancellationToken).ConfigureAwait(false);
        var approvedBy = await ScalarAsync(
            connection,
            transaction,
            "SELECT approved_by FROM job_roles.variant_version WHERE variant_version_id = $1",
            cancellationToken,
            versionId) as string;
        var approvedAt = await ScalarAsync(
            connection,
            transaction,
            "SELECT approved_at FROM job_roles.variant_version WHERE variant_version_id = $1",
            cancellationToken,
            versionId);
        await ExecuteAsync(
            connection,
            transaction,
            """
            UPDATE job_roles.role_variant
            SET active_version_id = $2,
                working_version_id = NULL,
                status = 'Active',
                activated_at = now(),
                effective_from = $3,
                approved_by = COALESCE(approved_by, $4, $5),
                approved_at = COALESCE(approved_at, $6::timestamptz, now())
            WHERE variant_id = $1
            """,
            cancellationToken,
            head.VariantId,
            versionId,
            effectiveFrom,
            string.IsNullOrWhiteSpace(approvedBy) ? actor : approvedBy,
            actor,
            approvedAt ?? (object)DBNull.Value).ConfigureAwait(false);
        await EventAsync(connection, transaction, head.FamilyId, head.VariantId, "activate", "Approved", "Active", actor, null, cancellationToken).ConfigureAwait(false);
    }

    private async Task<List<ActivationQueueRow>> LoadActivationRowsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        string status,
        bool scheduledOnly,
        DateOnly today,
        CancellationToken cancellationToken,
        bool recent = false)
    {
        var rows = new List<ActivationQueueRow>();
        var sql = recent
            ? """
              SELECT vv.variant_version_id, vv.variant_id, f.name, f.code, c.display_name, vv.version_number,
                     vv.approved_by, vv.approved_at, vv.scheduled_for, vv.effective_date
              FROM job_roles.variant_version vv
              JOIN job_roles.role_variant v ON v.variant_id = vv.variant_id
              JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
              JOIN skill_language.competency c ON c.competency_id = v.competency_id
              WHERE vv.status = 'active' AND vv.activated_at >= (now() - interval '90 days')
              ORDER BY vv.activated_at DESC
              LIMIT 20
              """
            : scheduledOnly
                ? """
                  SELECT vv.variant_version_id, vv.variant_id, f.name, f.code, c.display_name, vv.version_number,
                         vv.approved_by, vv.approved_at, vv.scheduled_for, vv.effective_date
                  FROM job_roles.variant_version vv
                  JOIN job_roles.role_variant v ON v.variant_id = vv.variant_id
                  JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
                  JOIN skill_language.competency c ON c.competency_id = v.competency_id
                  WHERE vv.status = 'approved' AND vv.scheduled_for IS NOT NULL AND vv.scheduled_for > $1
                  ORDER BY vv.scheduled_for, f.name
                  """
                : """
                  SELECT vv.variant_version_id, vv.variant_id, f.name, f.code, c.display_name, vv.version_number,
                         vv.approved_by, vv.approved_at, vv.scheduled_for, vv.effective_date
                  FROM job_roles.variant_version vv
                  JOIN job_roles.role_variant v ON v.variant_id = vv.variant_id
                  JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
                  JOIN skill_language.competency c ON c.competency_id = v.competency_id
                  WHERE vv.status = 'approved' AND (vv.scheduled_for IS NULL OR vv.scheduled_for <= $1)
                  ORDER BY f.name, c.display_name
                  """;
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        if (!recent)
            command.Parameters.AddWithValue(today);

        var pending = new List<(Guid VersionId, Guid VariantId, string Name, string Code, string Comp, int Ver, string? ApprovedBy, DateTimeOffset? ApprovedAt, DateOnly? Scheduled)>();
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                pending.Add((
                    reader.GetGuid(0),
                    reader.GetGuid(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetInt32(5),
                    reader.IsDBNull(6) ? null : reader.GetString(6),
                    reader.IsDBNull(7) ? null : reader.GetFieldValue<DateTimeOffset>(7),
                    reader.IsDBNull(8) ? null : reader.GetFieldValue<DateOnly>(8)));
            }
        }

        foreach (var row in pending)
        {
            var replaces = await ReplacesLabelAsync(connection, transaction, row.VariantId, cancellationToken).ConfigureAwait(false);
            rows.Add(new ActivationQueueRow(
                row.VersionId,
                row.VariantId,
                row.Name,
                row.Code,
                row.Comp,
                row.Ver,
                row.ApprovedBy,
                row.ApprovedAt,
                replaces,
                row.Scheduled));
        }

        return rows;
    }

    private static async Task<string?> ReplacesLabelAsync(NpgsqlConnection connection, NpgsqlTransaction? transaction, Guid variantId, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT version_number, effective_date
            FROM job_roles.variant_version
            WHERE variant_id = $1 AND status = 'active'
            ORDER BY version_number DESC
            LIMIT 1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(variantId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return "New — no live version";
        var version = reader.GetInt32(0);
        var from = reader.IsDBNull(1) ? "" : reader.GetFieldValue<DateOnly>(1).ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
        return $"v{version} — live since {from}";
    }

    private async Task<List<VariantVersionSummary>> LoadVersionLinesAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        Guid variantId,
        CancellationToken cancellationToken)
    {
        var lines = new List<VariantVersionSummary>();
        await using var command = new NpgsqlCommand(
            """
            SELECT vv.variant_version_id, vv.version_number, vv.status, vv.scheduled_for, vv.effective_date,
                   COALESCE((SELECT MAX(r.round_number) FROM job_roles.review_request r WHERE r.variant_version_id = vv.variant_version_id), 0)
            FROM job_roles.variant_version vv
            WHERE vv.variant_id = $1
            ORDER BY vv.version_number DESC
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(variantId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            lines.Add(new VariantVersionSummary(
                reader.GetGuid(0),
                reader.GetInt32(1),
                reader.GetString(2),
                reader.GetInt32(5),
                reader.IsDBNull(3) ? null : reader.GetFieldValue<DateOnly>(3),
                reader.IsDBNull(4) ? null : reader.GetFieldValue<DateOnly>(4)));
        }

        return lines;
    }

    private sealed record VersionHead(
        Guid VersionId,
        Guid VariantId,
        Guid FamilyId,
        string Competency,
        int VersionNumber,
        string Status,
        DateOnly? ScheduledFor);

    private async Task<VersionHead> VersionHeadAsync(NpgsqlConnection connection, NpgsqlTransaction? transaction, Guid versionId, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT vv.variant_version_id, vv.variant_id, v.role_family_id, c.display_name, vv.version_number, vv.status, vv.scheduled_for
            FROM job_roles.variant_version vv
            JOIN job_roles.role_variant v ON v.variant_id = vv.variant_id
            JOIN skill_language.competency c ON c.competency_id = v.competency_id
            WHERE vv.variant_version_id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(versionId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw Missing("That variant version was not found.");
        return new VersionHead(
            reader.GetGuid(0),
            reader.GetGuid(1),
            reader.GetGuid(2),
            reader.GetString(3),
            reader.GetInt32(4),
            reader.GetString(5),
            reader.IsDBNull(6) ? null : reader.GetFieldValue<DateOnly>(6));
    }

    private static async Task<int> NextRoundAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid versionId, CancellationToken cancellationToken)
    {
        var current = await ScalarAsync(connection, transaction,
            "SELECT COALESCE(MAX(round_number), 0) FROM job_roles.review_request WHERE variant_version_id = $1",
            cancellationToken,
            versionId) as int? ?? 0;
        return current + 1;
    }

    private static async Task<string> LeadForCompetencyAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, string competency, CancellationToken cancellationToken)
    {
        if (!LevelCatalog.PracticeCodes.TryGetValue(competency, out var codes))
            return "";
        await using var command = new NpgsqlCommand(
            "SELECT subject_id FROM access.practice_scope WHERE practice_code = ANY ($1) LIMIT 1",
            connection,
            transaction);
        command.Parameters.Add(new NpgsqlParameter { Value = codes });
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string ?? "";
    }

    private async Task<RoleValidation> ValidateVariantAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        RoleDetail detail,
        VariantView variant,
        CancellationToken cancellationToken)
    {
        var draft = DetailToDraft(detail);
        draft.Variants.Clear();
        var slice = new DraftVariant { Competency = variant.Competency, Notes = variant.Notes };
        foreach (var track in variant.EnabledTracks)
            slice.EnabledTracks.Add(track);
        foreach (var excluded in variant.ExcludedSkills)
            slice.Excluded.Add(excluded);
        slice.Overrides.AddRange(variant.Overrides.Select(o => new DraftOverride { SkillId = o.SkillId, Level = o.Level, Target = o.Target }));
        foreach (var extra in variant.ExtraSkills)
        {
            var extraRow = new DraftExtra { SkillId = extra.SkillId, Track = extra.Track, IsCore = extra.IsCore };
            foreach (var pair in extra.Targets)
                extraRow.Targets[pair.Key] = pair.Value;
            slice.Extras.Add(extraRow);
        }

        draft.Variants.Add(slice);
        return await InspectAsync(connection, transaction, draft, cancellationToken).ConfigureAwait(false);
    }

    private static string BuildSnapshotJson(RoleDetail detail, VariantView variant) =>
        JsonSerializer.Serialize(new { familyCode = detail.Code, familyName = detail.Name, variant }, SnapshotJson);

    private sealed class RoleDataSnapshot
    {
        public VariantView? Variant { get; set; }
    }

    private static RoleDetail ApplyRoleDataSnapshot(RoleDetail detail, Guid variantId, int versionNumber, string versionStatus, string roleDataJson)
    {
        RoleDataSnapshot? snapshot;
        try
        {
            snapshot = JsonSerializer.Deserialize<RoleDataSnapshot>(roleDataJson, SnapshotJson);
        }
        catch (JsonException)
        {
            snapshot = null;
        }

        var snapshotVariant = snapshot?.Variant;
        if (snapshotVariant is null)
            return detail;
        var merged = snapshotVariant with
        {
            Id = variantId,
            Version = versionNumber,
            Status = versionStatus,
        };
        var variants = detail.Variants.Select(variant => variant.Id == variantId ? merged : variant).ToList();
        if (variants.All(variant => variant.Id != variantId))
            variants.Add(merged);
        return detail with { Variants = variants };
    }

    private static async Task<IReadOnlyDictionary<string, int>> LoadCycleStatusCountsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        Guid cycleId,
        CancellationToken cancellationToken)
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        await using var command = new NpgsqlCommand(
            """
            SELECT status, COUNT(*)::int
            FROM job_roles.variant_version
            WHERE cycle_id = $1
            GROUP BY status
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(cycleId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            counts[reader.GetString(0)] = reader.GetInt32(1);
        return counts;
    }

    private static async Task<IReadOnlyList<BenchmarkCycleVariantRow>> LoadCycleVariantRowsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        Guid cycleId,
        CancellationToken cancellationToken)
    {
        var rows = new List<BenchmarkCycleVariantRow>();
        await using var command = new NpgsqlCommand(
            """
            SELECT vv.variant_version_id, f.role_family_id, f.name, f.code, vv.variant_id, c.display_name,
                   vv.version_number, vv.status, vv.scheduled_for, vv.effective_date,
                   COALESCE((SELECT MAX(r.round_number) FROM job_roles.review_request r WHERE r.variant_version_id = vv.variant_version_id), 0)
            FROM job_roles.variant_version vv
            JOIN job_roles.role_variant v ON v.variant_id = vv.variant_id
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            JOIN skill_language.competency c ON c.competency_id = v.competency_id
            WHERE vv.cycle_id = $1
            ORDER BY f.name, c.display_name
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(cycleId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new BenchmarkCycleVariantRow(
                reader.GetGuid(0),
                reader.GetGuid(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetGuid(4),
                reader.GetString(5),
                reader.GetInt32(6),
                reader.GetString(7),
                reader.GetInt32(10),
                reader.IsDBNull(8) ? null : reader.GetFieldValue<DateOnly>(8),
                reader.IsDBNull(9) ? null : reader.GetFieldValue<DateOnly>(9)));
        }

        return rows;
    }

    private static async Task SetVariantPointersAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid variantId,
        Guid versionId,
        string status,
        CancellationToken cancellationToken)
    {
        if (status == "active")
            await ExecuteAsync(connection, transaction, "UPDATE job_roles.role_variant SET active_version_id = $2, working_version_id = NULL WHERE variant_id = $1", cancellationToken, variantId, versionId).ConfigureAwait(false);
        else if (status is "draft" or "in_review" or "changes_requested" or "approved")
            await ExecuteAsync(connection, transaction, "UPDATE job_roles.role_variant SET working_version_id = $2 WHERE variant_id = $1", cancellationToken, variantId, versionId).ConfigureAwait(false);
    }

    private static async Task TransitionVersionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid versionId,
        string from,
        string to,
        string actor,
        string note,
        CancellationToken cancellationToken)
    {
        await ExecuteAsync(connection, transaction, "UPDATE job_roles.variant_version SET status = $2 WHERE variant_version_id = $1", cancellationToken, versionId, to).ConfigureAwait(false);
        await LogStatusAsync(connection, transaction, versionId, from, to, actor, note, cancellationToken).ConfigureAwait(false);
    }

    private static async Task LogStatusAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid versionId,
        string? oldStatus,
        string newStatus,
        string actor,
        string note,
        CancellationToken cancellationToken)
    {
        await ExecuteAsync(
            connection,
            transaction,
            """
            INSERT INTO job_roles.status_history (status_history_id, variant_version_id, old_status, new_status, changed_by, note)
            VALUES ($1, $2, $3, $4, $5, $6)
            """,
            cancellationToken,
            Guid.NewGuid(),
            versionId,
            (object?)oldStatus ?? DBNull.Value,
            newStatus,
            actor,
            note).ConfigureAwait(false);
    }

    private static string MapLegacyStatus(string status) => status switch
    {
        "Submitted" => "in_review",
        "Approved" => "approved",
        "Active" => "active",
        "Retired" => "retired",
        _ => "draft",
    };

    private static string DisplayLineStatus(VariantVersionSummary line)
    {
        if (line.Status == "approved" && line.ScheduledFor is not null && line.ScheduledFor > DateOnly.FromDateTime(DateTime.UtcNow))
            return "Scheduled";
        return DisplayStatus(line.Status) ?? line.Status;
    }

}