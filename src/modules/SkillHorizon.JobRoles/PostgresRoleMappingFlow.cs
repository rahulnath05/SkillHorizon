using Npgsql;

namespace SkillHorizon.JobRoles;

public sealed class PostgresRoleMappingFlow(NpgsqlDataSource dataSource) : IRoleMappingFlow
{
    private static readonly string[] LevelOrder = ["Junior", "Mid", "Senior", "Lead", "Principal"];
    private static readonly TimeSpan NudgeCooldown = TimeSpan.FromHours(24);

    public async Task<IReadOnlyList<RoleMappingReportee>> ListReporteesAsync(string managerId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await SkillProfileBridge.PromoteManagerTeamAsync(connection, managerId, cancellationToken).ConfigureAwait(false);
        var rows = new List<RoleMappingReportee>();
        await using var command = new NpgsqlCommand(
            """
            SELECT p.employee_id, p.display_name, COALESCE(sp.status, 'not_started'),
                   (sp.status = 'done' AND EXISTS (
                       SELECT 1 FROM job_roles.employee_skill es WHERE es.employee_id = p.employee_id)),
                   sp.last_reminded_at,
                   a.assignment_id, a.decision_status, f.name, lv.level_code, tr.name,
                   a.manager_comment, a.rejection_reason, a.proposed_at, a.decided_at, a.replaces_assignment_id
            FROM workforce.person_team_membership m
            JOIN workforce.person p ON p.employee_id = m.employee_id
            LEFT JOIN job_roles.skill_profile sp ON sp.employee_id = p.employee_id
            LEFT JOIN LATERAL (
                SELECT assignment.*
                FROM job_roles.employee_role_assignment assignment
                WHERE assignment.employee_id = p.employee_id
                  AND assignment.assignment_type = 'primary'
                ORDER BY assignment.proposed_at DESC, assignment.created_at DESC
                LIMIT 1
            ) AS a ON true
            LEFT JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
            LEFT JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            LEFT JOIN job_roles.role_level lv ON lv.role_level_id = a.role_level_id
            LEFT JOIN job_roles.role_track tr ON tr.role_track_id = a.track_id
            WHERE m.manager_employee_id = $1 AND m.to_date IS NULL AND p.employment_status = 'active'
            ORDER BY p.display_name
            """,
            connection);
        command.Parameters.AddWithValue(managerId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var employeeId = reader.GetString(0);
            var name = reader.GetString(1);
            var profileStatus = reader.GetString(2);
            var complete = reader.GetBoolean(3);
            DateTimeOffset? lastReminded = reader.IsDBNull(4) ? null : ReadTimestamp(reader, 4);
            RoleMappingAssignmentSummary? assignment = null;
            if (!reader.IsDBNull(5))
            {
                assignment = new RoleMappingAssignmentSummary(
                    reader.GetGuid(5),
                    reader.GetString(6),
                    reader.IsDBNull(7) ? null : reader.GetString(7),
                    reader.IsDBNull(8) ? null : reader.GetString(8),
                    reader.IsDBNull(9) ? null : reader.GetString(9),
                    reader.IsDBNull(10) ? null : reader.GetString(10),
                    reader.IsDBNull(11) ? null : reader.GetString(11),
                    ReadTimestamp(reader, 12),
                    reader.IsDBNull(13) ? null : ReadTimestamp(reader, 13),
                    reader.IsDBNull(14) ? null : reader.GetGuid(14));
            }

            rows.Add(new RoleMappingReportee(employeeId, name, profileStatus, complete, lastReminded, assignment));
        }

        return rows;
    }

    public Task<RoleMappingAssignmentResult> AssignAsync(
        string managerId,
        string employeeId,
        ManagerAssignment choice,
        string? managerComment,
        CancellationToken cancellationToken) =>
        CreatePendingAssignmentAsync(managerId, employeeId, choice, managerComment, null, isReassign: false, cancellationToken);

    public Task<RoleMappingAssignmentResult> ReassignAsync(
        string managerId,
        string employeeId,
        ManagerAssignment choice,
        string? managerComment,
        Guid replacesAssignmentId,
        CancellationToken cancellationToken) =>
        CreatePendingAssignmentAsync(managerId, employeeId, choice, managerComment, replacesAssignmentId, isReassign: true, cancellationToken);

    public async Task NudgeProfileAsync(string managerId, string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await EnsureReportAsync(connection, managerId, employeeId, cancellationToken, transaction).ConfigureAwait(false);
        var profile = await SkillProfileReadiness.ReadAsync(connection, employeeId, cancellationToken, transaction).ConfigureAwait(false);
        if (profile.HasCompleteProfile)
            throw Conflict("This employee already has a complete skill profile.");
        if (profile.LastRemindedAt is DateTimeOffset last && DateTimeOffset.UtcNow - last < NudgeCooldown)
            throw Conflict("You can nudge this person once every 24 hours.");

        await ExecuteAsync(
            connection,
            transaction,
            """
            INSERT INTO job_roles.skill_profile (employee_id, status, reminder_count, last_reminded_at)
            VALUES ($1, 'not_started', 1, now())
            ON CONFLICT (employee_id) DO UPDATE
            SET reminder_count = job_roles.skill_profile.reminder_count + 1,
                last_reminded_at = now()
            """,
            cancellationToken,
            employeeId).ConfigureAwait(false);
        var manager = await ScalarAsync(connection, transaction, "SELECT display_name FROM workforce.person WHERE employee_id = $1", cancellationToken, managerId) as string ?? "Your manager";
        await InsertNotificationAsync(connection, transaction, employeeId, "profile_nudge", $"{manager} asked you to complete your skill profile.", cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<RoleMappingPendingAssignment?> PendingAssignmentForEmployeeAsync(string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT a.assignment_id, f.name, lv.level_code, tr.name, a.manager_comment, a.proposed_at,
                   COALESCE(mgr.display_name, 'Your manager')
            FROM job_roles.employee_role_assignment a
            JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            JOIN job_roles.role_level lv ON lv.role_level_id = a.role_level_id
            LEFT JOIN job_roles.role_track tr ON tr.role_track_id = a.track_id
            LEFT JOIN workforce.person mgr ON mgr.employee_id = a.assigned_by
            WHERE a.employee_id = $1 AND a.assignment_type = 'primary' AND a.decision_status = 'pending_employee'
            ORDER BY a.proposed_at DESC
            LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new RoleMappingPendingAssignment(
            reader.GetGuid(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetString(3),
            reader.IsDBNull(4) ? null : reader.GetString(4),
            ReadTimestamp(reader, 5),
            reader.GetString(6));
    }

    public async Task ApproveAssignmentAsync(string employeeId, Guid assignmentId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var pending = await LoadAssignmentAsync(connection, transaction, assignmentId, cancellationToken).ConfigureAwait(false);
        if (pending is null || !string.Equals(pending.EmployeeId, employeeId, StringComparison.Ordinal))
            throw Missing("That assignment was not found.");
        if (!string.Equals(pending.DecisionStatus, "pending_employee", StringComparison.Ordinal))
            throw Conflict("Only a pending assignment can be approved.");

        var approved = await ScalarAsync(
            connection,
            transaction,
            """
            SELECT assignment_id FROM job_roles.employee_role_assignment
            WHERE employee_id = $1 AND assignment_type = 'primary' AND decision_status = 'approved' AND effective_to IS NULL
            """,
            cancellationToken,
            employeeId) as Guid?;
        if (approved is Guid existing && existing != assignmentId)
        {
            await SupersedeAsync(connection, transaction, existing, cancellationToken).ConfigureAwait(false);
        }

        await ExecuteAsync(
            connection,
            transaction,
            """
            UPDATE job_roles.employee_role_assignment
            SET decision_status = 'approved', decided_at = now(), is_provisional = false
            WHERE assignment_id = $1
            """,
            cancellationToken,
            assignmentId).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task RejectAssignmentAsync(string employeeId, Guid assignmentId, string rejectionReason, CancellationToken cancellationToken)
    {
        var reason = (rejectionReason ?? "").Trim();
        if (reason.Length < 10)
            throw Bad("A rejection reason of at least 10 characters is required.");

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var pending = await LoadAssignmentAsync(connection, transaction, assignmentId, cancellationToken).ConfigureAwait(false);
        if (pending is null || !string.Equals(pending.EmployeeId, employeeId, StringComparison.Ordinal))
            throw Missing("That assignment was not found.");
        if (!string.Equals(pending.DecisionStatus, "pending_employee", StringComparison.Ordinal))
            throw Conflict("Only a pending assignment can be rejected.");

        var managerId = pending.AssignedBy ?? throw Conflict("This assignment has no manager.");
        await ExecuteAsync(
            connection,
            transaction,
            """
            UPDATE job_roles.employee_role_assignment
            SET decision_status = 'rejected',
                rejection_reason = $2,
                decided_at = now(),
                effective_to = CASE WHEN effective_from >= CURRENT_DATE THEN effective_from + 1 ELSE CURRENT_DATE END
            WHERE assignment_id = $1
            """,
            cancellationToken,
            assignmentId,
            reason).ConfigureAwait(false);
        var roleLabel = $"{pending.RoleName} at {pending.Level}";
        await InsertNotificationAsync(
            connection,
            transaction,
            managerId,
            "role_rejected",
            $"{pending.EmployeeName} declined {roleLabel}: {reason}",
            cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<InAppNotification>> ListNotificationsAsync(string recipientId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var notices = new List<InAppNotification>();
        await using var command = new NpgsqlCommand(
            """
            SELECT notification_id, notification_type, message, created_at, read_at IS NULL
            FROM job_roles.notification
            WHERE recipient_id = $1
            ORDER BY created_at DESC
            LIMIT 50
            """,
            connection);
        command.Parameters.AddWithValue(recipientId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            notices.Add(new InAppNotification(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), ReadTimestamp(reader, 3), reader.GetBoolean(4)));
        return notices;
    }

    public async Task MarkNotificationReadAsync(string recipientId, Guid notificationId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var updated = await ExecuteAsync(
            connection,
            null,
            "UPDATE job_roles.notification SET read_at = now() WHERE notification_id = $1 AND recipient_id = $2",
            cancellationToken,
            notificationId,
            recipientId).ConfigureAwait(false);
        if (updated == 0)
            throw Missing("That notification was not found.");
    }

    private async Task<RoleMappingAssignmentResult> CreatePendingAssignmentAsync(
        string managerId,
        string employeeId,
        ManagerAssignment choice,
        string? managerComment,
        Guid? replacesAssignmentId,
        bool isReassign,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await EnsureReportAsync(connection, managerId, employeeId, cancellationToken, transaction).ConfigureAwait(false);
        if (!await SkillProfileReadiness.HasCompleteProfileAsync(connection, employeeId, cancellationToken, transaction).ConfigureAwait(false))
            throw Conflict("The employee needs a complete skill profile before a role can be proposed.");

        var pending = await ScalarAsync(
            connection,
            transaction,
            """
            SELECT assignment_id FROM job_roles.employee_role_assignment
            WHERE employee_id = $1 AND assignment_type = 'primary' AND decision_status = 'pending_employee'
            """,
            cancellationToken,
            employeeId);
        if (pending is not null)
            throw Conflict("This employee already has a pending role assignment.");

        if (isReassign)
        {
            if (replacesAssignmentId is not Guid replaces)
                throw Bad("Reassign needs the earlier assignment id.");
            var replaced = await LoadAssignmentAsync(connection, transaction, replaces, cancellationToken).ConfigureAwait(false);
            if (replaced is null || !string.Equals(replaced.EmployeeId, employeeId, StringComparison.Ordinal))
                throw Missing("The earlier assignment was not found.");
            if (!string.Equals(replaced.DecisionStatus, "rejected", StringComparison.Ordinal)
                && !string.Equals(replaced.DecisionStatus, "approved", StringComparison.Ordinal))
            {
                throw Conflict("Reassign only follows a rejection or a change to an approved role.");
            }
        }
        else
        {
            var approved = await ScalarAsync(
                connection,
                transaction,
                """
                SELECT assignment_id FROM job_roles.employee_role_assignment
                WHERE employee_id = $1 AND assignment_type = 'primary' AND decision_status = 'approved' AND effective_to IS NULL
                """,
                cancellationToken,
                employeeId);
            if (approved is not null)
                throw Conflict("This employee already has a role. Use reassign to propose a different one.");
        }

        if (isReassign && replacesAssignmentId is Guid priorId)
        {
            var prior = await LoadAssignmentAsync(connection, transaction, priorId, cancellationToken).ConfigureAwait(false);
            if (prior is not null && string.Equals(prior.DecisionStatus, "approved", StringComparison.Ordinal))
                await SupersedeAsync(connection, transaction, priorId, cancellationToken).ConfigureAwait(false);
        }

        var competency = await CompetencyAsync(connection, managerId, cancellationToken, transaction).ConfigureAwait(false);
        var resolved = await ResolveVariantAsync(connection, choice, competency.Id, employeeId, cancellationToken, transaction).ConfigureAwait(false);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var comment = string.IsNullOrWhiteSpace(managerComment) ? null : managerComment.Trim();
        var assignmentId = Guid.NewGuid();
        await ExecuteAsync(
            connection,
            transaction,
            """
            INSERT INTO job_roles.employee_role_assignment (
                assignment_id, employee_id, variant_id, role_level_id, track_id, assignment_type,
                effective_from, assigned_by, is_provisional, seen_version_id, decision_status,
                manager_comment, proposed_at, replaces_assignment_id)
            VALUES ($1, $2, $3, $4, $5, 'primary', $6, $7, false,
                (SELECT active_version_id FROM job_roles.role_variant WHERE variant_id = $3),
                'pending_employee', $8, now(), $9)
            """,
            cancellationToken,
            assignmentId,
            employeeId,
            resolved.VariantId,
            resolved.LevelId,
            (object?)resolved.TrackId ?? DBNull.Value,
            today,
            managerId,
            (object?)comment ?? DBNull.Value,
            replacesAssignmentId is Guid link ? link : DBNull.Value).ConfigureAwait(false);

        var noticeType = isReassign ? "role_reassigned" : "role_assigned";
        var lead = isReassign ? "Your manager proposed a different role" : "Your manager proposed a role";
        var message = $"{lead}: {resolved.Role} at {resolved.Level}.";
        if (comment is not null)
            message += " Note: " + comment;
        await InsertNotificationAsync(connection, transaction, employeeId, noticeType, message, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new RoleMappingAssignmentResult(assignmentId, employeeId, "pending_employee", today);
    }

    private static async Task SupersedeAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid assignmentId, CancellationToken cancellationToken)
    {
        await ExecuteAsync(
            connection,
            transaction,
            """
            UPDATE job_roles.employee_role_assignment
            SET decision_status = 'superseded',
                effective_to = CASE
                    WHEN effective_to IS NOT NULL THEN effective_to
                    WHEN effective_from >= CURRENT_DATE THEN effective_from + 1
                    ELSE CURRENT_DATE
                END
            WHERE assignment_id = $1
            """,
            cancellationToken,
            assignmentId).ConfigureAwait(false);
    }

    private async Task<LoadedAssignment?> LoadAssignmentAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        Guid assignmentId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT a.employee_id, p.display_name, a.decision_status, a.assigned_by, f.name, lv.level_code
            FROM job_roles.employee_role_assignment a
            JOIN workforce.person p ON p.employee_id = a.employee_id
            JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            JOIN job_roles.role_level lv ON lv.role_level_id = a.role_level_id
            WHERE a.assignment_id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(assignmentId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new LoadedAssignment(
            reader.GetString(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetString(3),
            reader.GetString(4),
            reader.GetString(5));
    }

    private static async Task InsertNotificationAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        string recipientId,
        string type,
        string message,
        CancellationToken cancellationToken)
    {
        await ExecuteAsync(
            connection,
            transaction,
            """
            INSERT INTO job_roles.notification (notification_id, recipient_id, notification_type, message)
            VALUES ($1, $2, $3, $4)
            """,
            cancellationToken,
            Guid.NewGuid(),
            recipientId,
            type,
            message).ConfigureAwait(false);
    }

    private async Task EnsureReportAsync(NpgsqlConnection connection, string managerId, string employeeId, CancellationToken cancellationToken, NpgsqlTransaction? transaction = null)
    {
        var found = await ScalarAsync(
            connection,
            transaction,
            """
            SELECT 1 FROM workforce.person_team_membership
            WHERE manager_employee_id = $1 AND employee_id = $2 AND to_date IS NULL
            """,
            cancellationToken,
            managerId,
            employeeId);
        if (found is null)
            throw Denied("That person is not on your team.");
    }

    private async Task<(Guid Id, string Name)> CompetencyAsync(NpgsqlConnection connection, string managerId, CancellationToken cancellationToken, NpgsqlTransaction? transaction = null)
    {
        string? code = null;
        Guid? direct = null;
        await using (var command = new NpgsqlCommand(
            """
            SELECT tc.code, pc.competency_id
            FROM workforce.person_competency pc
            LEFT JOIN taxonomy.competency tc ON tc.competency_id = pc.competency_id
            WHERE pc.employee_id = $1
            LIMIT 1
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(managerId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                code = reader.IsDBNull(0) ? null : reader.GetString(0);
                direct = reader.GetGuid(1);
            }
        }

        if (code is not null)
        {
            foreach (var (name, codes) in LevelCatalog.PracticeCodes)
            {
                if (!codes.Contains(code, StringComparer.OrdinalIgnoreCase))
                    continue;
                var id = await ScalarAsync(connection, transaction, "SELECT competency_id FROM skill_language.competency WHERE lower(display_name) = lower($1)", cancellationToken, name) as Guid?;
                if (id is Guid found)
                    return (found, name);
            }
        }

        if (direct is Guid linked)
        {
            var name = await ScalarAsync(connection, transaction, "SELECT display_name FROM skill_language.competency WHERE competency_id = $1", cancellationToken, linked) as string;
            if (name is not null)
                return (linked, name);
        }

        throw Conflict("Your competency is not set, so there are no roles to assign.");
    }

    private async Task<ResolvedVariant> ResolveVariantAsync(
        NpgsqlConnection connection,
        ManagerAssignment choice,
        Guid competencyId,
        string employeeId,
        CancellationToken cancellationToken,
        NpgsqlTransaction? transaction = null)
    {
        var head = await VariantHeadAsync(connection, choice.VariantId, cancellationToken, transaction).ConfigureAwait(false);
        if (head.CompetencyId != competencyId || !head.Active)
            throw Conflict("Choose an active role for your competency.");
        var wanted = string.IsNullOrWhiteSpace(choice.Level) ? null : choice.Level.Trim();
        if (wanted is null || !head.Levels.Contains(wanted, StringComparer.Ordinal))
        {
            var suggested = await ScalarAsync(
                connection,
                transaction,
                "SELECT dl.level_code FROM workforce.person p JOIN job_roles.designation_level dl ON dl.designation_code = p.designation_code WHERE p.employee_id = $1",
                cancellationToken,
                employeeId) as string;
            wanted = Nearest(suggested, head.Levels);
        }

        var levelId = await ScalarAsync(
            connection,
            transaction,
            "SELECT role_level_id FROM job_roles.role_level WHERE role_family_id = $1 AND level_code = $2",
            cancellationToken,
            head.FamilyId,
            wanted) as Guid?;
        if (levelId is null)
            throw Bad("Choose a level this role uses.");
        Guid? trackId = null;
        string? trackName = string.IsNullOrWhiteSpace(choice.Track) ? null : choice.Track.Trim();
        if (head.Tracks.Count > 0)
        {
            if (trackName is null || !head.Tracks.Contains(trackName, StringComparer.Ordinal))
                throw new JobRoleException(422, "validation", "Choose a track this role enables.");
            trackId = await ScalarAsync(
                connection,
                transaction,
                """
                SELECT t.role_track_id FROM job_roles.role_track t
                JOIN job_roles.variant_track vt ON vt.track_id = t.role_track_id AND vt.variant_id = $1 AND vt.is_enabled
                WHERE t.role_family_id = $2 AND t.name = $3
                """,
                cancellationToken,
                choice.VariantId,
                head.FamilyId,
                trackName) as Guid?;
            if (trackId is null)
                throw new JobRoleException(422, "validation", "Choose a track this role enables.");
        }
        else
        {
            trackName = null;
        }

        return new ResolvedVariant(choice.VariantId, levelId.Value, wanted, trackId, trackName, head.Name);
    }

    private async Task<VariantHead> VariantHeadAsync(NpgsqlConnection connection, Guid variantId, CancellationToken cancellationToken, NpgsqlTransaction? transaction = null)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT v.role_family_id, v.competency_id,
                   (v.status = 'Active' OR vv.status = 'active') AND (v.effective_to IS NULL OR v.effective_to > CURRENT_DATE),
                   f.name
            FROM job_roles.role_variant v
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            LEFT JOIN job_roles.variant_version vv ON vv.variant_version_id = v.active_version_id
            WHERE v.variant_id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(variantId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw Missing("That role was not found.");
        var familyId = reader.GetGuid(0);
        var competencyId = reader.GetGuid(1);
        var active = reader.GetBoolean(2);
        var name = reader.GetString(3);
        await reader.DisposeAsync().ConfigureAwait(false);
        var levels = await LevelsAsync(connection, variantId, cancellationToken, transaction).ConfigureAwait(false);
        var tracks = await TracksAsync(connection, variantId, cancellationToken, transaction).ConfigureAwait(false);
        return new VariantHead(variantId, familyId, competencyId, active, name, levels, tracks);
    }

    private static async Task<List<string>> LevelsAsync(NpgsqlConnection connection, Guid variantId, CancellationToken cancellationToken, NpgsqlTransaction? transaction = null)
    {
        var levels = new List<string>();
        await using var command = new NpgsqlCommand(
            """
            SELECT lv.level_code FROM job_roles.role_level lv
            JOIN job_roles.role_variant v ON v.role_family_id = lv.role_family_id
            WHERE v.variant_id = $1
            ORDER BY lv.rank
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(variantId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            levels.Add(reader.GetString(0));
        return levels;
    }

    private static async Task<List<string>> TracksAsync(NpgsqlConnection connection, Guid variantId, CancellationToken cancellationToken, NpgsqlTransaction? transaction = null)
    {
        var tracks = new List<string>();
        await using var command = new NpgsqlCommand(
            """
            SELECT t.name FROM job_roles.variant_track vt
            JOIN job_roles.role_track t ON t.role_track_id = vt.track_id
            WHERE vt.variant_id = $1 AND vt.is_enabled
            ORDER BY t.sort_order, t.name
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(variantId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            tracks.Add(reader.GetString(0));
        return tracks;
    }

    private static string Nearest(string? suggested, IReadOnlyList<string> enabled)
    {
        if (enabled.Count == 0)
            return suggested ?? "Mid";
        if (suggested is not null && enabled.Contains(suggested, StringComparer.Ordinal))
            return suggested;
        var want = Array.IndexOf(LevelOrder, suggested ?? "Mid");
        if (want < 0)
            want = 1;
        return enabled.OrderBy(level => Math.Abs(Array.IndexOf(LevelOrder, level) - want)).First();
    }

    private static DateTimeOffset ReadTimestamp(NpgsqlDataReader reader, int ordinal)
    {
        var value = reader.GetFieldValue<DateTime>(ordinal);
        return new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc));
    }

    private static async Task<int> ExecuteAsync(NpgsqlConnection connection, NpgsqlTransaction? transaction, string sql, CancellationToken cancellationToken, params object[] values)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        foreach (var value in values)
            command.Parameters.AddWithValue(value);
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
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

    private sealed record ResolvedVariant(Guid VariantId, Guid LevelId, string Level, Guid? TrackId, string? Track, string Role);

    private sealed record VariantHead(Guid VariantId, Guid FamilyId, Guid CompetencyId, bool Active, string Name, IReadOnlyList<string> Levels, IReadOnlyList<string> Tracks);

    private sealed record LoadedAssignment(string EmployeeId, string EmployeeName, string DecisionStatus, string? AssignedBy, string RoleName, string Level);
}