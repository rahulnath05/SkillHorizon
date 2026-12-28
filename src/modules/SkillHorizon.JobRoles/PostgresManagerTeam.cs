using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace SkillHorizon.JobRoles;

public sealed class PostgresManagerTeam(NpgsqlDataSource dataSource, IJobRoles roles) : IManagerTeam
{
    private static readonly string[] LevelOrder = ["Junior", "Mid", "Senior", "Lead", "Principal"];
    private static readonly JsonSerializerOptions SnapshotJson = new() { PropertyNameCaseInsensitive = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public async Task<ManagerOverview> OverviewAsync(string managerId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await PromoteAsync(connection, managerId, cancellationToken).ConfigureAwait(false);
        var competency = await CompetencyAsync(connection, managerId, cancellationToken).ConfigureAwait(false);
        var people = await LoadPeopleAsync(connection, managerId, cancellationToken).ConfigureAwait(false);
        var scored = await WithReadinessAsync(connection, people.Where(person => person.Official).ToList(), cancellationToken).ConfigureAwait(false);
        var byId = scored.ToDictionary(person => person.EmployeeId, StringComparer.Ordinal);
        var rows = people.Select(person => byId.TryGetValue(person.EmployeeId, out var ready) ? ready : person).ToList();
        var mapped = rows.Where(person => person.Official).ToList();
        var pending = rows.Count(person => person.ProfilePending);
        var attention = new ManagerAttention(
            rows.Count(person => !person.Official),
            pending,
            rows.Count(person => person.Overdue),
            mapped.Count(person => person.Changed),
            await CountAsync(connection, "SELECT count(*) FROM job_roles.notification WHERE recipient_id = $1 AND read_at IS NULL", cancellationToken, managerId).ConfigureAwait(false));
        var average = mapped.Count == 0 ? 0m : Math.Round(mapped.Average(person => person.Readiness ?? 0m), 1);
        return new ManagerOverview(
            attention,
            await NewRolesAsync(connection, managerId, cancellationToken).ConfigureAwait(false),
            new ManagerSummary(rows.Count, mapped.Count, rows.Count - mapped.Count, pending, average),
            await FeedAsync(connection, managerId, competency.Id, cancellationToken).ConfigureAwait(false),
            competency.Name);
    }

    public async Task<IReadOnlyList<ManagerPerson>> TeamAsync(string managerId, bool mapped, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await PromoteAsync(connection, managerId, cancellationToken).ConfigureAwait(false);
        var people = await LoadPeopleAsync(connection, managerId, cancellationToken).ConfigureAwait(false);
        var chosen = people.Where(person => person.Official == mapped).ToList();
        if (!mapped)
            return chosen;
        return await WithReadinessAsync(connection, chosen, cancellationToken).ConfigureAwait(false);
    }

    public async Task<ManagerPersonDetail> DetailAsync(string managerId, string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await PromoteAsync(connection, managerId, cancellationToken).ConfigureAwait(false);
        await EnsureReportAsync(connection, managerId, employeeId, cancellationToken).ConfigureAwait(false);
        var person = (await LoadPeopleAsync(connection, managerId, cancellationToken).ConfigureAwait(false)).Single(row => row.EmployeeId == employeeId);
        if (person.Official || person.Provisional)
        {
            var scored = await WithReadinessAsync(connection, [person], cancellationToken).ConfigureAwait(false);
            person = scored[0];
        }

        var skills = new List<ManagerProfileSkill>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT s.skill_id, s.public_code, s.display_name, es.self_level, es.manager_level, es.status, es.adjusted_reason
            FROM job_roles.employee_skill es
            JOIN skill_language.skill s ON s.skill_id = es.skill_id
            WHERE es.employee_id = $1
            ORDER BY s.display_name
            """,
            connection))
        {
            command.Parameters.AddWithValue(employeeId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                skills.Add(new ManagerProfileSkill(
                    reader.GetGuid(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetInt16(3),
                    reader.IsDBNull(4) ? null : reader.GetInt16(4),
                    reader.GetString(5),
                    reader.IsDBNull(6) ? null : reader.GetString(6)));
            }
        }

        ReadinessResult? fit = null;
        if (person.VariantId is Guid variantId && person.Level is not null)
            fit = await ScoreAssignmentAsync(connection, employeeId, variantId, person.Level, person.Track, cancellationToken).ConfigureAwait(false);

        var history = new List<ManagerAssignmentHistory>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT f.name, lv.level_code, tr.name, a.assignment_type, a.effective_from, a.effective_to, a.is_provisional, a.end_reason, a.change_reason
            FROM job_roles.employee_role_assignment a
            JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            JOIN job_roles.role_level lv ON lv.role_level_id = a.role_level_id
            LEFT JOIN job_roles.role_track tr ON tr.role_track_id = a.track_id
            WHERE a.employee_id = $1
            ORDER BY a.effective_from DESC, a.created_at DESC
            """,
            connection))
        {
            command.Parameters.AddWithValue(employeeId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                history.Add(new ManagerAssignmentHistory(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.IsDBNull(2) ? null : reader.GetString(2),
                    reader.GetString(3),
                    reader.GetFieldValue<DateOnly>(4),
                    reader.IsDBNull(5) ? null : reader.GetFieldValue<DateOnly>(5),
                    reader.GetBoolean(6),
                    reader.IsDBNull(7) ? null : reader.GetString(7),
                    reader.IsDBNull(8) ? null : reader.GetString(8)));
            }
        }

        return new ManagerPersonDetail(person, true, !person.ProfilePending, person.Official, skills, fit, history);
    }

    public async Task<ReadinessResult> PreviewAsync(string managerId, string employeeId, ManagerAssignment choice, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await EnsureReportAsync(connection, managerId, employeeId, cancellationToken).ConfigureAwait(false);
        var competency = await CompetencyAsync(connection, managerId, cancellationToken).ConfigureAwait(false);
        var resolved = await ResolveVariantAsync(connection, choice.VariantId, choice.Level, choice.Track, competency.Id, employeeId, cancellationToken).ConfigureAwait(false);
        return await ScoreAssignmentAsync(connection, employeeId, choice.VariantId, resolved.Level, resolved.Track, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ManagerRoleCard>> RolesAsync(string managerId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var competency = await CompetencyAsync(connection, managerId, cancellationToken).ConfigureAwait(false);
        var cards = new List<ManagerRoleCard>();
        await using var command = new NpgsqlCommand(
            """
            SELECT v.variant_id, f.name, f.code, COALESCE(vv.version_number, v.version), COALESCE(vv.effective_date, v.effective_from),
                   (SELECT count(*)::int FROM job_roles.employee_role_assignment a
                    JOIN workforce.person_team_membership m ON m.employee_id = a.employee_id AND m.to_date IS NULL AND m.manager_employee_id = $2
                    WHERE a.variant_id = v.variant_id AND a.assignment_type = 'primary' AND a.effective_to IS NULL AND NOT a.is_provisional)
            FROM job_roles.role_variant v
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            LEFT JOIN job_roles.variant_version vv ON vv.variant_version_id = v.active_version_id
            WHERE v.competency_id = $1
              AND (v.status = 'Active' OR vv.status = 'active')
              AND (v.effective_to IS NULL OR v.effective_to > CURRENT_DATE)
            ORDER BY f.name
            """,
            connection);
        command.Parameters.AddWithValue(competency.Id);
        command.Parameters.AddWithValue(managerId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var heads = new List<(Guid Id, string Name, string Code, int Version, DateOnly? Live, int Holders)>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            heads.Add((
                reader.GetGuid(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt32(3),
                reader.IsDBNull(4) ? null : reader.GetFieldValue<DateOnly>(4),
                reader.GetInt32(5)));
        }

        await reader.DisposeAsync().ConfigureAwait(false);
        foreach (var head in heads)
        {
            var levels = await LevelsAsync(connection, head.Id, cancellationToken).ConfigureAwait(false);
            var tracks = await TracksAsync(connection, head.Id, enabledOnly: true, cancellationToken).ConfigureAwait(false);
            cards.Add(new ManagerRoleCard(head.Id, head.Name, head.Code, head.Version, head.Live, levels, tracks, head.Holders));
        }

        return cards;
    }

    public async Task<ManagerRoleDetail> RoleAsync(string managerId, Guid variantId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var competency = await CompetencyAsync(connection, managerId, cancellationToken).ConfigureAwait(false);
        var head = await VariantHeadAsync(connection, variantId, cancellationToken).ConfigureAwait(false);
        if (head.CompetencyId != competency.Id || !head.Active)
            throw Denied("That role is not active for your competency.");
        var detail = await roles.GetAsync(head.FamilyId, cancellationToken).ConfigureAwait(false);
        var variant = detail.Variants.SingleOrDefault(item => item.Id == variantId) ?? throw Missing("That role was not found.");
        var skills = detail.RoleSkills
            .Where(skill => !variant.ExcludedSkills.Contains(skill.SkillId, StringComparer.Ordinal))
            .Where(skill => skill.Track is null || variant.EnabledTracks.Contains(skill.Track, StringComparer.Ordinal))
            .Select(skill => new ManagerRoleSkill(skill.SkillId, skill.Name, skill.Track, skill.IsCore, skill.ChoiceGroup, skill.Targets))
            .Concat(variant.ExtraSkills.Select(skill => new ManagerRoleSkill(skill.SkillId, skill.Name, skill.Track, skill.IsCore, null, skill.Targets)))
            .ToList();
        var holders = await CountAsync(
            connection,
            """
            SELECT count(*) FROM job_roles.employee_role_assignment a
            JOIN workforce.person_team_membership m ON m.employee_id = a.employee_id AND m.to_date IS NULL AND m.manager_employee_id = $2
            WHERE a.variant_id = $1 AND a.assignment_type = 'primary' AND a.effective_to IS NULL AND NOT a.is_provisional
            """,
            cancellationToken,
            variantId,
            managerId).ConfigureAwait(false);
        return new ManagerRoleDetail(variantId, detail.Name, detail.Summary, head.Version, head.LiveOn, head.Levels, head.Tracks, skills, holders);
    }

    public async Task<ManagerRoleChange> ChangeAsync(string managerId, Guid variantId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var competency = await CompetencyAsync(connection, managerId, cancellationToken).ConfigureAwait(false);
        var head = await VariantHeadAsync(connection, variantId, cancellationToken).ConfigureAwait(false);
        if (head.CompetencyId != competency.Id)
            throw Denied("That role is not in your competency.");
        var people = (await LoadPeopleAsync(connection, managerId, cancellationToken).ConfigureAwait(false))
            .Where(person => person.VariantId == variantId && person.Official && person.Changed)
            .ToList();
        var (before, after, version) = await VersionPairAsync(connection, variantId, cancellationToken).ConfigureAwait(false);
        var changes = DescribeChange(before, after, people.FirstOrDefault()?.Level);
        var affected = new List<ManagerChangePerson>();
        foreach (var person in people)
        {
            var current = await ScoreAssignmentAsync(connection, person.EmployeeId, variantId, person.Level!, person.Track, cancellationToken).ConfigureAwait(false);
            decimal? earlier = null;
            if (before is not null)
            {
                var detail = await roles.GetAsync(head.FamilyId, cancellationToken).ConfigureAwait(false);
                var swapped = detail with { Variants = detail.Variants.Select(item => item.Id == variantId ? before : item).ToList() };
                var levels = await CurrentLevelsAsync(connection, person.EmployeeId, cancellationToken).ConfigureAwait(false);
                earlier = PostgresJobRoles.Score(person.EmployeeId, DateOnly.FromDateTime(DateTime.UtcNow), detail.Name, competency.Name, person.Level!, person.Track, null, swapped, before, levels).ReadinessPct;
            }

            affected.Add(new ManagerChangePerson(person.EmployeeId, person.Name, earlier, current.ReadinessPct));
        }

        return new ManagerRoleChange(variantId, head.Name, version, changes, affected);
    }

    public async Task<ManagerGaps> GapsAsync(string managerId, Guid? variantId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var people = (await LoadPeopleAsync(connection, managerId, cancellationToken).ConfigureAwait(false))
            .Where(person => person.Official && (variantId is null || person.VariantId == variantId))
            .ToList();
        var unconfirmed = await CountAsync(
            connection,
            """
            SELECT count(*) FROM job_roles.employee_skill es
            JOIN workforce.person_team_membership m ON m.employee_id = es.employee_id AND m.to_date IS NULL AND m.manager_employee_id = $1
            WHERE es.status = 'pending'
            """,
            cancellationToken,
            managerId).ConfigureAwait(false);
        var buckets = new Dictionary<string, (string Name, int Below, int InRole, List<ManagerGapPerson> People)>(StringComparer.Ordinal);
        foreach (var person in people)
        {
            if (person.VariantId is not Guid variant || person.Level is null)
                continue;
            var fit = await ScoreAssignmentAsync(connection, person.EmployeeId, variant, person.Level, person.Track, cancellationToken).ConfigureAwait(false);
            foreach (var skill in fit.Skills.Where(skill => skill.CountsForReadiness))
            {
                if (!buckets.TryGetValue(skill.SkillId, out var bucket))
                    bucket = (skill.Name, 0, 0, []);
                bucket.InRole++;
                if (skill.Gap > 0)
                {
                    bucket.Below++;
                    bucket.People.Add(new ManagerGapPerson(person.EmployeeId, person.Name, skill.Current, skill.Target));
                }

                buckets[skill.SkillId] = bucket;
            }
        }

        var skills = buckets
            .Select(pair => new ManagerGapSkill(pair.Key, pair.Value.Name, pair.Value.Below, pair.Value.InRole, pair.Value.People))
            .OrderByDescending(skill => skill.Below)
            .ThenBy(skill => skill.Name, StringComparer.Ordinal)
            .ToList();
        return new ManagerGaps(unconfirmed, skills);
    }

    public Task<AssignmentResult> AssignAsync(string managerId, string employeeId, ManagerAssignment choice, bool provisional, CancellationToken cancellationToken) =>
        WriteAssignmentAsync(managerId, employeeId, choice, provisional, null, cancellationToken);

    public Task<AssignmentResult> ChangeAssignmentAsync(string managerId, string employeeId, ManagerAssignment choice, string reason, CancellationToken cancellationToken)
    {
        var note = (reason ?? "").Trim();
        if (note.Length == 0)
            throw Bad("A reason is required to change a role.");
        return WriteAssignmentAsync(managerId, employeeId, choice, false, note, cancellationToken);
    }

    public async Task RemoveAssignmentAsync(string managerId, string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await EnsureReportAsync(connection, managerId, employeeId, cancellationToken, transaction).ConfigureAwait(false);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await ExecuteAsync(
            connection,
            transaction,
            """
            UPDATE job_roles.employee_role_assignment
            SET effective_to = CASE WHEN effective_from >= $2 THEN effective_from + 1 ELSE $2 END,
                end_reason = 'moved_out'
            WHERE employee_id = $1 AND effective_to IS NULL
            """,
            cancellationToken,
            employeeId,
            today).ConfigureAwait(false);
        await ExecuteAsync(
            connection,
            transaction,
            """
            UPDATE workforce.person_team_membership
            SET to_date = CASE WHEN from_date >= $3 THEN from_date ELSE $3 END
            WHERE employee_id = $1 AND manager_employee_id = $2 AND to_date IS NULL
            """,
            cancellationToken,
            employeeId,
            managerId,
            today).ConfigureAwait(false);
        await ExecuteAsync(
            connection,
            transaction,
            "UPDATE workforce.person SET manager_employee_id = NULL WHERE employee_id = $1 AND manager_employee_id = $2",
            cancellationToken,
            employeeId,
            managerId).ConfigureAwait(false);
        await ExecuteAsync(
            connection,
            transaction,
            "DELETE FROM workforce.management_relationship WHERE report_employee_id = $1 AND manager_employee_id = $2",
            cancellationToken,
            employeeId,
            managerId).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task RemindAsync(string managerId, string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await EnsureReportAsync(connection, managerId, employeeId, cancellationToken, transaction).ConfigureAwait(false);
        var status = await ScalarAsync(connection, transaction, "SELECT status FROM job_roles.skill_profile WHERE employee_id = $1", cancellationToken, employeeId) as string;
        if (string.Equals(status, "done", StringComparison.Ordinal))
            throw Conflict("This skill profile is already done.");
        if (status is null)
        {
            await ExecuteAsync(connection, transaction, "INSERT INTO job_roles.skill_profile (employee_id, status) VALUES ($1, 'not_started')", cancellationToken, employeeId).ConfigureAwait(false);
        }

        await ExecuteAsync(connection, transaction, "UPDATE job_roles.skill_profile SET last_reminder_at = now() WHERE employee_id = $1", cancellationToken, employeeId).ConfigureAwait(false);
        var manager = await ScalarAsync(connection, transaction, "SELECT display_name FROM workforce.person WHERE employee_id = $1", cancellationToken, managerId) as string ?? "Your manager";
        await NotifyAsync(connection, transaction, employeeId, "profile_reminder", $"{manager} asked you to finish your skill profile.", cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task ConfirmSkillAsync(string managerId, string employeeId, Guid skillId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await EnsureReportAsync(connection, managerId, employeeId, cancellationToken, transaction).ConfigureAwait(false);
        var self = await ScalarAsync(connection, transaction, "SELECT self_level FROM job_roles.employee_skill WHERE employee_id = $1 AND skill_id = $2", cancellationToken, employeeId, skillId);
        if (self is not short level)
            throw Missing("That skill is not on this profile.");
        await ExecuteAsync(
            connection,
            transaction,
            """
            UPDATE job_roles.employee_skill
            SET manager_level = self_level, status = 'confirmed', adjusted_reason = NULL, reviewed_by = $3, reviewed_at = now()
            WHERE employee_id = $1 AND skill_id = $2
            """,
            cancellationToken,
            employeeId,
            skillId,
            managerId).ConfigureAwait(false);
        await WriteLevelAsync(connection, transaction, employeeId, skillId, level, managerId, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task AdjustSkillAsync(string managerId, string employeeId, Guid skillId, int level, string reason, CancellationToken cancellationToken)
    {
        var note = (reason ?? "").Trim();
        if (note.Length == 0)
            throw Bad("An adjustment needs a reason.");
        if (level is < 0 or > 5)
            throw Bad("A level is from 0 to 5.");
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await EnsureReportAsync(connection, managerId, employeeId, cancellationToken, transaction).ConfigureAwait(false);
        var updated = await ExecuteAsync(
            connection,
            transaction,
            """
            UPDATE job_roles.employee_skill
            SET manager_level = $3, status = 'adjusted', adjusted_reason = $4, reviewed_by = $5, reviewed_at = now()
            WHERE employee_id = $1 AND skill_id = $2
            """,
            cancellationToken,
            employeeId,
            skillId,
            (short)level,
            note,
            managerId).ConfigureAwait(false);
        if (updated == 0)
            throw Missing("That skill is not on this profile.");
        await WriteLevelAsync(connection, transaction, employeeId, skillId, (short)level, managerId, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<Guid> FlagMissingRoleAsync(string managerId, string? employeeId, string note, CancellationToken cancellationToken)
    {
        var text = (note ?? "").Trim();
        if (text.Length == 0)
            throw Bad("Tell the competency lead what is missing.");
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var competency = await CompetencyAsync(connection, managerId, cancellationToken, transaction).ConfigureAwait(false);
        var person = string.IsNullOrWhiteSpace(employeeId) ? null : employeeId.Trim();
        if (person is not null)
            await EnsureReportAsync(connection, managerId, person, cancellationToken, transaction).ConfigureAwait(false);
        var id = Guid.NewGuid();
        await ExecuteAsync(
            connection,
            transaction,
            """
            INSERT INTO job_roles.missing_role_flag (flag_id, employee_id, competency_id, raised_by, note)
            VALUES ($1, $2, $3, $4, $5)
            """,
            cancellationToken,
            id,
            (object?)person ?? DBNull.Value,
            competency.Id,
            managerId,
            text).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return id;
    }

    public async Task<IReadOnlyList<ManagerNotice>> NoticesAsync(string managerId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var notices = new List<ManagerNotice>();
        await using var command = new NpgsqlCommand(
            """
            SELECT notification_id, notification_type, message, created_at, read_at IS NULL
            FROM job_roles.notification
            WHERE recipient_id = $1
            ORDER BY created_at DESC
            LIMIT 40
            """,
            connection);
        command.Parameters.AddWithValue(managerId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            notices.Add(new ManagerNotice(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), Timestamp(reader, 3), reader.GetBoolean(4)));
        return notices;
    }

    public async Task MarkNoticeReadAsync(string managerId, Guid noticeId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var updated = await ExecuteAsync(
            connection,
            null,
            "UPDATE job_roles.notification SET read_at = now() WHERE notification_id = $1 AND recipient_id = $2",
            cancellationToken,
            noticeId,
            managerId).ConfigureAwait(false);
        if (updated == 0)
            throw Missing("That notification was not found.");
    }

    public async Task MarkVersionSeenAsync(string managerId, Guid variantId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await ExecuteAsync(
            connection,
            null,
            """
            UPDATE job_roles.employee_role_assignment a
            SET seen_version_id = v.active_version_id
            FROM job_roles.role_variant v, workforce.person_team_membership m
            WHERE a.variant_id = v.variant_id
              AND a.variant_id = $2
              AND a.employee_id = m.employee_id
              AND m.manager_employee_id = $1
              AND m.to_date IS NULL
              AND a.effective_to IS NULL
              AND v.active_version_id IS NOT NULL
            """,
            cancellationToken,
            managerId,
            variantId).ConfigureAwait(false);
    }

    private async Task<AssignmentResult> WriteAssignmentAsync(string managerId, string employeeId, ManagerAssignment choice, bool provisional, string? reason, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await EnsureReportAsync(connection, managerId, employeeId, cancellationToken, transaction).ConfigureAwait(false);
        var done = await SkillProfileReadiness.HasCompleteProfileAsync(connection, employeeId, cancellationToken, transaction).ConfigureAwait(false);
        if (provisional && done)
            throw Conflict("The skill profile is done. Assign the role.");
        if (!provisional && !done)
            throw Conflict("A skill profile has to be done before a role can be assigned.");
        var competency = await CompetencyAsync(connection, managerId, cancellationToken, transaction).ConfigureAwait(false);
        var primary = await ResolveVariantAsync(connection, choice.VariantId, choice.Level, choice.Track, competency.Id, employeeId, cancellationToken, transaction).ConfigureAwait(false);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await CloseOpenAsync(connection, transaction, employeeId, "primary", "changed", today, cancellationToken).ConfigureAwait(false);
        var assignmentId = await InsertAssignmentAsync(connection, transaction, employeeId, primary, "primary", provisional, reason, managerId, today, cancellationToken).ConfigureAwait(false);
        if (choice.GrowthVariantId is Guid growthId && growthId != Guid.Empty)
        {
            var growth = await ResolveVariantAsync(connection, growthId, choice.GrowthLevel, choice.GrowthTrack, competency.Id, employeeId, cancellationToken, transaction).ConfigureAwait(false);
            await CloseOpenAsync(connection, transaction, employeeId, "growth", "changed", today, cancellationToken).ConfigureAwait(false);
            await InsertAssignmentAsync(connection, transaction, employeeId, growth, "growth", provisional, reason, managerId, today, cancellationToken).ConfigureAwait(false);
        }

        if (!provisional)
        {
            var message = $"You have been assigned {primary.Role} at {primary.Level}.";
            await NotifyAsync(connection, transaction, employeeId, "role_assigned", message, cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new AssignmentResult(assignmentId, employeeId, provisional ? "provisional" : "primary", today);
    }

    private async Task PromoteAsync(NpgsqlConnection connection, string managerId, CancellationToken cancellationToken)
    {
        var ready = new List<(string EmployeeId, string Role, string Level)>();
        await using (var command = new NpgsqlCommand(
            """
            UPDATE job_roles.employee_role_assignment a
            SET is_provisional = false
            FROM job_roles.skill_profile sp, workforce.person_team_membership m, job_roles.role_variant v, job_roles.role_family f, job_roles.role_level lv
            WHERE a.employee_id = sp.employee_id
              AND sp.status = 'done'
              AND a.is_provisional
              AND a.effective_to IS NULL
              AND a.assignment_type = 'primary'
              AND m.employee_id = a.employee_id
              AND m.manager_employee_id = $1
              AND m.to_date IS NULL
              AND v.variant_id = a.variant_id
              AND f.role_family_id = v.role_family_id
              AND lv.role_level_id = a.role_level_id
            RETURNING a.employee_id, f.name, lv.level_code
            """,
            connection))
        {
            command.Parameters.AddWithValue(managerId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                ready.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2)));
        }

        await ExecuteAsync(
            connection,
            null,
            """
            UPDATE job_roles.employee_role_assignment a
            SET is_provisional = false
            FROM job_roles.skill_profile sp, workforce.person_team_membership m
            WHERE a.employee_id = sp.employee_id
              AND sp.status = 'done'
              AND a.is_provisional
              AND a.effective_to IS NULL
              AND a.assignment_type = 'growth'
              AND m.employee_id = a.employee_id
              AND m.manager_employee_id = $1
              AND m.to_date IS NULL
            """,
            cancellationToken,
            managerId).ConfigureAwait(false);
        foreach (var (employeeId, role, level) in ready)
            await NotifyAsync(connection, null, employeeId, "role_assigned", $"You have been assigned {role} at {level}.", cancellationToken).ConfigureAwait(false);
    }

    private async Task<List<ManagerPerson>> LoadPeopleAsync(NpgsqlConnection connection, string managerId, CancellationToken cancellationToken)
    {
        await SkillProfileBridge.PromoteManagerTeamAsync(connection, managerId, cancellationToken).ConfigureAwait(false);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var people = new List<ManagerPerson>();
        await using var command = new NpgsqlCommand(
            """
            SELECT p.employee_id, p.display_name, COALESCE(des.display_name, ''), m.from_date,
                   COALESCE(sp.status, 'not_started'),
                   a.assignment_id IS NOT NULL, COALESCE(a.is_provisional, false), COALESCE(a.decision_status, ''),
                   f.name, a.variant_id, lv.level_code, tr.name,
                   v.active_version_id, a.seen_version_id, vv.version_number, dl.level_code,
                   COALESCE((
                       SELECT old.end_reason FROM job_roles.employee_role_assignment old
                       WHERE old.employee_id = p.employee_id AND old.assignment_type = 'primary' AND old.effective_to IS NOT NULL
                       ORDER BY old.effective_to DESC, old.created_at DESC LIMIT 1
                   ), '')
            FROM workforce.person_team_membership m
            JOIN workforce.person p ON p.employee_id = m.employee_id
            LEFT JOIN workforce.designation des ON des.designation_code = p.designation_code
            LEFT JOIN job_roles.designation_level dl ON dl.designation_code = p.designation_code
            LEFT JOIN job_roles.skill_profile sp ON sp.employee_id = p.employee_id
            LEFT JOIN job_roles.employee_role_assignment a
              ON a.employee_id = p.employee_id AND a.assignment_type = 'primary' AND a.effective_to IS NULL
            LEFT JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
            LEFT JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            LEFT JOIN job_roles.role_level lv ON lv.role_level_id = a.role_level_id
            LEFT JOIN job_roles.role_track tr ON tr.role_track_id = a.track_id
            LEFT JOIN job_roles.variant_version vv ON vv.variant_version_id = v.active_version_id
            WHERE m.manager_employee_id = $1 AND m.to_date IS NULL AND p.employment_status = 'active'
            ORDER BY p.display_name
            """,
            connection);
        command.Parameters.AddWithValue(managerId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var added = reader.GetFieldValue<DateOnly>(3);
            var days = Math.Max(0, today.DayNumber - added.DayNumber);
            var open = reader.GetBoolean(5);
            var provisional = open && reader.GetBoolean(6);
            var awaitingEmployee = open && string.Equals(reader.GetString(7), "pending_employee", StringComparison.Ordinal);
            var official = open && !provisional && !awaitingEmployee;
            var profile = reader.GetString(4);
            var pending = !string.Equals(profile, "done", StringComparison.Ordinal);
            var retired = !official && string.Equals(reader.GetString(16), "role_retired", StringComparison.Ordinal);
            Guid? active = reader.IsDBNull(12) ? null : reader.GetGuid(12);
            Guid? seen = reader.IsDBNull(13) ? null : reader.GetGuid(13);
            var changed = official && active is not null && seen != active;
            var version = reader.IsDBNull(14) ? (int?)null : reader.GetInt32(14);
            people.Add(new ManagerPerson(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                added,
                days,
                profile,
                pending,
                retired,
                !official && !awaitingEmployee && days > 30,
                provisional,
                awaitingEmployee,
                reader.IsDBNull(15) ? null : reader.GetString(15),
                reader.IsDBNull(8) ? null : reader.GetString(8),
                reader.IsDBNull(9) ? null : reader.GetGuid(9),
                reader.IsDBNull(10) ? null : reader.GetString(10),
                reader.IsDBNull(11) ? null : reader.GetString(11),
                null,
                changed,
                changed && version is int number ? $"v{number} live" : null,
                []));
        }

        return people;
    }

    private async Task<List<ManagerPerson>> WithReadinessAsync(NpgsqlConnection connection, List<ManagerPerson> people, CancellationToken cancellationToken)
    {
        var scored = new List<ManagerPerson>(people.Count);
        foreach (var person in people)
        {
            if (person.VariantId is not Guid variantId || person.Level is null)
            {
                scored.Add(person);
                continue;
            }

            var fit = await ScoreAssignmentAsync(connection, person.EmployeeId, variantId, person.Level, person.Track, cancellationToken).ConfigureAwait(false);
            var gaps = fit.Gaps.Take(2).Select(gap => $"{gap.Name} L{gap.Current}—L{gap.Target}").ToList();
            var roleReadiness = await LoadRoleReadinessForEmployeeAsync(connection, person.EmployeeId, cancellationToken).ConfigureAwait(false);
            scored.Add(person with { Readiness = fit.ReadinessPct, Gaps = gaps, RoleReadiness = roleReadiness });
        }

        return scored;
    }

    private static async Task<ManagerRoleReadinessView?> LoadRoleReadinessForEmployeeAsync(
        NpgsqlConnection connection,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT a.assignment_id, a.assigned_at, v.readiness_window_days,
                   count(p.skill_id) FILTER (WHERE true)::int,
                   count(p.skill_id) FILTER (WHERE p.status = 'cleared')::int,
                   count(p.skill_id) FILTER (WHERE p.status = 'retake_pending')::int
            FROM job_roles.employee_role_assignment a
            JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
            LEFT JOIN job_roles.role_assignment_skill_progress p ON p.assignment_id = a.assignment_id
            WHERE a.employee_id = $1
              AND a.assignment_type = 'primary'
              AND a.effective_to IS NULL
              AND a.decision_status = 'approved'
              AND NOT a.is_provisional
            GROUP BY a.assignment_id, a.assigned_at, v.readiness_window_days
            LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;

        var assigned = reader.GetFieldValue<DateTimeOffset>(1);
        var windowDays = RoleReadinessWindow.NormalizeOrDefault(reader.GetInt32(2));
        var total = reader.GetInt32(3);
        var cleared = reader.GetInt32(4);
        var retakes = reader.GetInt32(5);
        var dayCount = TimelineService.ElapsedWholeDays(assigned, DateTimeOffset.UtcNow);
        var pct = windowDays == 0 ? 0m : Math.Round((decimal)dayCount / windowDays * 100m, 2);
        return new ManagerRoleReadinessView(dayCount, windowDays, pct, cleared, total, retakes, dayCount > windowDays);
    }

    private async Task<ReadinessResult> ScoreAssignmentAsync(NpgsqlConnection connection, string employeeId, Guid variantId, string level, string? track, CancellationToken cancellationToken)
    {
        var head = await VariantHeadAsync(connection, variantId, cancellationToken).ConfigureAwait(false);
        var detail = await roles.GetAsync(head.FamilyId, cancellationToken).ConfigureAwait(false);
        var variant = detail.Variants.Single(item => item.Id == variantId);
        var levels = await CurrentLevelsAsync(connection, employeeId, cancellationToken).ConfigureAwait(false);
        return PostgresJobRoles.Score(employeeId, DateOnly.FromDateTime(DateTime.UtcNow), detail.Name, head.Competency, level, track, null, detail, variant, levels);
    }

    private static async Task<Dictionary<string, int>> CurrentLevelsAsync(NpgsqlConnection connection, string employeeId, CancellationToken cancellationToken)
    {
        var levels = new Dictionary<string, int>(StringComparer.Ordinal);
        await using var command = new NpgsqlCommand(
            """
            SELECT s.public_code, COALESCE(es.manager_level, es.self_level)
            FROM job_roles.employee_skill es
            JOIN skill_language.skill s ON s.skill_id = es.skill_id
            WHERE es.employee_id = $1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            levels[reader.GetString(0)] = reader.GetInt16(1);
        return levels;
    }

    private async Task<List<ManagerRoleNotice>> NewRolesAsync(NpgsqlConnection connection, string managerId, CancellationToken cancellationToken)
    {
        var notices = new List<ManagerRoleNotice>();
        await using var command = new NpgsqlCommand(
            """
            SELECT n.notification_id, v.variant_id, COALESCE(f.name, 'Role'), COALESCE(vv.version_number, v.version, 1),
                   COALESCE(va.note, ''), n.message, n.created_at
            FROM job_roles.notification n
            LEFT JOIN job_roles.variant_activation va ON va.activation_id = n.linked_activation_id
            LEFT JOIN job_roles.variant_version vv ON vv.variant_version_id = va.variant_version_id
            LEFT JOIN job_roles.role_variant v ON v.variant_id = vv.variant_id
            LEFT JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            WHERE n.recipient_id = $1 AND n.notification_type = 'role_activation' AND n.read_at IS NULL
            ORDER BY n.created_at DESC
            LIMIT 6
            """,
            connection);
        command.Parameters.AddWithValue(managerId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            notices.Add(new ManagerRoleNotice(
                reader.GetGuid(0),
                reader.IsDBNull(1) ? null : reader.GetGuid(1),
                reader.GetString(2),
                reader.GetInt32(3),
                reader.GetString(4),
                reader.GetString(5),
                Timestamp(reader, 6)));
        }

        return notices;
    }

    private static async Task<List<ManagerFeedItem>> FeedAsync(NpgsqlConnection connection, string managerId, Guid? competencyId, CancellationToken cancellationToken)
    {
        var items = new List<ManagerFeedItem>();
        await using var command = new NpgsqlCommand(
            """
            SELECT kind, summary, happened_on FROM (
                SELECT 'assignment' AS kind,
                       p.display_name || ' · ' || f.name || ' ' || lv.level_code || CASE WHEN a.is_provisional THEN ' pre-selected' ELSE ' assigned' END AS summary,
                       a.created_at AS happened_on
                FROM job_roles.employee_role_assignment a
                JOIN workforce.person_team_membership m ON m.employee_id = a.employee_id AND m.manager_employee_id = $1
                JOIN workforce.person p ON p.employee_id = a.employee_id
                JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
                JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
                JOIN job_roles.role_level lv ON lv.role_level_id = a.role_level_id
                WHERE a.assignment_type = 'primary'
                UNION ALL
                SELECT 'version', f.name || ' v' || vv.version_number::text || ' went live', va.created_at
                FROM job_roles.variant_activation va
                JOIN job_roles.variant_version vv ON vv.variant_version_id = va.variant_version_id
                JOIN job_roles.role_variant v ON v.variant_id = vv.variant_id
                JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
                WHERE va.status = 'live' AND v.competency_id = $2
                UNION ALL
                SELECT 'adjustment', p.display_name || ' · ' || s.display_name || ' adjusted', es.reviewed_at
                FROM job_roles.employee_skill es
                JOIN workforce.person_team_membership m ON m.employee_id = es.employee_id AND m.manager_employee_id = $1 AND m.to_date IS NULL
                JOIN workforce.person p ON p.employee_id = es.employee_id
                JOIN skill_language.skill s ON s.skill_id = es.skill_id
                WHERE es.status = 'adjusted' AND es.reviewed_at IS NOT NULL
                UNION ALL
                SELECT 'joined', p.display_name || ' joined your team', m.from_date::timestamptz
                FROM workforce.person_team_membership m
                JOIN workforce.person p ON p.employee_id = m.employee_id
                WHERE m.manager_employee_id = $1
            ) AS feed
            WHERE happened_on IS NOT NULL
            ORDER BY happened_on DESC
            LIMIT 12
            """,
            connection);
        command.Parameters.AddWithValue(managerId);
        command.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Uuid, Value = (object?)competencyId ?? DBNull.Value });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            items.Add(new ManagerFeedItem(reader.GetString(0), reader.GetString(1), Timestamp(reader, 2)));
        return items;
    }

    private async Task<(VariantView? Before, VariantView? After, int Version)> VersionPairAsync(NpgsqlConnection connection, Guid variantId, CancellationToken cancellationToken)
    {
        string? activeJson = null;
        string? seenJson = null;
        var version = 1;
        await using (var command = new NpgsqlCommand(
            """
            SELECT vv.version_number, vv.role_data::text,
                   (SELECT old.role_data::text FROM job_roles.variant_version old
                    WHERE old.variant_id = v.variant_id AND old.variant_version_id <> vv.variant_version_id AND old.status = 'retired'
                    ORDER BY old.version_number DESC LIMIT 1)
            FROM job_roles.role_variant v
            LEFT JOIN job_roles.variant_version vv ON vv.variant_version_id = v.active_version_id
            WHERE v.variant_id = $1
            """,
            connection))
        {
            command.Parameters.AddWithValue(variantId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                version = reader.IsDBNull(0) ? 1 : reader.GetInt32(0);
                activeJson = reader.IsDBNull(1) ? null : reader.GetString(1);
                seenJson = reader.IsDBNull(2) ? null : reader.GetString(2);
            }
        }

        return (ReadVariant(seenJson), ReadVariant(activeJson), version);
    }

    private static VariantView? ReadVariant(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;
        try
        {
            return JsonSerializer.Deserialize<SnapshotBody>(json, SnapshotJson)?.Variant;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static List<string> DescribeChange(VariantView? before, VariantView? after, string? level)
    {
        if (before is null || after is null)
            return ["A new version is live."];
        var changes = new List<string>();
        var beforeExtras = before.ExtraSkills.Select(skill => skill.SkillId).ToHashSet(StringComparer.Ordinal);
        var afterExtras = after.ExtraSkills.Select(skill => skill.SkillId).ToHashSet(StringComparer.Ordinal);
        foreach (var skill in after.ExtraSkills.Where(skill => !beforeExtras.Contains(skill.SkillId)))
            changes.Add($"{skill.Name} added");
        foreach (var skill in before.ExtraSkills.Where(skill => !afterExtras.Contains(skill.SkillId)))
            changes.Add($"{skill.Name} removed");
        foreach (var skill in after.ExcludedSkills.Except(before.ExcludedSkills, StringComparer.Ordinal))
            changes.Add($"{skill} removed");
        foreach (var skill in before.ExcludedSkills.Except(after.ExcludedSkills, StringComparer.Ordinal))
            changes.Add($"{skill} added back");
        if (level is not null)
        {
            foreach (var over in after.Overrides)
            {
                var previous = before.Overrides.FirstOrDefault(item => item.SkillId == over.SkillId && item.Level == over.Level);
                if (previous is not null && previous.Target != over.Target && over.Level == level)
                    changes.Add($"{over.SkillId} target {previous.Target} → {over.Target}");
            }
        }

        return changes.Count == 0 ? ["Targets moved to the live version."] : changes;
    }

    private async Task<ResolvedVariant> ResolveVariantAsync(
        NpgsqlConnection connection,
        Guid variantId,
        string? level,
        string? track,
        Guid competencyId,
        string employeeId,
        CancellationToken cancellationToken,
        NpgsqlTransaction? transaction = null)
    {
        var head = await VariantHeadAsync(connection, variantId, cancellationToken, transaction).ConfigureAwait(false);
        if (head.CompetencyId != competencyId || !head.Active)
            throw Conflict("Choose an active role for your competency.");
        var wanted = string.IsNullOrWhiteSpace(level) ? null : level.Trim();
        if (wanted is null || !head.Levels.Contains(wanted, StringComparer.Ordinal))
        {
            var suggested = await ScalarAsync(connection, transaction, "SELECT dl.level_code FROM workforce.person p JOIN job_roles.designation_level dl ON dl.designation_code = p.designation_code WHERE p.employee_id = $1", cancellationToken, employeeId) as string;
            wanted = Nearest(suggested, head.Levels);
        }

        var levelId = await ScalarAsync(connection, transaction, "SELECT role_level_id FROM job_roles.role_level WHERE role_family_id = $1 AND level_code = $2", cancellationToken, head.FamilyId, wanted) as Guid?;
        if (levelId is null)
            throw Bad("Choose a level this role uses.");
        Guid? trackId = null;
        string? trackName = string.IsNullOrWhiteSpace(track) ? null : track.Trim();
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
                variantId,
                head.FamilyId,
                trackName) as Guid?;
            if (trackId is null)
                throw new JobRoleException(422, "validation", "Choose a track this role enables.");
        }
        else
        {
            trackName = null;
        }

        return new ResolvedVariant(variantId, head.FamilyId, levelId.Value, wanted, trackId, trackName, head.Name);
    }

    private async Task CloseOpenAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, string employeeId, string type, string reason, DateOnly today, CancellationToken cancellationToken)
    {
        await ExecuteAsync(
            connection,
            transaction,
            """
            UPDATE job_roles.employee_role_assignment
            SET effective_to = CASE WHEN effective_from >= $3 THEN effective_from + 1 ELSE $3 END,
                end_reason = $4
            WHERE employee_id = $1 AND assignment_type = $2 AND effective_to IS NULL
            """,
            cancellationToken,
            employeeId,
            type,
            today,
            reason).ConfigureAwait(false);
    }

    private async Task<Guid> InsertAssignmentAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        ResolvedVariant variant,
        string type,
        bool provisional,
        string? reason,
        string managerId,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        await ExecuteAsync(
            connection,
            transaction,
            """
            INSERT INTO job_roles.employee_role_assignment (
                assignment_id, employee_id, variant_id, role_level_id, track_id, assignment_type,
                effective_from, assigned_by, is_provisional, change_reason, seen_version_id)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10,
                (SELECT active_version_id FROM job_roles.role_variant WHERE variant_id = $3))
            """,
            cancellationToken,
            id,
            employeeId,
            variant.VariantId,
            variant.LevelId,
            (object?)variant.TrackId ?? DBNull.Value,
            type,
            today,
            managerId,
            provisional,
            (object?)reason ?? DBNull.Value).ConfigureAwait(false);
        return id;
    }

    private static async Task NotifyAsync(NpgsqlConnection connection, NpgsqlTransaction? transaction, string employeeId, string type, string message, CancellationToken cancellationToken)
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
            employeeId,
            type,
            message).ConfigureAwait(false);
    }

    private static async Task WriteLevelAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, string employeeId, Guid skillId, short level, string managerId, CancellationToken cancellationToken)
    {
        await ExecuteAsync(
            connection,
            transaction,
            """
            INSERT INTO job_roles.person_skill_level (person_skill_level_id, employee_id, skill_id, current_level, source, assessed_on, assessed_by)
            VALUES ($1, $2, $3, $4, 'manager', CURRENT_DATE, $5)
            ON CONFLICT ON CONSTRAINT person_skill_level_once
            DO UPDATE SET current_level = EXCLUDED.current_level, assessed_by = EXCLUDED.assessed_by
            """,
            cancellationToken,
            Guid.NewGuid(),
            employeeId,
            skillId,
            level,
            managerId).ConfigureAwait(false);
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

    private async Task<Guid?> CompetencyIdOrNullAsync(NpgsqlConnection connection, string managerId, CancellationToken cancellationToken)
    {
        try
        {
            return (await CompetencyAsync(connection, managerId, cancellationToken).ConfigureAwait(false)).Id;
        }
        catch (JobRoleException)
        {
            return null;
        }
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

    private async Task<VariantHead> VariantHeadAsync(NpgsqlConnection connection, Guid variantId, CancellationToken cancellationToken, NpgsqlTransaction? transaction = null)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT v.role_family_id, v.competency_id, c.display_name, f.name,
                   COALESCE(vv.version_number, v.version),
                   COALESCE(vv.effective_date, v.effective_from),
                   (v.status = 'Active' OR vv.status = 'active') AND (v.effective_to IS NULL OR v.effective_to > CURRENT_DATE)
            FROM job_roles.role_variant v
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            JOIN skill_language.competency c ON c.competency_id = v.competency_id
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
        var competency = reader.GetString(2);
        var name = reader.GetString(3);
        var version = reader.GetInt32(4);
        DateOnly? live = reader.IsDBNull(5) ? null : reader.GetFieldValue<DateOnly>(5);
        var active = reader.GetBoolean(6);
        await reader.DisposeAsync().ConfigureAwait(false);
        var levels = await LevelsAsync(connection, variantId, cancellationToken, transaction).ConfigureAwait(false);
        var tracks = await TracksAsync(connection, variantId, enabledOnly: true, cancellationToken, transaction).ConfigureAwait(false);
        return new VariantHead(variantId, familyId, competencyId, competency, name, version, live, active, levels, tracks);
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

    private static async Task<List<string>> TracksAsync(NpgsqlConnection connection, Guid variantId, bool enabledOnly, CancellationToken cancellationToken, NpgsqlTransaction? transaction = null)
    {
        var tracks = new List<string>();
        await using var command = new NpgsqlCommand(
            """
            SELECT t.name FROM job_roles.variant_track vt
            JOIN job_roles.role_track t ON t.role_track_id = vt.track_id
            WHERE vt.variant_id = $1 AND ($2 = false OR vt.is_enabled)
            ORDER BY t.sort_order, t.name
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(variantId);
        command.Parameters.AddWithValue(enabledOnly);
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

    private static async Task<int> CountAsync(NpgsqlConnection connection, string sql, CancellationToken cancellationToken, params object[] values)
    {
        var result = await ScalarAsync(connection, null, sql, cancellationToken, values).ConfigureAwait(false);
        return result is int number ? number : Convert.ToInt32(result ?? 0);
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

    private static DateTimeOffset Timestamp(NpgsqlDataReader reader, int ordinal)
    {
        var value = reader.GetFieldValue<DateTime>(ordinal);
        return new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc));
    }

    private static JobRoleException Bad(string message) => new(400, "bad_request", message);

    private static JobRoleException Missing(string message) => new(404, "not_found", message);

    private static JobRoleException Conflict(string message) => new(409, "conflict", message);

    private static JobRoleException Denied(string message) => new(403, "forbidden", message);

    private sealed record ResolvedVariant(Guid VariantId, Guid FamilyId, Guid LevelId, string Level, Guid? TrackId, string? Track, string Role);

    private sealed record VariantHead(
        Guid VariantId,
        Guid FamilyId,
        Guid CompetencyId,
        string Competency,
        string Name,
        int Version,
        DateOnly? LiveOn,
        bool Active,
        IReadOnlyList<string> Levels,
        IReadOnlyList<string> Tracks);

    private sealed class SnapshotBody
    {
        public VariantView? Variant { get; set; }
    }
}
