using Npgsql;

namespace SkillHorizon.JobRoles;

public sealed partial class PostgresJobRoles
{
    public async Task<LdHomeOverview> GetHomeOverviewAsync(CancellationToken cancellationToken)
    {
        await EnsureLifecycleBackfillAsync(cancellationToken).ConfigureAwait(false);
        var list = await ListAsync(null, null, null, cancellationToken).ConfigureAwait(false);
        var centre = await GetActivationCentreAsync(cancellationToken).ConfigureAwait(false);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var weekEnd = EndOfWeek(today);

        var changesRequested = 0;
        var competencyBuckets = LevelCatalog.PracticeCodes.Keys.ToDictionary(
            name => name,
            _ => (Linked: 0, Active: 0, InReview: 0, Drafts: 0),
            StringComparer.OrdinalIgnoreCase);

        foreach (var family in list.Items)
        {
            foreach (var variant in family.Variants)
            {
                if (!competencyBuckets.ContainsKey(variant.Competency))
                    continue;
                var bucket = competencyBuckets[variant.Competency];
                bucket.Linked++;
                switch (variant.Status)
                {
                    case "Active":
                        bucket.Active++;
                        break;
                    case "In review":
                        bucket.InReview++;
                        break;
                    case "Draft":
                        bucket.Drafts++;
                        break;
                }

                if (string.Equals(variant.Status, "Changes requested", StringComparison.OrdinalIgnoreCase))
                    changesRequested++;
                competencyBuckets[variant.Competency] = bucket;
            }
        }

        var scheduledThisWeekItems = centre.Scheduled
            .Where(row =>
            {
                var day = DateOnly.FromDateTime(row.GoLiveAt.UtcDateTime);
                return day >= today && day <= weekEnd;
            })
            .Select(row => new LdHomeScheduledItem(row.RoleName, row.Competency, DateOnly.FromDateTime(row.GoLiveAt.UtcDateTime)))
            .ToList();
        var scheduledThisWeek = scheduledThisWeekItems.Count;

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var reviewsOver7 = await CountReviewsOpenOver7Async(connection, cancellationToken).ConfigureAwait(false);
        var cycle = await LoadOpenCycleAsync(connection, cancellationToken).ConfigureAwait(false);
        var activity = await LoadRecentActivityAsync(connection, cancellationToken).ConfigureAwait(false);
        var leads = await LoadCompetencyLeadsAsync(connection, cancellationToken).ConfigureAwait(false);

        var competencies = LevelCatalog.PracticeCodes.Keys.Select(name =>
        {
            competencyBuckets.TryGetValue(name, out var bucket);
            leads.TryGetValue(name, out var lead);
            return new LdHomeCompetency(
                name,
                string.IsNullOrWhiteSpace(lead) ? null : lead,
                bucket.Linked,
                bucket.Active,
                bucket.InReview,
                bucket.Drafts,
                0);
        }).ToList();

        var attention = new LdHomeAttention(
            changesRequested,
            centre.Summary.ReadyCount,
            centre.Summary.BlockedCount,
            scheduledThisWeek,
            reviewsOver7,
            scheduledThisWeekItems);
        return new LdHomeOverview(attention, competencies, cycle, activity);
    }

    private static DateOnly EndOfWeek(DateOnly day)
    {
        var dow = (int)day.DayOfWeek;
        var mondayOffset = dow == 0 ? 6 : dow - 1;
        var monday = day.AddDays(-mondayOffset);
        return monday.AddDays(6);
    }

    private static async Task<int> CountReviewsOpenOver7Async(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            WITH entered AS (
                SELECT variant_version_id, MAX(changed_at) AS entered_at
                FROM job_roles.status_history
                WHERE new_status = 'in_review'
                GROUP BY variant_version_id
            )
            SELECT COUNT(*)::int
            FROM job_roles.variant_version vv
            JOIN entered e ON e.variant_version_id = vv.variant_version_id
            WHERE vv.status = 'in_review'
              AND e.entered_at < now() - interval '7 days'
            """,
            connection);
        return (int)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) ?? 0);
    }

    private static async Task<LdHomeCycle?> LoadOpenCycleAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        Guid cycleId;
        string name;
        DateOnly? endDate;
        await using (var command = new NpgsqlCommand(
            """
            SELECT cycle_id, name, end_date
            FROM job_roles.benchmark_cycle
            WHERE status = 'open'
            ORDER BY start_date DESC, created_at DESC
            LIMIT 1
            """,
            connection))
        {
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                return null;
            cycleId = reader.GetGuid(0);
            name = reader.GetString(1);
            endDate = reader.IsDBNull(2) ? null : reader.GetFieldValue<DateOnly>(2);
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var daysLeft = endDate is { } deadline ? Math.Max(0, deadline.DayNumber - today.DayNumber) : 0;
        var progress = LevelCatalog.PracticeCodes.Keys.ToDictionary(
            n => n,
            _ => (Confirmed: 0, Revised: 0, Pending: 0),
            StringComparer.OrdinalIgnoreCase);

        await using (var command = new NpgsqlCommand(
            """
            SELECT c.display_name, vv.status, vv.role_data::text,
                   (
                       SELECT prev.role_data::text
                       FROM job_roles.variant_version prev
                       WHERE prev.variant_id = vv.variant_id
                         AND prev.version_number = vv.version_number - 1
                       LIMIT 1
                   ) AS prev_data
            FROM job_roles.variant_version vv
            JOIN job_roles.role_variant v ON v.variant_id = vv.variant_id
            JOIN skill_language.competency c ON c.competency_id = v.competency_id
            WHERE vv.cycle_id = $1
            """,
            connection))
        {
            command.Parameters.AddWithValue(cycleId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var comp = reader.GetString(0);
                if (!progress.ContainsKey(comp))
                    continue;
                var bucket = progress[comp];
                var status = reader.GetString(1);
                if (status is "draft" or "in_review" or "changes_requested")
                    bucket.Pending++;
                else if (status is "approved" or "active")
                {
                    var current = reader.GetString(2);
                    var prev = reader.IsDBNull(3) ? null : reader.GetString(3);
                    if (prev is not null && string.Equals(current, prev, StringComparison.Ordinal))
                        bucket.Confirmed++;
                    else
                        bucket.Revised++;
                }

                progress[comp] = bucket;
            }
        }

        var competencies = LevelCatalog.PracticeCodes.Keys.Select(compName =>
        {
            progress.TryGetValue(compName, out var bucket);
            return new LdHomeCycleProgress(compName, bucket.Confirmed, bucket.Revised, bucket.Pending);
        }).ToList();

        var done = competencies.Sum(row => row.Confirmed + row.Revised);
        var total = competencies.Sum(row => row.Confirmed + row.Revised + row.Pending);
        return new LdHomeCycle(cycleId, name, endDate, daysLeft, done, total, competencies);
    }

    private static async Task<IReadOnlyList<LdHomeActivity>> LoadRecentActivityAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        var rows = new List<(DateTimeOffset At, string Status, string Actor, string Role, string Comp, int Version)>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT h.changed_at, h.new_status, h.changed_by, f.name, c.display_name, vv.version_number
            FROM job_roles.status_history h
            JOIN job_roles.variant_version vv ON vv.variant_version_id = h.variant_version_id
            JOIN job_roles.role_variant v ON v.variant_id = vv.variant_id
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            JOIN skill_language.competency c ON c.competency_id = v.competency_id
            WHERE h.new_status IN ('in_review', 'approved', 'active', 'changes_requested')
            ORDER BY h.changed_at DESC
            LIMIT 10
            """,
            connection))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                rows.Add((
                    reader.GetFieldValue<DateTimeOffset>(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetInt32(5)));
            }
        }

        var actors = rows.Select(row => row.Actor).Distinct(StringComparer.Ordinal).ToList();
        var names = await ResolveDisplayNamesAsync(connection, actors, cancellationToken).ConfigureAwait(false);
        return rows.Select(row =>
        {
            var who = names.TryGetValue(row.Actor, out var label) && !string.IsNullOrWhiteSpace(label) ? label : row.Actor;
            var kind = row.Status switch
            {
                "in_review" => "submitted",
                "approved" => "approved",
                "active" => "activated",
                "changes_requested" => "changes_requested",
                _ => row.Status,
            };
            var verb = row.Status switch
            {
                "in_review" => "submitted for review",
                "approved" => "approved",
                "active" => "activated",
                "changes_requested" => "requested changes on",
                _ => row.Status,
            };
            var shortComp = ShortCompetency(row.Comp);
            var text = $"{who} {verb}: {row.Role} · {shortComp} v{row.Version}";
            return new LdHomeActivity(row.At, kind, text);
        }).ToList();
    }

    private static string ShortCompetency(string name) =>
        name switch
        {
            "Data & Analytics" => "D&A",
            "Application Technology" => "AppTech",
            "Emerging Technology" => "Emerging",
            _ => name,
        };

    private static async Task<Dictionary<string, string>> ResolveDisplayNamesAsync(
        NpgsqlConnection connection,
        IReadOnlyList<string> actorIds,
        CancellationToken cancellationToken)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        if (actorIds.Count == 0)
            return map;
        await using var command = new NpgsqlCommand(
            "SELECT employee_id, display_name FROM workforce.person WHERE employee_id = ANY ($1)",
            connection);
        command.Parameters.Add(new NpgsqlParameter { Value = actorIds.ToArray() });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            map[reader.GetString(0)] = reader.GetString(1);
        return map;
    }

    private async Task<Dictionary<string, string>> LoadCompetencyLeadsAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (competency, codes) in LevelCatalog.PracticeCodes)
        {
            await using var command = new NpgsqlCommand(
                """
                SELECT COALESCE(p.display_name, ps.subject_id)
                FROM access.practice_scope ps
                LEFT JOIN workforce.person p ON p.employee_id = ps.subject_id
                WHERE ps.practice_code = ANY ($1)
                LIMIT 1
                """,
                connection);
            command.Parameters.Add(new NpgsqlParameter { Value = codes });
            var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (scalar is string lead && lead.Length > 0)
                map[competency] = lead;
        }

        return map;
    }
}