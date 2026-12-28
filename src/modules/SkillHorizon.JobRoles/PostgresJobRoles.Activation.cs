using Npgsql;

namespace SkillHorizon.JobRoles;

public sealed partial class PostgresJobRoles
{
    public async Task<ActivationCentreView> GetActivationCentreAsync(CancellationToken cancellationToken)
    {
        await EnsureLifecycleBackfillAsync(cancellationToken).ConfigureAwait(false);
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var skillCodes = await LoadSkillCodeSetAsync(connection, cancellationToken).ConfigureAwait(false);
        var audience = await LoadAudienceMapAsync(connection, cancellationToken).ConfigureAwait(false);
        var pendingRaw = await LoadPendingVersionRowsAsync(connection, cancellationToken).ConfigureAwait(false);
        var pending = new List<ActivationPendingRow>();
        var blockedCount = 0;
        foreach (var row in pendingRaw)
        {
            var built = await BuildPendingRowAsync(connection, null, row, skillCodes, audience, cancellationToken).ConfigureAwait(false);
            pending.Add(built);
            if (built.Blocked)
                blockedCount++;
        }

        var scheduled = await LoadScheduledRowsAsync(connection, cancellationToken).ConfigureAwait(false);
        var recent = await LoadRecentActivationRowsAsync(connection, cancellationToken).ConfigureAwait(false);
        var readyCount = pending.Count - blockedCount;
        return new ActivationCentreView(
            new ActivationCentreSummary(readyCount, blockedCount, scheduled.Count, recent.Count),
            pending,
            scheduled,
            recent);
    }

    public Task<ActivationCheckBundle> GetActivationChecksAsync(Guid variantVersionId, CancellationToken cancellationToken) =>
        LoadCheckBundleAsync(variantVersionId, cancellationToken);

    public async Task<IReadOnlyList<ActivationAudienceRow>> GetActivationAudienceAsync(CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var map = await LoadAudienceMapAsync(connection, cancellationToken).ConfigureAwait(false);
        return LevelCatalog.PracticeCodes.Keys
            .Select(name => new ActivationAudienceRow(
                name,
                map.TryGetValue(name, out var counts) ? counts.Managers : 0,
                map.TryGetValue(name, out counts) ? counts.Employees : 0))
            .ToList();
    }

    public async Task AcknowledgeApprovalNotesAsync(Guid variantVersionId, string actor, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var head = await VersionHeadAsync(connection, transaction, variantVersionId, cancellationToken).ConfigureAwait(false);
        if (head.Status != "approved" && head.Status != "blocked")
            throw Conflict("Only an approved version can have approval notes acknowledged.");
        var eventId = await ScalarAsync(
            connection,
            transaction,
            """
            SELECT event_id FROM job_roles.role_approval_event
            WHERE variant_id = $1 AND action = 'approve'
            ORDER BY created_at DESC
            LIMIT 1
            """,
            cancellationToken,
            head.VariantId) as Guid?;
        if (eventId is null)
            throw Conflict("No approval event was found for this variant.");
        await ExecuteAsync(
            connection,
            transaction,
            "UPDATE job_roles.role_approval_event SET acknowledged_by = $2, acknowledged_at = now() WHERE event_id = $1",
            cancellationToken,
            eventId.Value,
            actor).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<ActivationCommitResult> CommitActivationsAsync(ActivationCommitRequest request, string actor, CancellationToken cancellationToken)
    {
        if (request.VariantVersionIds.Count == 0)
            throw Bad("Choose at least one approved version.");
        var mode = (request.Mode ?? "").Trim().ToLowerInvariant();
        if (mode is not ("now" or "scheduled"))
            throw Bad("Mode must be now or scheduled.");
        var notifyScope = string.Equals(request.NotifyScope, "none", StringComparison.OrdinalIgnoreCase)
            ? "none"
            : "competency_managers";
        var batchId = request.VariantVersionIds.Count > 1 ? Guid.NewGuid() : (Guid?)null;
        var skipped = new List<ActivationSkip>();
        var activated = 0;
        var scheduled = 0;
        var todayEnd = EndOfTodayUtc();

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        foreach (var versionId in request.VariantVersionIds.Distinct())
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var bundle = await LoadCheckBundleAsync(connection, transaction, versionId, cancellationToken).ConfigureAwait(false);
                if (ActivationChecks.IsBlocked(bundle.Checks))
                {
                    skipped.Add(new ActivationSkip(versionId, bundle.Checks.First(check => check.Status == "block").Short ?? bundle.Checks.First(check => check.Status == "block").Label));
                    await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    continue;
                }

                if (bundle.Checks.Any(check => check is { Key: "notes", Status: "warn" }))
                {
                    skipped.Add(new ActivationSkip(versionId, "Acknowledge the lead's approval notes first."));
                    await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    continue;
                }

                var head = await VersionHeadAsync(connection, transaction, versionId, cancellationToken).ConfigureAwait(false);
                if (head.Status == "blocked")
                {
                    await TransitionVersionAsync(connection, transaction, versionId, "blocked", "approved", actor, "Checks cleared for activation", cancellationToken).ConfigureAwait(false);
                    head = head with { Status = "approved" };
                }
                else if (head.Status != "approved")
                {
                    skipped.Add(new ActivationSkip(versionId, "That version is not approved."));
                    await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    continue;
                }

                if (await HasScheduledActivationAsync(connection, transaction, versionId, cancellationToken).ConfigureAwait(false))
                {
                    skipped.Add(new ActivationSkip(versionId, "That version is already scheduled."));
                    await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    continue;
                }

                await ApplyReadinessWindowIfRequestedAsync(
                    connection,
                    transaction,
                    head.VariantId,
                    request.ReadinessWindowDays,
                    cancellationToken).ConfigureAwait(false);

                DateTimeOffset goLiveAt;
                if (mode == "now")
                {
                    goLiveAt = DateTimeOffset.UtcNow;
                }
                else
                {
                    if (request.GoLiveAt is null)
                        throw Bad("Scheduling needs a go-live date and time.");
                    goLiveAt = request.GoLiveAt.Value.ToUniversalTime();
                    if (goLiveAt <= todayEnd)
                        throw Bad("Choose a future date for scheduling, or use Activate now for today.");
                }

                var activationId = Guid.NewGuid();
                if (mode == "now")
                {
                    await InsertActivationAsync(connection, transaction, activationId, versionId, goLiveAt, "live", actor, notifyScope, request.Note, batchId, cancellationToken).ConfigureAwait(false);
                    var notified = await ExecuteGoLiveAsync(connection, transaction, head, versionId, activationId, actor, notifyScope, request.Note, goLiveAt, cancellationToken).ConfigureAwait(false);
                    await ExecuteAsync(
                        connection,
                        transaction,
                        "UPDATE job_roles.variant_activation SET managers_notified = $2 WHERE activation_id = $1",
                        cancellationToken,
                        activationId,
                        notified).ConfigureAwait(false);
                    activated++;
                }
                else
                {
                    await InsertActivationAsync(connection, transaction, activationId, versionId, goLiveAt, "scheduled", actor, notifyScope, request.Note, batchId, cancellationToken).ConfigureAwait(false);
                    scheduled++;
                }

                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                throw;
            }
        }

        return new ActivationCommitResult(activated, scheduled, skipped, batchId);
    }

    public async Task RescheduleActivationAsync(Guid activationId, DateTimeOffset goLiveAt, string actor, CancellationToken cancellationToken)
    {
        var when = goLiveAt.ToUniversalTime();
        if (when <= EndOfTodayUtc())
            throw Bad("Choose a future go-live date.");
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var row = await ScalarAsync(
            connection,
            transaction,
            "SELECT variant_version_id FROM job_roles.variant_activation WHERE activation_id = $1 AND status = 'scheduled'",
            cancellationToken,
            activationId) as Guid?;
        if (row is null)
            throw Conflict("That scheduled activation was not found.");
        await ExecuteAsync(
            connection,
            transaction,
            "UPDATE job_roles.variant_activation SET go_live_at = $2 WHERE activation_id = $1",
            cancellationToken,
            activationId,
            when).ConfigureAwait(false);
        await LogStatusAsync(connection, transaction, row.Value, "scheduled", "scheduled", actor, $"Rescheduled to {when:yyyy-MM-dd}", cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task CancelActivationAsync(Guid activationId, string actor, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var versionId = await ScalarAsync(
            connection,
            transaction,
            "SELECT variant_version_id FROM job_roles.variant_activation WHERE activation_id = $1 AND status = 'scheduled'",
            cancellationToken,
            activationId) as Guid?;
        if (versionId is null)
            throw Conflict("That scheduled activation was not found.");
        await ExecuteAsync(
            connection,
            transaction,
            "UPDATE job_roles.variant_activation SET status = 'cancelled' WHERE activation_id = $1",
            cancellationToken,
            activationId).ConfigureAwait(false);
        await LogStatusAsync(connection, transaction, versionId.Value, "scheduled", "approved", actor, "Schedule cancelled", cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public Task CancelScheduledActivationForVersionAsync(Guid variantVersionId, string actor, CancellationToken cancellationToken) =>
        CancelScheduledForVersionAsync(variantVersionId, actor, cancellationToken);

    public async Task RetireVariantVersionAsync(Guid variantVersionId, string actor, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var head = await VersionHeadAsync(connection, transaction, variantVersionId, cancellationToken).ConfigureAwait(false);
        if (head.Status != "active")
            throw Conflict("Only a live version can be retired.");
        await TransitionVersionAsync(connection, transaction, variantVersionId, "active", "retired", actor, "Retired by L&D", cancellationToken).ConfigureAwait(false);
        var activeId = await ScalarAsync(connection, transaction, "SELECT active_version_id FROM job_roles.role_variant WHERE variant_id = $1", cancellationToken, head.VariantId) as Guid?;
        if (activeId == variantVersionId)
        {
            await ExecuteAsync(
                connection,
                transaction,
                """
                UPDATE job_roles.role_variant
                SET active_version_id = NULL,
                    status = 'Approved',
                    effective_to = CASE
                        WHEN effective_from IS NOT NULL AND effective_from >= CURRENT_DATE THEN effective_from + 1
                        ELSE CURRENT_DATE
                    END
                WHERE variant_id = $1
                """,
                cancellationToken,
                head.VariantId).ConfigureAwait(false);
        }

        await EventAsync(connection, transaction, head.FamilyId, head.VariantId, "retire", "Active", "Retired", actor, null, cancellationToken).ConfigureAwait(false);
        await ExecuteAsync(
            connection,
            transaction,
            """
            UPDATE job_roles.employee_role_assignment
            SET effective_to = CASE WHEN effective_from >= CURRENT_DATE THEN effective_from + 1 ELSE CURRENT_DATE END,
                end_reason = 'role_retired',
                is_provisional = false
            WHERE variant_id = $1 AND effective_to IS NULL
            """,
            cancellationToken,
            head.VariantId).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<int> ProcessDueScheduledActivationsAsync(string actor, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var due = new List<(Guid ActivationId, Guid VersionId)>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT activation_id, variant_version_id
            FROM job_roles.variant_activation
            WHERE status = 'scheduled' AND go_live_at <= now()
            ORDER BY go_live_at
            """,
            connection))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                due.Add((reader.GetGuid(0), reader.GetGuid(1)));
        }

        var processed = 0;
        foreach (var (activationId, versionId) in due)
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var stillScheduled = await ScalarAsync(
                    connection,
                    transaction,
                    "SELECT status FROM job_roles.variant_activation WHERE activation_id = $1",
                    cancellationToken,
                    activationId) as string;
                if (!string.Equals(stillScheduled, "scheduled", StringComparison.Ordinal))
                {
                    await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    continue;
                }

                var head = await VersionHeadAsync(connection, transaction, versionId, cancellationToken).ConfigureAwait(false);
                if (head.Status != "approved")
                {
                    await ExecuteAsync(
                        connection,
                        transaction,
                        "UPDATE job_roles.variant_activation SET status = 'failed', failure_reason = $2 WHERE activation_id = $1",
                        cancellationToken,
                        activationId,
                        "Version is no longer approved.").ConfigureAwait(false);
                    await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                    continue;
                }

                var bundle = await LoadCheckBundleAsync(connection, transaction, versionId, cancellationToken).ConfigureAwait(false);
                if (ActivationChecks.IsBlocked(bundle.Checks))
                {
                    var reason = bundle.Checks.First(check => check.Status == "block").Short ?? "Pre-activation checks failed";
                    await ExecuteAsync(
                        connection,
                        transaction,
                        """
                        UPDATE job_roles.variant_activation
                        SET status = 'failed', failure_reason = $2
                        WHERE activation_id = $1
                        """,
                        cancellationToken,
                        activationId,
                        reason).ConfigureAwait(false);
                    await TransitionVersionAsync(connection, transaction, versionId, head.Status, "blocked", actor, reason, cancellationToken).ConfigureAwait(false);
                    await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                    continue;
                }

                var scope = await ScalarAsync(connection, transaction, "SELECT notify_scope FROM job_roles.variant_activation WHERE activation_id = $1", cancellationToken, activationId) as string ?? "competency_managers";
                var note = await ScalarAsync(connection, transaction, "SELECT note FROM job_roles.variant_activation WHERE activation_id = $1", cancellationToken, activationId) as string ?? "";
                var goLive = await ScalarAsync(connection, transaction, "SELECT go_live_at FROM job_roles.variant_activation WHERE activation_id = $1", cancellationToken, activationId);
                var goLiveAt = goLive is DateTimeOffset offset ? offset : DateTimeOffset.UtcNow;
                var notified = await ExecuteGoLiveAsync(connection, transaction, head, versionId, activationId, actor, scope, note, goLiveAt, cancellationToken).ConfigureAwait(false);
                await ExecuteAsync(
                    connection,
                    transaction,
                    """
                    UPDATE job_roles.variant_activation
                    SET status = 'live', managers_notified = $2, activated_by = $3
                    WHERE activation_id = $1
                    """,
                    cancellationToken,
                    activationId,
                    notified,
                    actor).ConfigureAwait(false);
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                processed++;
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        return processed;
    }

    private async Task CancelScheduledForVersionAsync(Guid variantVersionId, string actor, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var activationId = await ScalarAsync(
            connection,
            null,
            """
            SELECT activation_id FROM job_roles.variant_activation
            WHERE variant_version_id = $1 AND status = 'scheduled'
            ORDER BY created_at DESC
            LIMIT 1
            """,
            cancellationToken,
            variantVersionId) as Guid?;
        if (activationId is null)
            throw Conflict("That version is not scheduled.");

        await CancelActivationAsync(activationId.Value, actor, cancellationToken).ConfigureAwait(false);
    }

    private static DateTimeOffset EndOfTodayUtc()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return new DateTimeOffset(today.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc));
    }

    private async Task<ActivationCheckBundle> LoadCheckBundleAsync(Guid variantVersionId, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await LoadCheckBundleAsync(connection, null, variantVersionId, cancellationToken).ConfigureAwait(false);
    }

    private async Task<ActivationCheckBundle> LoadCheckBundleAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        Guid variantVersionId,
        CancellationToken cancellationToken)
    {
        var head = await VersionHeadAsync(connection, transaction, variantVersionId, cancellationToken).ConfigureAwait(false);
        var detail = await LoadDetailAsync(connection, transaction, head.FamilyId, cancellationToken).ConfigureAwait(false);
        detail = await HydrateVersionSnapshotAsync(connection, transaction, detail, head, cancellationToken).ConfigureAwait(false);
        var variant = detail.Variants.Single(v => v.Id == head.VariantId);
        var skillCodes = await LoadSkillCodeSetAsync(connection, cancellationToken).ConfigureAwait(false);
        var notes = await LoadApprovalNotesAsync(connection, transaction, head, cancellationToken).ConfigureAwait(false);
        VariantView? liveVariant = null;
        int? liveVersion = null;
        var activeVersionId = await ScalarAsync(connection, transaction, "SELECT active_version_id FROM job_roles.role_variant WHERE variant_id = $1", cancellationToken, head.VariantId) as Guid?;
        if (activeVersionId is Guid activeId && activeId != variantVersionId)
        {
            var liveHead = await VersionHeadAsync(connection, transaction, activeId, cancellationToken).ConfigureAwait(false);
            liveVersion = liveHead.VersionNumber;
            var liveDetail = await HydrateVersionSnapshotAsync(connection, transaction, detail, liveHead, cancellationToken).ConfigureAwait(false);
            liveVariant = liveDetail.Variants.Single(v => v.Id == head.VariantId);
        }

        var impact = await LoadImpactCountsAsync(connection, transaction, head.VariantId, activeVersionId, cancellationToken).ConfigureAwait(false);
        return ActivationChecks.Evaluate(detail, variant, head.VersionNumber, notes, skillCodes, liveVariant, liveVersion, impact);
    }

    private async Task<RoleDetail> HydrateVersionSnapshotAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        RoleDetail detail,
        VersionHead head,
        CancellationToken cancellationToken)
    {
        var roleData = await ScalarAsync(connection, transaction, "SELECT role_data::text FROM job_roles.variant_version WHERE variant_version_id = $1", cancellationToken, head.VersionId) as string ?? "{}";
        return ApplyRoleDataSnapshot(detail, head.VariantId, head.VersionNumber, head.Status, roleData);
    }

    private async Task<ActivationPendingRow> BuildPendingRowAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        PendingVersionRow row,
        HashSet<string> skillCodes,
        Dictionary<string, (int Managers, int Employees)> audience,
        CancellationToken cancellationToken)
    {
        var bundle = await LoadCheckBundleForRowAsync(connection, transaction, row, skillCodes, cancellationToken).ConfigureAwait(false);
        var blocked = ActivationChecks.IsBlocked(bundle.Checks) || row.Status == "blocked";
        var blockReason = blocked
            ? bundle.Checks.FirstOrDefault(check => check.Status == "block")?.Short
              ?? bundle.Checks.FirstOrDefault(check => check.Status == "block")?.Label
              ?? (row.Status == "blocked" ? "Blocked after a failed go-live" : null)
            : null;
        audience.TryGetValue(row.Competency, out var counts);
        return new ActivationPendingRow(
            row.VersionId,
            row.VariantId,
            row.RoleName,
            row.RoleCode,
            row.Competency,
            row.VersionNumber,
            row.Replaces is not null,
            row.ApprovedBy,
            row.ApprovedAt,
            row.ApprovedWithComments,
            row.ApprovalNotes,
            row.NotesAcknowledged,
            row.Replaces,
            counts.Managers,
            bundle.Impact?.EmployeesOnVariant,
            bundle.Impact?.ReadinessNow,
            bundle.Impact?.ReadinessAfter,
            blocked,
            blockReason,
            bundle.Checks,
            row.ReadinessWindowDays);
    }

    private async Task<ActivationCheckBundle> LoadCheckBundleForRowAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        PendingVersionRow row,
        HashSet<string> skillCodes,
        CancellationToken cancellationToken)
    {
        var head = new VersionHead(row.VersionId, row.VariantId, row.FamilyId, row.Competency, row.VersionNumber, row.Status, null);
        var detail = await LoadDetailAsync(connection, transaction, row.FamilyId, cancellationToken).ConfigureAwait(false);
        detail = await HydrateVersionSnapshotAsync(connection, transaction, detail, head, cancellationToken).ConfigureAwait(false);
        var variant = detail.Variants.Single(v => v.Id == row.VariantId);
        var notes = row.Notes;
        VariantView? liveVariant = null;
        int? liveVersion = null;
        if (row.Replaces is not null)
        {
            var activeId = await ScalarAsync(connection, transaction, "SELECT active_version_id FROM job_roles.role_variant WHERE variant_id = $1", cancellationToken, row.VariantId) as Guid?;
            if (activeId is Guid id)
            {
                var liveHead = await VersionHeadAsync(connection, transaction, id, cancellationToken).ConfigureAwait(false);
                liveVersion = liveHead.VersionNumber;
                var liveDetail = await HydrateVersionSnapshotAsync(connection, transaction, detail, liveHead, cancellationToken).ConfigureAwait(false);
                liveVariant = liveDetail.Variants.Single(v => v.Id == row.VariantId);
            }
        }

        var impact = await LoadImpactCountsAsync(connection, transaction, row.VariantId, row.Replaces is not null ? await ScalarAsync(connection, transaction, "SELECT active_version_id FROM job_roles.role_variant WHERE variant_id = $1", cancellationToken, row.VariantId) as Guid? : null, cancellationToken).ConfigureAwait(false);
        return ActivationChecks.Evaluate(detail, variant, row.VersionNumber, notes, skillCodes, liveVariant, liveVersion, impact);
    }

    private async Task<int> ExecuteGoLiveAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        VersionHead head,
        Guid versionId,
        Guid activationId,
        string actor,
        string notifyScope,
        string? note,
        DateTimeOffset goLiveAt,
        CancellationToken cancellationToken)
    {
        var effectiveFrom = DateOnly.FromDateTime(goLiveAt.UtcDateTime);
        await ActivateVersionNowAsync(connection, transaction, head, versionId, effectiveFrom, actor, cancellationToken).ConfigureAwait(false);
        if (string.Equals(notifyScope, "none", StringComparison.OrdinalIgnoreCase))
            return 0;
        return await CreateManagerNotificationsAsync(connection, transaction, head.Competency, activationId, head, versionId, note, cancellationToken).ConfigureAwait(false);
    }

    private async Task<int> CreateManagerNotificationsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string competency,
        Guid activationId,
        VersionHead head,
        Guid versionId,
        string? note,
        CancellationToken cancellationToken)
    {
        var managers = await LoadManagerIdsForCompetencyAsync(connection, transaction, competency, cancellationToken).ConfigureAwait(false);
        var roleName = await ScalarAsync(
            connection,
            transaction,
            "SELECT name FROM job_roles.role_family WHERE role_family_id = $1",
            cancellationToken,
            head.FamilyId) as string ?? "Role";
        var message = BuildActivationMessage(roleName, competency, head.VersionNumber, note);
        foreach (var managerId in managers)
        {
            await ExecuteAsync(
                connection,
                transaction,
                """
                INSERT INTO job_roles.notification (notification_id, recipient_id, notification_type, linked_activation_id, message)
                VALUES ($1, $2, 'role_activation', $3, $4)
                """,
                cancellationToken,
                Guid.NewGuid(),
                managerId,
                activationId,
                message).ConfigureAwait(false);
        }

        return managers.Count;
    }

    private static string BuildActivationMessage(string roleName, string competency, int version, string? note)
    {
        var lines = new List<string>
        {
            $"{roleName} · {competency} v{version} is now available for assignment.",
            "People managers in this competency can assign the updated role to their reports.",
        };
        if (!string.IsNullOrWhiteSpace(note))
            lines.Add("");
        if (!string.IsNullOrWhiteSpace(note))
            lines.Add(note.Trim());
        return string.Join('\n', lines);
    }

    private static async Task InsertActivationAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid activationId,
        Guid versionId,
        DateTimeOffset goLiveAt,
        string status,
        string actor,
        string notifyScope,
        string? note,
        Guid? batchId,
        CancellationToken cancellationToken)
    {
        await ExecuteAsync(
            connection,
            transaction,
            """
            INSERT INTO job_roles.variant_activation
                (activation_id, variant_version_id, go_live_at, status, activated_by, notify_scope, note, batch_id)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8)
            """,
            cancellationToken,
            activationId,
            versionId,
            goLiveAt,
            status,
            actor,
            notifyScope,
            note ?? "",
            (object?)batchId ?? DBNull.Value).ConfigureAwait(false);
    }

    private static async Task<bool> HasScheduledActivationAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid versionId,
        CancellationToken cancellationToken)
    {
        var count = await ScalarAsync(
            connection,
            transaction,
            "SELECT COUNT(*)::int FROM job_roles.variant_activation WHERE variant_version_id = $1 AND status = 'scheduled'",
            cancellationToken,
            versionId);
        return count is int value && value > 0;
    }

    private async Task<HashSet<string>> LoadSkillCodeSetAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        await using var command = new NpgsqlCommand("SELECT public_code FROM skill_language.skill", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            set.Add(reader.GetString(0));
        return set;
    }

    private static async Task<Dictionary<string, (int Managers, int Employees)>> LoadAudienceMapAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        var map = LevelCatalog.PracticeCodes.Keys.ToDictionary(name => name, _ => (0, 0), StringComparer.OrdinalIgnoreCase);
        await using var command = new NpgsqlCommand(
            """
            SELECT c.display_name,
                   COUNT(DISTINCT pc.employee_id)::int,
                   COUNT(DISTINCT mr.manager_employee_id)::int
            FROM workforce.person_competency AS pc
            JOIN skill_language.competency AS c ON c.competency_id = pc.competency_id
            LEFT JOIN workforce.management_relationship AS mr ON mr.report_employee_id = pc.employee_id
            GROUP BY c.display_name
            """,
            connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var name = reader.GetString(0);
            if (map.ContainsKey(name))
                map[name] = (reader.GetInt32(2), reader.GetInt32(1));
        }

        return map;
    }

    private static async Task<List<string>> LoadManagerIdsForCompetencyAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        string competency,
        CancellationToken cancellationToken)
    {
        var managers = new List<string>();
        var codes = LevelCatalog.PracticeCodes.TryGetValue(competency, out var known) ? known : [];
        await using var command = new NpgsqlCommand(
            """
            SELECT DISTINCT manager_employee_id FROM (
                SELECT mr.manager_employee_id
                FROM workforce.person_competency AS pc
                JOIN skill_language.competency AS c ON c.competency_id = pc.competency_id
                JOIN workforce.management_relationship AS mr ON mr.report_employee_id = pc.employee_id
                WHERE c.display_name = $1
                UNION
                SELECT membership.manager_employee_id
                FROM workforce.person_team_membership AS membership
                JOIN workforce.person_competency AS pc ON pc.employee_id = membership.employee_id
                JOIN taxonomy.competency AS tc ON tc.competency_id = pc.competency_id
                WHERE membership.to_date IS NULL AND tc.code = ANY ($2)
            ) AS managers
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(competency);
        command.Parameters.AddWithValue(codes);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            managers.Add(reader.GetString(0));
        return managers;
    }

    private async Task<ApprovalNotesContext?> LoadApprovalNotesAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        VersionHead head,
        CancellationToken cancellationToken)
    {
        string? requestStatus = null;
        string decisionNote = "";
        await using (var command = new NpgsqlCommand(
            """
            SELECT status, decision_note
            FROM job_roles.review_request
            WHERE variant_version_id = $1
            ORDER BY round_number DESC
            LIMIT 1
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(head.VersionId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                requestStatus = reader.GetString(0);
                decisionNote = reader.GetString(1);
            }
        }

        string? eventComment = null;
        string? ackBy = null;
        DateTimeOffset? ackAt = null;
        await using (var command = new NpgsqlCommand(
            """
            SELECT comment, acknowledged_by, acknowledged_at
            FROM job_roles.role_approval_event
            WHERE variant_id = $1 AND action = 'approve'
            ORDER BY created_at DESC
            LIMIT 1
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(head.VariantId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                eventComment = reader.IsDBNull(0) ? null : reader.GetString(0);
                ackBy = reader.IsDBNull(1) ? null : reader.GetString(1);
                ackAt = reader.IsDBNull(2) ? null : reader.GetFieldValue<DateTimeOffset>(2);
            }
        }

        var noteText = !string.IsNullOrWhiteSpace(decisionNote) ? decisionNote : eventComment ?? "";
        var hasNotes = string.Equals(requestStatus, "approved_with_comments", StringComparison.OrdinalIgnoreCase)
            || !string.IsNullOrWhiteSpace(noteText);
        if (!hasNotes)
            return null;
        var approvedBy = await ScalarAsync(connection, transaction, "SELECT approved_by FROM job_roles.variant_version WHERE variant_version_id = $1", cancellationToken, head.VersionId) as string ?? "";
        var approvedAt = await ScalarAsync(connection, transaction, "SELECT approved_at FROM job_roles.variant_version WHERE variant_version_id = $1", cancellationToken, head.VersionId) as DateTimeOffset? ?? DateTimeOffset.UtcNow;
        return new ApprovalNotesContext(
            true,
            noteText,
            approvedBy,
            approvedAt,
            !string.IsNullOrWhiteSpace(ackBy),
            ackBy,
            ackAt);
    }

    private async Task<RoleImpactCounts?> LoadImpactCountsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        Guid variantId,
        Guid? activeVersionId,
        CancellationToken cancellationToken)
    {
        if (activeVersionId is null)
            return null;
        var count = await ScalarAsync(
            connection,
            transaction,
            """
            SELECT COUNT(DISTINCT employee_id)::int
            FROM job_roles.employee_role_assignment
            WHERE variant_id = $1 AND (effective_to IS NULL OR effective_to >= CURRENT_DATE)
            """,
            cancellationToken,
            variantId) as int? ?? 0;
        if (count == 0)
            return new RoleImpactCounts(0, null, null);
        decimal? now = await AverageReadinessAsync(connection, transaction, variantId, activeVersionId.Value, cancellationToken).ConfigureAwait(false);
        return new RoleImpactCounts(count, now, null);
    }

    private static async Task<decimal?> AverageReadinessAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        Guid variantId,
        Guid versionId,
        CancellationToken cancellationToken)
    {
        var value = await ScalarAsync(
            connection,
            transaction,
            """
            SELECT AVG(readiness_pct)
            FROM job_roles.readiness_snapshot
            WHERE variant_id = $1 AND variant_version_id = $2
              AND captured_at = (
                  SELECT MAX(captured_at) FROM job_roles.readiness_snapshot
                  WHERE variant_id = $1 AND variant_version_id = $2
              )
            """,
            cancellationToken,
            variantId,
            versionId);
        return value is decimal or double or float ? Convert.ToDecimal(value) : null;
    }

    private sealed record PendingVersionRow(
        Guid VersionId,
        Guid VariantId,
        Guid FamilyId,
        string RoleName,
        string RoleCode,
        string Competency,
        int VersionNumber,
        string Status,
        string? ApprovedBy,
        DateTimeOffset? ApprovedAt,
        bool ApprovedWithComments,
        string? ApprovalNotes,
        bool NotesAcknowledged,
        ApprovalNotesContext? Notes,
        ActivationReplacesInfo? Replaces,
        int ReadinessWindowDays);

    private async Task<List<PendingVersionRow>> LoadPendingVersionRowsAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        var rows = new List<PendingVersionRow>();
        await using var command = new NpgsqlCommand(
            """
            SELECT vv.variant_version_id, vv.variant_id, f.role_family_id, f.name, f.code, c.display_name,
                   vv.version_number, vv.status, vv.approved_by, vv.approved_at, v.readiness_window_days
            FROM job_roles.variant_version AS vv
            JOIN job_roles.role_variant AS v ON v.variant_id = vv.variant_id
            JOIN job_roles.role_family AS f ON f.role_family_id = v.role_family_id
            JOIN skill_language.competency AS c ON c.competency_id = v.competency_id
            WHERE vv.status IN ('approved', 'blocked')
              AND NOT EXISTS (
                  SELECT 1 FROM job_roles.variant_activation AS va
                  WHERE va.variant_version_id = vv.variant_version_id AND va.status = 'scheduled')
            ORDER BY f.name, c.display_name
            """,
            connection);
        var raw = new List<(Guid VersionId, Guid VariantId, Guid FamilyId, string Name, string Code, string Comp, int Ver, string Status, string? ApprovedBy, DateTimeOffset? ApprovedAt, int ReadinessWindowDays)>();
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                raw.Add((
                    reader.GetGuid(0),
                    reader.GetGuid(1),
                    reader.GetGuid(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetString(5),
                    reader.GetInt32(6),
                    reader.GetString(7),
                    reader.IsDBNull(8) ? null : reader.GetString(8),
                    reader.IsDBNull(9) ? null : reader.GetFieldValue<DateTimeOffset>(9),
                    reader.GetInt32(10)));
            }
        }

        foreach (var row in raw)
        {
            var head = new VersionHead(row.VersionId, row.VariantId, row.FamilyId, row.Comp, row.Ver, row.Status, null);
            var notes = await LoadApprovalNotesAsync(connection, null, head, cancellationToken).ConfigureAwait(false);
            ActivationReplacesInfo? replaces = null;
            await using var replaceCmd = new NpgsqlCommand(
                """
                SELECT version_number, effective_date
                FROM job_roles.variant_version
                WHERE variant_id = $1 AND status = 'active'
                ORDER BY version_number DESC
                LIMIT 1
                """,
                connection);
            replaceCmd.Parameters.AddWithValue(row.VariantId);
            await using var replaceReader = await replaceCmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await replaceReader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                replaces = new ActivationReplacesInfo(
                    replaceReader.GetInt32(0),
                    replaceReader.IsDBNull(1) ? null : replaceReader.GetFieldValue<DateOnly>(1));
            }

            rows.Add(new PendingVersionRow(
                row.VersionId,
                row.VariantId,
                row.FamilyId,
                row.Name,
                row.Code,
                row.Comp,
                row.Ver,
                row.Status,
                row.ApprovedBy,
                row.ApprovedAt,
                notes is not null,
                notes?.NoteText,
                notes is { Acknowledged: true },
                notes,
                replaces,
                row.ReadinessWindowDays));
        }

        return rows;
    }

    private static async Task<List<ActivationScheduledRow>> LoadScheduledRowsAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        var rows = new List<ActivationScheduledRow>();
        await using var command = new NpgsqlCommand(
            """
            SELECT va.activation_id, vv.variant_version_id, vv.variant_id, f.name, f.code, c.display_name, vv.version_number, va.go_live_at, va.notify_scope
            FROM job_roles.variant_activation AS va
            JOIN job_roles.variant_version AS vv ON vv.variant_version_id = va.variant_version_id
            JOIN job_roles.role_variant AS v ON v.variant_id = vv.variant_id
            JOIN job_roles.role_family AS f ON f.role_family_id = v.role_family_id
            JOIN skill_language.competency AS c ON c.competency_id = v.competency_id
            WHERE va.status = 'scheduled'
            ORDER BY va.go_live_at, f.name
            """,
            connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new ActivationScheduledRow(
                reader.GetGuid(0),
                reader.GetGuid(1),
                reader.GetGuid(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetInt32(6),
                reader.GetFieldValue<DateTimeOffset>(7),
                reader.GetString(8)));
        }

        return rows;
    }

    private static async Task<List<ActivationRecentRow>> LoadRecentActivationRowsAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        var rows = new List<ActivationRecentRow>();
        await using var command = new NpgsqlCommand(
            """
            SELECT vv.variant_version_id, va.activation_id, f.name, f.code, c.display_name, vv.version_number,
                   COALESCE(va.go_live_at, vv.activated_at, vv.effective_date::timestamp AT TIME ZONE 'UTC') AS go_live,
                   COALESCE(va.activated_by, vv.activated_by), COALESCE(va.managers_notified, 0), vv.status
            FROM job_roles.variant_version AS vv
            JOIN job_roles.role_variant AS v ON v.variant_id = vv.variant_id
            JOIN job_roles.role_family AS f ON f.role_family_id = v.role_family_id
            JOIN skill_language.competency AS c ON c.competency_id = v.competency_id
            LEFT JOIN job_roles.variant_activation AS va ON va.variant_version_id = vv.variant_version_id AND va.status = 'live'
            WHERE vv.status IN ('active', 'retired')
              AND COALESCE(vv.activated_at, va.go_live_at) >= now() - interval '90 days'
            ORDER BY go_live DESC
            LIMIT 30
            """,
            connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new ActivationRecentRow(
                reader.GetGuid(0),
                reader.IsDBNull(1) ? null : reader.GetGuid(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetInt32(5),
                reader.GetFieldValue<DateTimeOffset>(6),
                reader.IsDBNull(7) ? null : reader.GetString(7),
                reader.GetInt32(8),
                reader.GetString(9)));
        }

        return rows;
    }
}