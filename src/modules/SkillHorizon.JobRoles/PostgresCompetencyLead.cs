using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace SkillHorizon.JobRoles;

public sealed class PostgresCompetencyLead(NpgsqlDataSource dataSource, IJobRoles jobRoles) : ICompetencyLead
{
    public async Task<LeadContext> GetContextAsync(string leadId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await ResolveContextAsync(connection, leadId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<LeadNavCounts> GetNavCountsAsync(string leadId, CancellationToken cancellationToken)
    {
        var ctx = await GetContextAsync(leadId, cancellationToken).ConfigureAwait(false);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var pending = await CountPendingAsync(connection, ctx, cancellationToken).ConfigureAwait(false);
        var openRequests = await CountOpenRequestsAsync(connection, ctx, cancellationToken).ConfigureAwait(false);
        return new LeadNavCounts(pending, openRequests);
    }

    public async Task<LeadHomeView> GetHomeAsync(string leadId, CancellationToken cancellationToken)
    {
        var ctx = await GetContextAsync(leadId, cancellationToken).ConfigureAwait(false);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var queue = await BuildApprovalQueueAsync(connection, ctx, null, null, null, cancellationToken).ConfigureAwait(false);
        var pendingRoles = queue.Families.SelectMany(f => f.Roles).ToList();
        var affected = queue.Families.Sum(f => f.PeopleAssigned);
        var glance = await BuildGlanceAsync(connection, ctx, cancellationToken).ConfigureAwait(false);
        var tech = await BuildTechnologyAsync(connection, ctx, null, null, null, cancellationToken).ConfigureAwait(false);
        var strong = tech.Technologies
            .Where(t => t.Coverage == "Strong")
            .Take(3)
            .Select(t => new LeadTechSnapshot(t.Name, t.VerifiedPeople, PercentAtL3Plus(t)))
            .ToList();
        var gaps = tech.Technologies
            .Where(t => t.Coverage == "Thin")
            .Take(3)
            .Select(t => new LeadTechGap(t.Name, $"{t.VerifiedPeople} verified · avg L{t.AvgLevel:0.#} vs practice targets"))
            .ToList();
        var openLd = await CountOpenRequestsAsync(connection, ctx, cancellationToken).ConfigureAwait(false);
        var lastUpdated = await ScalarTimeAsync(
            connection,
            """
            SELECT max(rr.submitted_at)
            FROM job_roles.review_request rr
            JOIN job_roles.variant_version vv ON vv.variant_version_id = rr.variant_version_id
            JOIN job_roles.role_variant v ON v.variant_id = vv.variant_id
            WHERE v.competency_id = $1 AND rr.status = 'open'
            """,
            cancellationToken,
            ctx.CompetencyId).ConfigureAwait(false);
        return new LeadHomeView(
            new LeadPendingApprovals(
                queue.Pending,
                0,
                0,
                pendingRoles.Take(3).Select(r => r.RoleTitle).ToList(),
                "L&D Team",
                affected,
                openLd,
                lastUpdated),
            glance,
            strong,
            gaps,
            openLd);
    }

    public Task<LeadApprovalQueueView> GetApprovalQueueAsync(string leadId, string? level, string? family, string? query, CancellationToken cancellationToken) =>
        WithContext(leadId, (connection, ctx) => BuildApprovalQueueAsync(connection, ctx, level, family, query, cancellationToken), cancellationToken);

    public Task<LeadRequestsView> GetRequestsAsync(string leadId, string? kind, string? status, string? query, CancellationToken cancellationToken) =>
        WithContext(leadId, (connection, ctx) => BuildRequestsAsync(connection, ctx, kind, status, query, cancellationToken), cancellationToken);

    public Task<Guid> CreateCatalogRequestAsync(string leadId, LeadCatalogRequestWrite write, CancellationToken cancellationToken) =>
        WithContext(leadId, (connection, ctx) => InsertCatalogRequestAsync(connection, ctx, leadId, write, cancellationToken), cancellationToken);

    public Task UpdateCatalogRequestStatusAsync(string leadId, Guid requestId, string status, CancellationToken cancellationToken) =>
        WithContext(leadId, async (connection, ctx) =>
        {
            await PatchCatalogRequestStatusAsync(connection, ctx, ctx.CompetencyId, requestId, status, cancellationToken).ConfigureAwait(false);
        }, cancellationToken);

    public Task<LeadRolesView> GetRolesAsync(string leadId, string? level, string? roleFilter, string? query, CancellationToken cancellationToken) =>
        WithContext(leadId, (connection, ctx) => BuildRolesAsync(connection, ctx, level, roleFilter, query, cancellationToken), cancellationToken);

    public Task<LeadPeopleView> GetPeopleAsync(string leadId, string? family, string? status, string? query, int page, int pageSize, CancellationToken cancellationToken) =>
        WithContext(leadId, (connection, ctx) => BuildPeopleAsync(connection, ctx, family, status, query, page, pageSize, cancellationToken), cancellationToken);

    public Task<LeadReadinessView> GetReadinessAsync(string leadId, string? level, string? query, CancellationToken cancellationToken) =>
        WithContext(leadId, (connection, ctx) => BuildReadinessAsync(connection, ctx, level, query, cancellationToken), cancellationToken);

    public Task<LeadTechnologyView> GetTechnologyAsync(string leadId, string? group, string? coverage, string? query, CancellationToken cancellationToken) =>
        WithContext(leadId, (connection, ctx) => BuildTechnologyAsync(connection, ctx, group, coverage, query, cancellationToken), cancellationToken);

    public Task<LeadPersonDetail> GetPersonAsync(string leadId, string employeeId, CancellationToken cancellationToken) =>
        WithContext(leadId, (connection, ctx) => BuildPersonDetailAsync(connection, ctx, leadId, employeeId, cancellationToken), cancellationToken);

    public Task<RoleFamilyDetail> GetRoleFamilyDetailAsync(string leadId, Guid familyId, string competencyName, CancellationToken cancellationToken) =>
        WithContext(leadId, (connection, ctx) => BuildFamilyDetailAsync(connection, ctx, familyId, competencyName, cancellationToken), cancellationToken);

    private async Task<T> WithContext<T>(
        string leadId,
        Func<NpgsqlConnection, LeadContext, Task<T>> action,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var ctx = await ResolveContextAsync(connection, leadId, cancellationToken).ConfigureAwait(false);
        return await action(connection, ctx).ConfigureAwait(false);
    }

    private static async Task<LeadContext> ResolveContextAsync(NpgsqlConnection connection, string leadId, CancellationToken cancellationToken)
    {
        var codes = new List<string>();
        await using (var command = new NpgsqlCommand("SELECT practice_code FROM access.practice_scope WHERE subject_id = $1", connection))
        {
            command.Parameters.AddWithValue(leadId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                codes.Add(reader.GetString(0));
        }

        if (codes.Count == 0)
            throw new InvalidOperationException("This lead has no practice scope.");

        foreach (var (competencyName, practiceCodes) in LevelCatalog.PracticeCodes)
        {
            if (practiceCodes.Any(code => codes.Contains(code, StringComparer.OrdinalIgnoreCase)))
            {
                var competencyId = await ScalarGuidAsync(
                    connection,
                    "SELECT competency_id FROM skill_language.competency WHERE lower(display_name) = lower($1)",
                    cancellationToken,
                    competencyName).ConfigureAwait(false);
                if (competencyId is null)
                    throw new InvalidOperationException("That competency is not in the catalogue.");
                return new LeadContext(competencyName, competencyId.Value, codes);
            }
        }

        throw new InvalidOperationException("No competency matches this lead's practice scope.");
    }

    private async Task<int> CountPendingAsync(NpgsqlConnection connection, LeadContext ctx, CancellationToken cancellationToken) =>
        await ScalarIntAsync(
            connection,
            """
            SELECT count(*)::int
            FROM job_roles.role_variant v
            JOIN job_roles.variant_version vv ON vv.variant_version_id = v.working_version_id
            WHERE v.competency_id = $1 AND vv.status = 'in_review'
            """,
            cancellationToken,
            ctx.CompetencyId).ConfigureAwait(false);

    private async Task<int> CountOpenRequestsAsync(NpgsqlConnection connection, LeadContext ctx, CancellationToken cancellationToken)
    {
        var roleDrafts = await ScalarIntAsync(
            connection,
            """
            SELECT count(*)::int
            FROM job_roles.role_variant v
            JOIN job_roles.variant_version vv ON vv.variant_version_id = COALESCE(v.working_version_id, (
                SELECT variant_version_id FROM job_roles.variant_version iv WHERE iv.variant_id = v.variant_id ORDER BY version_number DESC LIMIT 1))
            WHERE v.competency_id = $1 AND vv.status IN ('draft', 'changes_requested')
            """,
            cancellationToken,
            ctx.CompetencyId).ConfigureAwait(false);
        var flags = await ScalarIntAsync(
            connection,
            "SELECT count(*)::int FROM job_roles.missing_role_flag WHERE competency_id = $1 AND status = 'open'",
            cancellationToken,
            ctx.CompetencyId).ConfigureAwait(false);
        return roleDrafts + flags;
    }

    private async Task<LeadHomeGlance> BuildGlanceAsync(NpgsqlConnection connection, LeadContext ctx, CancellationToken cancellationToken)
    {
        var activeRoles = await ScalarIntAsync(
            connection,
            """
            SELECT count(*)::int FROM job_roles.role_variant
            WHERE competency_id = $1 AND (status = 'Active' OR status = 'Approved')
            """,
            cancellationToken,
            ctx.CompetencyId).ConfigureAwait(false);
        var peopleTotal = await ScalarIntAsync(
            connection,
            """
            SELECT count(DISTINCT pc.employee_id)::int
            FROM workforce.person_competency pc
            JOIN taxonomy.competency tc ON tc.competency_id = pc.competency_id
            WHERE lower(tc.display_name) = lower($1)
            """,
            cancellationToken,
            ctx.CompetencyName).ConfigureAwait(false);
        var assigned = await ScalarIntAsync(
            connection,
            """
            SELECT count(DISTINCT a.employee_id)::int
            FROM job_roles.employee_role_assignment a
            JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
            WHERE v.competency_id = $1 AND a.assignment_type = 'primary' AND a.effective_to IS NULL AND NOT a.is_provisional
            """,
            cancellationToken,
            ctx.CompetencyId).ConfigureAwait(false);
        peopleTotal = Math.Max(peopleTotal, assigned);
        var unmapped = Math.Max(0, peopleTotal - assigned);
        var readiness = assigned == 0 ? 0m : await AverageReadinessAsync(connection, ctx.CompetencyId, cancellationToken).ConfigureAwait(false);
        var openRequests = await CountOpenRequestsAsync(connection, ctx, cancellationToken).ConfigureAwait(false);
        return new LeadHomeGlance(activeRoles, assigned, peopleTotal, unmapped, readiness, openRequests);
    }

    private async Task<decimal> AverageReadinessAsync(NpgsqlConnection connection, Guid competencyId, CancellationToken cancellationToken)
    {
        var employeeIds = new List<string>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT DISTINCT a.employee_id
            FROM job_roles.employee_role_assignment a
            JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
            WHERE v.competency_id = $1 AND a.assignment_type = 'primary' AND a.effective_to IS NULL AND NOT a.is_provisional
            LIMIT 200
            """,
            connection))
        {
            command.Parameters.AddWithValue(competencyId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                employeeIds.Add(reader.GetString(0));
        }

        if (employeeIds.Count == 0)
            return 0m;
        decimal total = 0;
        var counted = 0;
        foreach (var employeeId in employeeIds)
        {
            try
            {
                var fit = await jobRoles.ReadinessAsync(employeeId, DateOnly.FromDateTime(DateTime.UtcNow), "official", employeeId, "competency_lead", cancellationToken).ConfigureAwait(false);
                total += fit.ReadinessPct;
                counted++;
            }
            catch (InvalidOperationException)
            {
                // Person not fully scorable yet.
            }
        }

        return counted == 0 ? 0m : Math.Round(total / counted, 1);
    }

    private async Task<LeadApprovalQueueView> BuildApprovalQueueAsync(
        NpgsqlConnection connection,
        LeadContext ctx,
        string? level,
        string? family,
        string? query,
        CancellationToken cancellationToken)
    {
        var families = new Dictionary<Guid, LeadApprovalFamilyBuilder>();
        var pendingRows = new List<(Guid FamilyId, string FamilyName, string Code, Guid VariantId, Guid VersionId, int VersionNumber, string LevelCode, string? Track, int Assigned, string? RoleData)>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT f.role_family_id, f.name, f.code, v.variant_id, vv.variant_version_id, vv.version_number,
                   lv.level_code, tr.name,
                   (SELECT count(*)::int FROM job_roles.employee_role_assignment a
                    WHERE a.variant_id = v.variant_id AND a.effective_to IS NULL AND NOT a.is_provisional),
                   vv.role_data::text
            FROM job_roles.role_variant v
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            JOIN job_roles.variant_version vv ON vv.variant_version_id = v.working_version_id
            LEFT JOIN LATERAL (
                SELECT lv2.role_level_id, lv2.level_code
                FROM job_roles.employee_role_assignment a
                JOIN job_roles.role_level lv2 ON lv2.role_level_id = a.role_level_id
                WHERE a.variant_id = v.variant_id AND a.effective_to IS NULL AND NOT a.is_provisional
                ORDER BY a.effective_from DESC NULLS LAST
                LIMIT 1
            ) assigned_lv ON true
            LEFT JOIN job_roles.role_level lv ON lv.role_level_id = COALESCE(
                assigned_lv.role_level_id,
                (SELECT role_level_id FROM job_roles.role_level WHERE role_family_id = f.role_family_id ORDER BY rank LIMIT 1))
            LEFT JOIN job_roles.variant_track vt ON vt.variant_id = v.variant_id AND vt.is_enabled
            LEFT JOIN job_roles.role_track tr ON tr.role_track_id = vt.track_id
            WHERE v.competency_id = $1 AND vv.status = 'in_review'
            ORDER BY f.name, f.code, v.variant_id
            """,
            connection))
        {
            command.Parameters.AddWithValue(ctx.CompetencyId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                pendingRows.Add((
                    reader.GetGuid(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetGuid(3),
                    reader.GetGuid(4),
                    reader.GetInt32(5),
                    reader.IsDBNull(6) ? "Mid" : reader.GetString(6),
                    reader.IsDBNull(7) ? null : reader.GetString(7),
                    reader.GetInt32(8),
                    reader.IsDBNull(9) ? null : reader.GetString(9)));
            }
        }

        foreach (var row in pendingRows)
        {
            if (!families.TryGetValue(row.FamilyId, out var bucket))
            {
                bucket = new LeadApprovalFamilyBuilder(row.FamilyName, row.Code);
                families[row.FamilyId] = bucket;
            }

            var roleTitle = BuildApprovalRoleTitle(row.FamilyName, row.LevelCode, row.Track);
            var needsJudgement = NeedsJudgement(row.VersionNumber, row.RoleData);
            var skills = await LoadLeadLevelSkillsAsync(connection, row.FamilyId, row.LevelCode, row.VariantId, cancellationToken).ConfigureAwait(false);
            bucket.Roles.Add(new LeadApprovalRole(
                row.VariantId,
                row.VersionId,
                roleTitle,
                row.LevelCode,
                row.Track,
                row.Assigned,
                needsJudgement,
                skills));
        }

        var familyFilter = family?.Trim() ?? "";
        var levelFilter = level?.Trim() ?? "";
        var needle = query?.Trim() ?? "";
        var built = families
            .Select(pair => pair.Value.Build(pair.Key))
            .Where(row => familyFilter.Length == 0 || row.Name.Contains(familyFilter, StringComparison.OrdinalIgnoreCase))
            .Select(row => FilterApprovalFamilyRoles(row, levelFilter, needle))
            .Where(row => row.Roles.Count > 0)
            .ToList();

        var pending = built.Sum(f => f.Roles.Count);
        return new LeadApprovalQueueView(pending, built);
    }

    private static LeadApprovalFamily FilterApprovalFamilyRoles(LeadApprovalFamily family, string levelFilter, string needle)
    {
        var roles = family.Roles.Where(role =>
            (levelFilter.Length == 0 || string.Equals(role.LevelCode, levelFilter, StringComparison.OrdinalIgnoreCase))
            && (needle.Length == 0
                || family.Name.Contains(needle, StringComparison.OrdinalIgnoreCase)
                || role.RoleTitle.Contains(needle, StringComparison.OrdinalIgnoreCase)
                || role.Skills.Any(skill => skill.Name.Contains(needle, StringComparison.OrdinalIgnoreCase))));
        var list = roles.ToList();
        var tags = list.SelectMany(r => r.Skills.Take(3).Select(s => s.Name)).Distinct(StringComparer.OrdinalIgnoreCase).Take(5).ToList();
        return family with
        {
            Roles = list,
            RoleCount = list.Count,
            PeopleAssigned = list.Sum(role => role.Assigned),
            SkillTags = tags,
        };
    }

    private static string BuildApprovalRoleTitle(string familyName, string levelCode, string? track)
    {
        var level = string.IsNullOrWhiteSpace(levelCode) ? "Mid" : levelCode.Trim();
        if (!string.IsNullOrWhiteSpace(track))
            return $"{familyName} · {track}";
        if (familyName.Contains(level, StringComparison.OrdinalIgnoreCase))
            return familyName;
        return $"{level} {familyName}";
    }

    private static bool NeedsJudgement(int versionNumber, string? roleDataJson)
    {
        if (versionNumber <= 1)
            return true;
        if (string.IsNullOrWhiteSpace(roleDataJson))
            return false;
        return roleDataJson.Contains("\"target_level\":5", StringComparison.Ordinal)
            || roleDataJson.Contains("extraSkills", StringComparison.OrdinalIgnoreCase)
            || roleDataJson.Contains("excludedSkills", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<IReadOnlyList<LeadSkillBenchmark>> LoadLeadLevelSkillsAsync(
        NpgsqlConnection connection,
        Guid familyId,
        string levelCode,
        Guid variantId,
        CancellationToken cancellationToken)
    {
        var skills = new List<LeadSkillBenchmark>();
        await using var command = new NpgsqlCommand(
            """
            SELECT s.display_name, COALESCE(vo.target_level, t.target_level, 0)
            FROM job_roles.role_skill rs
            JOIN skill_language.skill s ON s.skill_id = rs.skill_id
            JOIN job_roles.role_level lv ON lv.role_family_id = rs.role_family_id AND lv.level_code = $2
            LEFT JOIN job_roles.role_skill_target t ON t.role_skill_id = rs.role_skill_id AND t.role_level_id = lv.role_level_id
            LEFT JOIN job_roles.variant_override vo ON vo.variant_id = $3 AND vo.role_skill_id = rs.role_skill_id AND vo.role_level_id = lv.role_level_id
            WHERE rs.role_family_id = $1 AND COALESCE(vo.is_excluded, false) = false
            ORDER BY rs.sort_order
            LIMIT 6
            """,
            connection);
        command.Parameters.AddWithValue(familyId);
        command.Parameters.AddWithValue(levelCode);
        command.Parameters.AddWithValue(variantId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var level = reader.GetInt32(1);
            if (level > 0)
                skills.Add(new LeadSkillBenchmark(reader.GetString(0), level));
        }

        return skills;
    }

    private static async Task<IReadOnlyList<LeadSkillBenchmark>> LoadVariantSkillBenchmarksAsync(
        NpgsqlConnection connection,
        Guid variantId,
        CancellationToken cancellationToken)
    {
        Guid familyId = Guid.Empty;
        var levelCode = "Mid";
        await using (var command = new NpgsqlCommand(
            """
            SELECT v.role_family_id,
                   COALESCE(
                       (SELECT lv.level_code FROM job_roles.employee_role_assignment a
                        JOIN job_roles.role_level lv ON lv.role_level_id = a.role_level_id
                        WHERE a.variant_id = v.variant_id AND a.effective_to IS NULL AND NOT a.is_provisional
                        ORDER BY a.effective_from DESC NULLS LAST LIMIT 1),
                       (SELECT level_code FROM job_roles.role_level WHERE role_family_id = v.role_family_id ORDER BY rank LIMIT 1))
            FROM job_roles.role_variant v
            WHERE v.variant_id = $1
            """,
            connection))
        {
            command.Parameters.AddWithValue(variantId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                familyId = reader.GetGuid(0);
                if (!reader.IsDBNull(1))
                    levelCode = reader.GetString(1);
            }
        }

        if (familyId == Guid.Empty)
            return [];

        return await LoadLeadLevelSkillsAsync(connection, familyId, levelCode, variantId, cancellationToken).ConfigureAwait(false);
    }

    private async Task WithContext(
        string leadId,
        Func<NpgsqlConnection, LeadContext, Task> action,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var ctx = await ResolveContextAsync(connection, leadId, cancellationToken).ConfigureAwait(false);
        await action(connection, ctx).ConfigureAwait(false);
    }

    private async Task<LeadRequestsView> BuildRequestsAsync(
        NpgsqlConnection connection,
        LeadContext ctx,
        string? kind,
        string? status,
        string? query,
        CancellationToken cancellationToken)
    {
        var items = new List<LeadRequestRow>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT request_id, kind, origin, status, title, payload, updated_at
            FROM job_roles.lead_catalog_request
            WHERE competency_id = $1
            ORDER BY updated_at DESC
            LIMIT 50
            """,
            connection))
        {
            command.Parameters.AddWithValue(ctx.CompetencyId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                items.Add(MapCatalogRequest(reader));
        }

        var variantRows = new List<(Guid VariantId, string Name, string State, DateTimeOffset Updated, string Code)>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT v.variant_id, f.name, vv.status, coalesce(vv.updated_at, vv.created_at), f.code
            FROM job_roles.role_variant v
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            JOIN job_roles.variant_version vv ON vv.variant_version_id = COALESCE(v.working_version_id, (
                SELECT variant_version_id FROM job_roles.variant_version WHERE variant_id = v.variant_id ORDER BY version_number DESC LIMIT 1))
            WHERE v.competency_id = $1 AND vv.status IN ('draft', 'changes_requested', 'in_review')
            ORDER BY vv.updated_at DESC NULLS LAST
            LIMIT 30
            """,
            connection))
        {
            command.Parameters.AddWithValue(ctx.CompetencyId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                variantRows.Add((
                    reader.GetGuid(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetFieldValue<DateTimeOffset>(3),
                    reader.GetString(4)));
            }
        }

        foreach (var row in variantRows)
        {
            var display = row.State switch
            {
                "in_review" => "Ready to review",
                "changes_requested" => "With L&D",
                _ => "Draft",
            };
            var skills = display == "Ready to review"
                ? await LoadVariantSkillBenchmarksAsync(connection, row.VariantId, cancellationToken).ConfigureAwait(false)
                : null;
            items.Add(new LeadRequestRow(
                row.VariantId,
                "job_role",
                row.Name,
                "lead_draft",
                row.Code,
                display,
                row.Updated,
                row.VariantId.ToString(),
                Note: display == "Ready to review" ? "L&D drafted the role with skills and target benchmarks. Review the draft and add it to your practice, or send it back with comments." : null,
                Skills: skills));
        }

        await using (var command = new NpgsqlCommand(
            """
            SELECT flag_id, note, created_at
            FROM job_roles.missing_role_flag
            WHERE competency_id = $1 AND status = 'open'
            ORDER BY created_at DESC
            LIMIT 10
            """,
            connection))
        {
            command.Parameters.AddWithValue(ctx.CompetencyId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                items.Add(new LeadRequestRow(
                    reader.GetGuid(0),
                    "job_role",
                    reader.GetString(1).Length > 80 ? reader.GetString(1)[..80] : reader.GetString(1),
                    "lead_requested_ld",
                    ctx.CompetencyName,
                    "With L&D",
                    reader.GetFieldValue<DateTimeOffset>(2),
                    null,
                    Brief: reader.GetString(1),
                    Note: "L&D has received your request and will draft the role and its skills for your review."));
            }
        }

        var kindFilter = kind?.Trim().ToLowerInvariant() ?? "all";
        var statusFilter = status?.Trim().ToLowerInvariant() ?? "all";
        var needle = query?.Trim() ?? "";
        var filtered = items
            .Where(row => kindFilter is "all" or "" || (kindFilter.StartsWith("job") && row.Kind == "job_role") || (kindFilter.StartsWith("tech") && row.Kind == "technology"))
            .Where(row => MatchesRequestStatus(row.Status, statusFilter))
            .Where(row => needle.Length == 0 || row.Title.Contains(needle, StringComparison.OrdinalIgnoreCase) || (row.Brief?.Contains(needle, StringComparison.OrdinalIgnoreCase) ?? false))
            .OrderByDescending(row => row.UpdatedAt)
            .ToList();
        var open = filtered.Count(row => row.Status is "Draft" or "With L&D" or "Ready to review");
        return new LeadRequestsView(filtered.Count, open, filtered);
    }

    private static bool MatchesRequestStatus(string displayStatus, string filter)
    {
        if (filter is "all" or "") return true;
        if (filter == "open") return displayStatus is "With L&D" or "Ready to review";
        if (filter == "draft") return displayStatus == "Draft";
        if (filter == "completed") return displayStatus == "Added";
        return displayStatus.Replace(" ", "_", StringComparison.Ordinal).Equals(filter, StringComparison.OrdinalIgnoreCase)
               || displayStatus.Equals(filter, StringComparison.OrdinalIgnoreCase);
    }

    private static LeadRequestRow MapCatalogRequest(NpgsqlDataReader reader)
    {
        var origin = reader.GetString(2);
        var rawStatus = reader.GetString(3);
        var title = reader.GetString(4);
        var payload = reader.IsDBNull(5) ? "{}" : reader.GetFieldValue<object>(5)?.ToString() ?? "{}";
        using var doc = JsonDocument.Parse(payload);
        var root = doc.RootElement;
        string? Read(string name) => root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        IReadOnlyList<LeadSkillBenchmark>? skills = null;
        if (root.TryGetProperty("skills", out var skillsNode) && skillsNode.ValueKind == JsonValueKind.Array)
        {
            var list = new List<LeadSkillBenchmark>();
            foreach (var entry in skillsNode.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.Array || entry.GetArrayLength() < 2) continue;
                var skillName = entry[0].GetString() ?? "";
                var levelLabel = entry[1].GetString() ?? "L3";
                var level = int.TryParse(levelLabel.TrimStart('L', 'l'), out var parsed) ? parsed : 3;
                if (skillName.Length > 0) list.Add(new LeadSkillBenchmark(skillName, level));
            }
            skills = list;
        }

        var displayStatus = rawStatus switch
        {
            "with_ld" => "With L&D",
            "review" => "Ready to review",
            "added" => "Added",
            _ => "Draft",
        };
        return new LeadRequestRow(
            reader.GetGuid(0),
            reader.GetString(1),
            title,
            origin == "ld" ? "lead_requested_ld" : "lead_draft",
            Read("family") ?? Read("group") ?? "",
            displayStatus,
            reader.GetFieldValue<DateTimeOffset>(6),
            null,
            Brief: Read("brief") ?? Read("description"),
            Note: Read("note"),
            Family: Read("family"),
            Level: Read("level"),
            Track: Read("track"),
            Group: Read("group"),
            Roles: Read("roles"),
            Skills: skills);
    }

    private async Task<Guid> InsertCatalogRequestAsync(
        NpgsqlConnection connection,
        LeadContext ctx,
        string leadId,
        LeadCatalogRequestWrite write,
        CancellationToken cancellationToken)
    {
        var title = write.Title.Trim();
        if (title.Length == 0)
            throw new InvalidOperationException("A title is required.");

        var flow = write.Flow.Trim().ToLowerInvariant();
        var (kind, origin, status) = flow switch
        {
            "role-self" => ("job_role", "self", write.Draft ? "draft" : "added"),
            "role-ld" => ("job_role", "ld", "with_ld"),
            "tech-self" => ("technology", "self", "added"),
            "tech-ld" => ("technology", "ld", "with_ld"),
            _ => throw new InvalidOperationException("That request type is not recognised."),
        };

        if (flow is "role-ld" or "tech-ld" && string.IsNullOrWhiteSpace(write.Brief))
            throw new InvalidOperationException("Add a short brief for L&D.");

        var payload = JsonSerializer.Serialize(new
        {
            family = write.Family,
            level = write.Level,
            track = write.Track,
            group = write.Group,
            brief = write.Brief,
            description = write.Brief,
            note = flow switch
            {
                "role-ld" => "L&D has received your request and will draft the role and its skills for your review.",
                "tech-ld" => "L&D has received your request and will review it.",
                _ => write.Note,
            },
            roles = write.Roles,
            skills = write.Skills?.Select(skill => new[] { skill.Name, $"L{skill.TargetLevel}" }).ToList(),
        });

        var id = Guid.NewGuid();
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO job_roles.lead_catalog_request (
                request_id, competency_id, raised_by, kind, origin, status, title, payload, created_at, updated_at)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8::jsonb, now(), now())
            """,
            connection);
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue(ctx.CompetencyId);
        command.Parameters.AddWithValue(leadId);
        command.Parameters.AddWithValue(kind);
        command.Parameters.AddWithValue(origin);
        command.Parameters.AddWithValue(status);
        command.Parameters.AddWithValue(title);
        command.Parameters.AddWithValue(NpgsqlDbType.Jsonb, payload);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return id;
    }

    private static async Task PatchCatalogRequestStatusAsync(
        NpgsqlConnection connection,
        LeadContext ctx,
        Guid competencyId,
        Guid requestId,
        string status,
        CancellationToken cancellationToken)
    {
        var normalized = status.Trim().ToLowerInvariant() switch
        {
            "added" or "approve" => "added",
            "with_ld" or "send_back" => "with_ld",
            "review" => "review",
            "draft" => "draft",
            _ => throw new InvalidOperationException("That status is not recognised."),
        };
        await using var command = new NpgsqlCommand(
            """
            UPDATE job_roles.lead_catalog_request
            SET status = $3, updated_at = now()
            WHERE request_id = $1 AND competency_id = $2
            """,
            connection);
        command.Parameters.AddWithValue(requestId);
        command.Parameters.AddWithValue(competencyId);
        command.Parameters.AddWithValue(normalized);
        if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0)
            throw new InvalidOperationException("That request was not found.");
    }

    private async Task<LeadRolesView> BuildRolesAsync(
        NpgsqlConnection connection,
        LeadContext ctx,
        string? level,
        string? roleFilter,
        string? query,
        CancellationToken cancellationToken)
    {
        var families = new Dictionary<Guid, LeadRoleFamilyCardBuilder>();
        await using var command = new NpgsqlCommand(
            """
            SELECT f.role_family_id, f.name, v.variant_id, f.name || ' · ' || lv.level_code,
                   lv.level_code, tr.name,
                   (SELECT count(*)::int FROM job_roles.employee_role_assignment a
                    WHERE a.variant_id = v.variant_id AND a.effective_to IS NULL AND NOT a.is_provisional),
                   (SELECT count(*)::int FROM job_roles.role_skill rs WHERE rs.role_family_id = f.role_family_id)
            FROM job_roles.role_variant v
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            JOIN job_roles.role_level lv ON lv.role_family_id = f.role_family_id
            LEFT JOIN job_roles.variant_track vt ON vt.variant_id = v.variant_id AND vt.is_enabled
            LEFT JOIN job_roles.role_track tr ON tr.role_track_id = vt.track_id
            WHERE v.competency_id = $1 AND (v.status = 'Active' OR v.status = 'Approved')
            ORDER BY f.name, lv.rank
            """,
            connection);
        command.Parameters.AddWithValue(ctx.CompetencyId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var familyId = reader.GetGuid(0);
            if (!families.TryGetValue(familyId, out var bucket))
            {
                bucket = new LeadRoleFamilyCardBuilder(reader.GetString(1));
                families[familyId] = bucket;
            }

            var people = reader.GetInt32(6);
            bucket.Roles.Add(new LeadRoleRow(
                reader.GetGuid(2),
                reader.GetString(3),
                $"{reader.GetString(1)} · {reader.GetString(4)}" + (reader.IsDBNull(5) ? "" : $" · {reader.GetString(5)}"),
                people,
                people == 0,
                people == 0 ? null : 75m,
                reader.GetInt32(7)));
        }

        var peopleAssigned = families.Values.Sum(f => f.Roles.Sum(r => r.PeopleAssigned));
        var summary = new LeadRolesSummary(
            families.Values.Sum(f => f.Roles.Count),
            families.Count,
            peopleAssigned,
            families.Values.Sum(f => f.Roles.Count(r => r.PeopleAssigned > 0)),
            families.Values.Sum(f => f.Roles.Count(r => r.Unassigned)),
            await AverageReadinessAsync(connection, ctx.CompetencyId, cancellationToken).ConfigureAwait(false));
        var cards = families.Values.Select(b => b.Build()).ToList();
        return new LeadRolesView(summary, cards);
    }

    private async Task<LeadPeopleView> BuildPeopleAsync(
        NpgsqlConnection connection,
        LeadContext ctx,
        string? family,
        string? status,
        string? query,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var rows = new List<LeadPersonRow>();
        await using var command = new NpgsqlCommand(
            """
            SELECT p.employee_id, p.display_name,
                   COALESCE(mgr.display_name, ''),
                   f.name, lv.level_code, tr.name,
                   sp.completed_at
            FROM workforce.person_competency pc
            JOIN workforce.person p ON p.employee_id = pc.employee_id
            LEFT JOIN workforce.person_team_membership tm ON tm.employee_id = p.employee_id AND tm.to_date IS NULL
            LEFT JOIN workforce.person mgr ON mgr.employee_id = tm.manager_employee_id
            LEFT JOIN job_roles.employee_role_assignment a ON a.employee_id = p.employee_id AND a.assignment_type = 'primary' AND a.effective_to IS NULL AND NOT a.is_provisional
            LEFT JOIN job_roles.role_variant v ON v.variant_id = a.variant_id AND v.competency_id = $1
            LEFT JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            LEFT JOIN job_roles.role_level lv ON lv.role_level_id = a.role_level_id
            LEFT JOIN job_roles.role_track tr ON tr.role_track_id = a.track_id
            LEFT JOIN job_roles.skill_profile sp ON sp.employee_id = p.employee_id
            WHERE pc.competency_id = $1
            ORDER BY p.display_name
            """,
            connection);
        command.Parameters.AddWithValue(ctx.CompetencyId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var employeeId = reader.GetString(0);
            var displayName = reader.GetString(1);
            var managerLine = reader.GetString(2);
            var roleTitle = reader.IsDBNull(3) ? "Unassigned" : $"{reader.GetString(3)}";
            var roleSubtitle = reader.IsDBNull(4) ? "" : $"{reader.GetString(3)} · {reader.GetString(4)}";
            string personStatus;
            int met = 0;
            int total = 0;
            string topGap = "Not yet assessed";
            try
            {
                var fit = await jobRoles.ReadinessAsync(employeeId, DateOnly.FromDateTime(DateTime.UtcNow), "official", employeeId, "competency_lead", cancellationToken).ConfigureAwait(false);
                met = fit.AchievedPoints;
                total = fit.TargetPoints;
                topGap = fit.Gaps.Count == 0 ? "All benchmarks met" : $"{fit.Gaps[0].Name} · L{fit.Gaps[0].Current} vs L{fit.Gaps[0].Target}";
                personStatus = fit.ReadinessPct >= 100 ? "At benchmark" : fit.Gaps.Count == 1 ? "Close (1 below)" : fit.ReadinessPct >= 60 ? "Needs development" : "Needs development";
                if (total == 0)
                    personStatus = "Not assessed";
            }
            catch (InvalidOperationException)
            {
                personStatus = reader.IsDBNull(3) ? "Not assessed" : "Not assessed";
            }

            rows.Add(new LeadPersonRow(
                employeeId,
                displayName,
                managerLine,
                roleTitle,
                roleSubtitle,
                personStatus,
                met,
                total,
                topGap,
                reader.IsDBNull(6) ? null : reader.GetFieldValue<DateTimeOffset>(6),
                Initials(displayName)));
        }

        var familyFilter = family?.Trim() ?? "";
        var statusFilter = status?.Trim().ToLowerInvariant() ?? "";
        var needle = query?.Trim() ?? "";
        var filtered = rows
            .Where(row => familyFilter.Length == 0 || row.RoleSubtitle.Contains(familyFilter, StringComparison.OrdinalIgnoreCase))
            .Where(row => statusFilter.Length == 0 || row.Status.Replace(" ", "_").Contains(statusFilter, StringComparison.OrdinalIgnoreCase))
            .Where(row => needle.Length == 0 || row.DisplayName.Contains(needle, StringComparison.OrdinalIgnoreCase) || row.RoleTitle.Contains(needle, StringComparison.OrdinalIgnoreCase) || row.TopGap.Contains(needle, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var summary = new LeadPeopleSummary(
            filtered.Count,
            filtered.Count(r => r.Status == "At benchmark"),
            filtered.Count(r => r.Status.StartsWith("Close", StringComparison.Ordinal)),
            filtered.Count(r => r.Status == "Needs development"),
            filtered.Count(r => r.Status == "Not assessed"));
        var slice = filtered.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return new LeadPeopleView(summary, slice, filtered.Count, page, pageSize);
    }

    private async Task<LeadReadinessView> BuildReadinessAsync(
        NpgsqlConnection connection,
        LeadContext ctx,
        string? level,
        string? query,
        CancellationToken cancellationToken)
    {
        var people = await BuildPeopleAsync(connection, ctx, null, null, null, 1, 500, cancellationToken).ConfigureAwait(false);
        var summary = people.Summary;
        var families = people.People
            .GroupBy(row => row.RoleSubtitle.Split('·').FirstOrDefault()?.Trim() ?? "Unassigned")
            .Select(group => new LeadReadinessFamily(
                Guid.NewGuid(),
                group.Key,
                group.Select(row => row.RoleTitle).Distinct().Count(),
                group.Count(),
                group.Count(row => row.Status == "At benchmark") * 100m / Math.Max(1, group.Count()),
                group
                    .GroupBy(row => row.RoleTitle)
                    .Select(roleGroup => new LeadReadinessRole(
                        Guid.Empty,
                        roleGroup.Key,
                        roleGroup.First().RoleSubtitle,
                        roleGroup.Count(r => r.Status == "At benchmark"),
                        roleGroup.Count(r => r.Status.StartsWith("Close", StringComparison.Ordinal)),
                        roleGroup.Count(r => r.Status == "Needs development"),
                        roleGroup.Count(r => r.Status == "Not assessed"),
                        roleGroup.Count(r => r.Status == "At benchmark") * 100m / Math.Max(1, roleGroup.Count()),
                        roleGroup.Select(r => r.TopGap).FirstOrDefault(g => !g.Contains("met", StringComparison.OrdinalIgnoreCase)) ?? "—"))
                    .ToList()))
            .ToList();
        var levelFilter = level?.Trim() ?? "";
        var needle = query?.Trim() ?? "";
        if (levelFilter.Length > 0)
            families = families.Select(f => f with { Roles = f.Roles.Where(r => r.Subtitle.Contains(levelFilter, StringComparison.OrdinalIgnoreCase)).ToList() }).Where(f => f.Roles.Count > 0).ToList();
        if (needle.Length > 0)
            families = families.Where(f => f.Name.Contains(needle, StringComparison.OrdinalIgnoreCase)).ToList();
        return new LeadReadinessView(summary, families);
    }

    private async Task<LeadTechnologyView> BuildTechnologyAsync(
        NpgsqlConnection connection,
        LeadContext ctx,
        string? group,
        string? coverage,
        string? query,
        CancellationToken cancellationToken)
    {
        var rows = new List<LeadTechnologyRow>();
        await using var command = new NpgsqlCommand(
            """
            SELECT s.skill_id, s.display_name, g.display_name,
                   count(DISTINCT es.employee_id)::int,
                   count(DISTINCT es.employee_id) FILTER (WHERE COALESCE(es.manager_level, es.self_level) <= 2)::int,
                   count(DISTINCT es.employee_id) FILTER (WHERE COALESCE(es.manager_level, es.self_level) = 3)::int,
                   count(DISTINCT es.employee_id) FILTER (WHERE COALESCE(es.manager_level, es.self_level) >= 4)::int,
                   COALESCE(avg(COALESCE(es.manager_level, es.self_level)), 0),
                   count(DISTINCT v.variant_id)::int
            FROM skill_language.skill s
            JOIN skill_language.skill_group g ON g.group_id = s.group_id
            JOIN skill_language.skill_competency sc ON sc.skill_id = s.skill_id AND sc.competency_id = $1
            LEFT JOIN job_roles.employee_skill es ON es.skill_id = s.skill_id
            LEFT JOIN job_roles.role_skill rs ON rs.skill_id = s.skill_id
            LEFT JOIN job_roles.role_variant v ON v.role_family_id = rs.role_family_id AND v.competency_id = $1
            GROUP BY s.skill_id, s.display_name, g.display_name
            HAVING count(DISTINCT es.employee_id) > 0 OR count(DISTINCT v.variant_id) > 0
            ORDER BY s.display_name
            """,
            connection);
        command.Parameters.AddWithValue(ctx.CompetencyId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var verified = reader.GetInt32(3);
            var l3Plus = reader.GetInt32(5) + reader.GetInt32(6);
            var percentL3 = verified == 0 ? 0m : l3Plus * 100m / verified;
            var label = percentL3 >= 75 ? "Strong" : percentL3 >= 40 ? "Growing" : "Thin";
            rows.Add(new LeadTechnologyRow(
                reader.GetGuid(0),
                reader.GetString(1),
                reader.GetString(2),
                verified,
                reader.GetInt32(4),
                reader.GetInt32(5),
                reader.GetInt32(6),
                Math.Round(reader.GetDecimal(7), 1),
                reader.GetInt32(8),
                label));
        }

        var groupFilter = group?.Trim() ?? "";
        var coverageFilter = coverage?.Trim() ?? "";
        var needle = query?.Trim() ?? "";
        var filtered = rows
            .Where(row => groupFilter.Length == 0 || row.Group.Contains(groupFilter, StringComparison.OrdinalIgnoreCase))
            .Where(row => coverageFilter.Length == 0 || row.Coverage.Equals(coverageFilter, StringComparison.OrdinalIgnoreCase))
            .Where(row => needle.Length == 0 || row.Name.Contains(needle, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var summary = new LeadTechnologySummary(
            filtered.Count,
            filtered.Select(r => r.Group).Distinct().Count(),
            filtered.Count(r => r.Coverage == "Strong"),
            filtered.Count(r => r.Coverage == "Growing"),
            filtered.Count(r => r.Coverage == "Thin"));
        return new LeadTechnologyView(summary, filtered);
    }

    private async Task<LeadPersonDetail> BuildPersonDetailAsync(
        NpgsqlConnection connection,
        LeadContext ctx,
        string leadId,
        string employeeId,
        CancellationToken cancellationToken)
    {
        var page = await BuildPeopleAsync(connection, ctx, null, null, employeeId, 1, 5, cancellationToken).ConfigureAwait(false);
        var summary = page.People.FirstOrDefault(row => row.EmployeeId == employeeId)
            ?? throw new InvalidOperationException("That person is not in your competency.");
        var skills = new List<LeadPersonSkill>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT s.public_code, s.display_name, COALESCE(es.manager_level, es.self_level), es.status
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
                skills.Add(new LeadPersonSkill(reader.GetString(0), reader.GetString(1), reader.GetInt16(2), null, reader.GetString(3)));
        }

        var history = new List<LeadAssignmentHistory>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT f.name, lv.level_code, tr.name, a.effective_from, a.effective_to, a.assignment_type
            FROM job_roles.employee_role_assignment a
            JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            JOIN job_roles.role_level lv ON lv.role_level_id = a.role_level_id
            LEFT JOIN job_roles.role_track tr ON tr.role_track_id = a.track_id
            WHERE a.employee_id = $1
            ORDER BY a.effective_from DESC
            LIMIT 8
            """,
            connection))
        {
            command.Parameters.AddWithValue(employeeId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                history.Add(new LeadAssignmentHistory(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.IsDBNull(2) ? null : reader.GetString(2),
                    reader.GetFieldValue<DateOnly>(3),
                    reader.IsDBNull(4) ? null : reader.GetFieldValue<DateOnly>(4),
                    reader.GetString(5)));
        }

        return new LeadPersonDetail(summary, skills, history);
    }

    private async Task<RoleFamilyDetail> BuildFamilyDetailAsync(
        NpgsqlConnection connection,
        LeadContext ctx,
        Guid familyId,
        string competencyName,
        CancellationToken cancellationToken)
    {
        var levels = new List<LeadRoleDetailLevel>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT lv.level_code, lv.rank
            FROM job_roles.role_level lv
            WHERE lv.role_family_id = $1
            ORDER BY lv.rank
            """,
            connection))
        {
            command.Parameters.AddWithValue(familyId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var skills = await LoadLeadLevelSkillsAsync(connection, familyId, reader.GetString(0), Guid.Empty, cancellationToken).ConfigureAwait(false);
                levels.Add(new LeadRoleDetailLevel(reader.GetString(0), reader.GetInt32(1), skills));
            }
        }

        var name = await ScalarTextAsync(connection, "SELECT name FROM job_roles.role_family WHERE role_family_id = $1", cancellationToken, familyId).ConfigureAwait(false) ?? "Role";
        return new RoleFamilyDetail(familyId, name, competencyName, levels, levels.FirstOrDefault()?.Skills ?? []);
    }

    private static decimal PercentAtL3Plus(LeadTechnologyRow row)
    {
        if (row.VerifiedPeople == 0)
            return 0;
        return Math.Round((row.Level3 + row.Level45) * 100m / row.VerifiedPeople, 0);
    }

    private static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 0 ? "?" : string.Concat(parts.Take(2).Select(part => char.ToUpperInvariant(part[0])));
    }

    private static async Task<int> ScalarIntAsync(NpgsqlConnection connection, string sql, CancellationToken cancellationToken, params object[] args)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        for (var i = 0; i < args.Length; i++)
            command.Parameters.AddWithValue(args[i]);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is int number ? number : Convert.ToInt32(value);
    }

    private static async Task<Guid?> ScalarGuidAsync(NpgsqlConnection connection, string sql, CancellationToken cancellationToken, params object[] args)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        for (var i = 0; i < args.Length; i++)
            command.Parameters.AddWithValue(args[i]);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is Guid guid ? guid : value is null or DBNull ? null : Guid.Parse(value.ToString()!);
    }

    private static async Task<string?> ScalarTextAsync(NpgsqlConnection connection, string sql, CancellationToken cancellationToken, params object[] args)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        for (var i = 0; i < args.Length; i++)
            command.Parameters.AddWithValue(args[i]);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value?.ToString();
    }

    private static async Task<DateTimeOffset?> ScalarTimeAsync(NpgsqlConnection connection, string sql, CancellationToken cancellationToken, params object[] args)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        for (var i = 0; i < args.Length; i++)
            command.Parameters.AddWithValue(args[i]);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is DateTimeOffset time ? time : value is null or DBNull ? null : DateTimeOffset.Parse(value.ToString()!);
    }

    private sealed class LeadApprovalFamilyBuilder(string name, string code)
    {
        public string Name { get; } = name;
        public string Code { get; } = code;
        public List<LeadApprovalRole> Roles { get; } = [];

        public LeadApprovalFamily Build(Guid id) => new(
            id,
            Name,
            Code,
            Roles.Count,
            Roles.Sum(role => role.Assigned),
            Roles.SelectMany(r => r.Skills.Take(3).Select(s => s.Name)).Distinct(StringComparer.OrdinalIgnoreCase).Take(5).ToList(),
            Roles);
    }

    private sealed class LeadRoleFamilyCardBuilder(string name)
    {
        public string Name { get; } = name;
        public List<LeadRoleRow> Roles { get; } = [];

        public LeadRoleFamilyCard Build() => new(
            Guid.NewGuid(),
            Name,
            Roles.Count,
            Roles.Sum(r => r.PeopleAssigned),
            0,
            Roles.Where(r => r.ReadinessPercent is not null).DefaultIfEmpty().Average(r => r?.ReadinessPercent ?? 0),
            false,
            Roles);
    }
}