using System.Text.Json;
using Npgsql;
using SkillHorizon.SkillAssessment;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLearningPathScreenView(
    NpgsqlDataSource dataSource,
    ILearningPathGapReader gapReader,
    ILearningPathGenerator pathGenerator,
    IWeeklyPlanReader weeklyPlans,
    IRoleSkillTargets roleSkillTargets) : ILearningPathScreenView
{
    public async Task<LearningPathScreen> LoadAsync(string employeeId, CancellationToken cancellationToken)
    {
        var snapshot = await gapReader.ReadForEmployeeAsync(employeeId, cancellationToken).ConfigureAwait(false);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var displayName = await LoadDisplayNameAsync(connection, employeeId, cancellationToken).ConfigureAwait(false);
        string? roleTitle = null;
        try
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var assignment = await roleSkillTargets.ListForEmployeeAsync(employeeId, today, "primary", cancellationToken)
                .ConfigureAwait(false);
            roleTitle = $"{assignment.RoleName} ({assignment.LevelCode})";
        }
        catch (SkillAssessmentException)
        {
            // Optional in tests.
        }

        var rolePathId = await FindActivePathIdAsync(connection, employeeId, "role", cancellationToken).ConfigureAwait(false);
        if (rolePathId is Guid roleId)
        {
            var roleStepCount = await CountStepsAsync(connection, roleId, cancellationToken).ConfigureAwait(false);
            if (roleStepCount == 0 && snapshot.Gaps.Count > 0)
            {
                await pathGenerator.GenerateRolePathAsync(employeeId, cancellationToken).ConfigureAwait(false);
            }
        }
        else if (snapshot.Gaps.Count > 0)
        {
            var generated = await pathGenerator.GenerateRolePathAsync(employeeId, cancellationToken).ConfigureAwait(false);
            rolePathId = generated.LearningPathId == Guid.Empty ? null : generated.LearningPathId;
        }

        rolePathId = rolePathId
            ?? await FindActivePathIdAsync(connection, employeeId, "role", cancellationToken).ConfigureAwait(false);

        var ownPathId = await FindActivePathIdAsync(connection, employeeId, "own_choice", cancellationToken).ConfigureAwait(false);

        var progressBySkill = await LoadProgressBySkillAsync(connection, employeeId, cancellationToken).ConfigureAwait(false);

        var roleGroups = rolePathId is Guid rp
            ? await BuildGroupsAsync(connection, employeeId, rp, "role", "Core", progressBySkill, cancellationToken)
                .ConfigureAwait(false)
            : [];
        var otherGroups = ownPathId is Guid op
            ? await BuildGroupsAsync(connection, employeeId, op, "added", "Other", progressBySkill, cancellationToken)
                .ConfigureAwait(false)
            : [];

        var completed = await LoadCompletedStepsAsync(connection, employeeId, rolePathId, ownPathId, cancellationToken)
            .ConfigureAwait(false);

        var openSteps = roleGroups.SelectMany(g => g.Steps).Concat(otherGroups.SelectMany(g => g.Steps))
            .Where(s => !string.Equals(s.Status, "passed", StringComparison.Ordinal))
            .ToList();
        var totalMinutes = openSteps.Sum(s => s.RemainingMinutes);
        var readingHours = Math.Round(totalMinutes / 60m * 2, MidpointRounding.AwayFromZero) / 2;

        var notTested = snapshot.AssessmentPrompts
            .Where(p => p.IsCore)
            .Select(p => new LearningPathNotTestedSkill(p.SkillCode, p.Name))
            .ToList();

        LearningPathWeeklyPlanCard? weekly = null;
        if (rolePathId is Guid planPath)
        {
            var week = StartOfWeekUtc(DateOnly.FromDateTime(DateTime.UtcNow));
            var plan = await weeklyPlans.GetForWeekAsync(employeeId, planPath, week, cancellationToken).ConfigureAwait(false);
            if (plan is not null && plan.ExpectedFinishDate is DateOnly finish)
                weekly = new LearningPathWeeklyPlanCard(plan.HoursPerWeek, finish);
        }

        return new LearningPathScreen(
            displayName,
            roleTitle,
            openSteps.Count,
            readingHours,
            rolePathId,
            weekly,
            roleGroups,
            otherGroups,
            notTested,
            completed);
    }

    private static async Task<IReadOnlyList<LearningPathSkillGroup>> BuildGroupsAsync(
        NpgsqlConnection connection,
        string employeeId,
        Guid pathId,
        string source,
        string tagLabel,
        IReadOnlyDictionary<string, (int Verified, int Target)> progressBySkill,
        CancellationToken cancellationToken)
    {
        var steps = await LoadOpenPathStepsAsync(connection, employeeId, pathId, cancellationToken).ConfigureAwait(false);
        if (steps.Count == 0)
            return [];

        var skillOrder = new List<string>();
        var stepsBySkill = new Dictionary<string, List<StepRow>>(StringComparer.Ordinal);
        foreach (var row in steps)
        {
            if (!stepsBySkill.TryGetValue(row.SkillCode, out var list))
            {
                list = [];
                stepsBySkill[row.SkillCode] = list;
                skillOrder.Add(row.SkillCode);
            }

            list.Add(row);
        }

        var skillNames = await LoadSkillNamesAsync(connection, skillOrder, cancellationToken).ConfigureAwait(false);
        var focusNames = await LoadSubTopicNamesAsync(
            connection,
            steps.SelectMany(s => s.FocusSubTopicIds).Distinct(StringComparer.Ordinal).ToList(),
            cancellationToken).ConfigureAwait(false);

        var groups = new List<LearningPathSkillGroup>();
        var orderNum = 1;
        foreach (var skillCode in skillOrder)
        {
            var skillSteps = stepsBySkill[skillCode];
            var verified = 0;
            var target = 0;
            if (progressBySkill.TryGetValue(skillCode, out var progress))
            {
                verified = progress.Verified;
                target = progress.Target;
            }

            var cards = new List<LearningPathStepCard>();
            foreach (var step in skillSteps.OrderBy(s => s.StepOrder))
            {
                var (percent, remaining, _) = await ComputeLessonMetricsAsync(
                    connection,
                    employeeId,
                    step,
                    cancellationToken).ConfigureAwait(false);
                var uiStatus = MapUiStatus(step.Status);
                var cooldown = step.RetestCooldownUntil ?? step.SkillCooldownUntil;
                var focus = step.FocusSubTopicIds
                    .Where(focusNames.ContainsKey)
                    .Select(id => focusNames[id])
                    .ToList();

                cards.Add(new LearningPathStepCard(
                    step.StepId,
                    step.FromLevel,
                    step.ToLevel,
                    uiStatus,
                    percent,
                    remaining,
                    cooldown,
                    focus));
            }

            groups.Add(new LearningPathSkillGroup(
                skillCode,
                skillNames.GetValueOrDefault(skillCode, skillCode),
                source,
                tagLabel,
                verified,
                target,
                orderNum,
                cards));
            orderNum++;
        }

        return groups;
    }

    private static string MapUiStatus(string dbStatus) =>
        dbStatus switch
        {
            "retake_waiting_cooldown" => "retake_waiting",
            "retake_requested" => "ready_for_retake",
            _ => dbStatus,
        };

    private static async Task<(int Percent, int RemainingMinutes, int TotalMinutes)> ComputeLessonMetricsAsync(
        NpgsqlConnection connection,
        string employeeId,
        StepRow step,
        CancellationToken cancellationToken)
    {
        const int defaultMinutesPerStep = 60;
        if (step.LessonId is null)
            return (0, defaultMinutesPerStep, defaultMinutesPerStep);

        var (subTopicIds, estimatedMinutes) = await LoadLessonShapeAsync(connection, step.LessonId.Value, cancellationToken)
            .ConfigureAwait(false);
        var navigableIds = LessonNavigation.BuildNavigableSectionIds(subTopicIds);
        var totalMinutes = estimatedMinutes > 0 ? estimatedMinutes : Math.Max(20, subTopicIds.Count * 10);
        if (navigableIds.Count == 0)
            return (0, totalMinutes, totalMinutes);

        await using var command = new NpgsqlCommand(
            """
            SELECT sections_done, status
            FROM skill_bank.lesson_progress
            WHERE employee_id = $1 AND learning_path_step_id = $2
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(step.StepId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return (0, totalMinutes, totalMinutes);

        var sectionsDone = reader.GetFieldValue<string[]>(0);
        if (string.Equals(reader.GetString(1), "completed", StringComparison.Ordinal))
            return (100, 0, totalMinutes);

        var percent = LessonNavigation.PercentRead(sectionsDone, navigableIds);
        percent = Math.Clamp(percent, 0, 100);
        var remaining = (int)Math.Round(totalMinutes * (100 - percent) / 100m, MidpointRounding.AwayFromZero);
        return (percent, remaining, totalMinutes);
    }

    private static async Task<(List<string> SubTopicIds, int EstimatedMinutes)> LoadLessonShapeAsync(
        NpgsqlConnection connection,
        Guid lessonId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("SELECT content FROM skill_bank.lesson WHERE id = $1", connection);
        command.Parameters.AddWithValue(lessonId);
        var json = (string)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var estimated = root.TryGetProperty("estimated_minutes", out var em) && em.TryGetInt32(out var mins) ? mins : 0;
        var ids = new List<string>();
        if (root.TryGetProperty("sub_topics", out var sections))
        {
            foreach (var section in sections.EnumerateArray())
            {
                if (section.TryGetProperty("sub_topic_id", out var idProp))
                {
                    var id = idProp.GetString();
                    if (!string.IsNullOrWhiteSpace(id))
                        ids.Add(id);
                }
            }
        }

        return (ids, estimated);
    }

    private static async Task<List<StepRow>> LoadOpenPathStepsAsync(
        NpgsqlConnection connection,
        string employeeId,
        Guid pathId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT s.id, s.skill_id, s.from_level, s.to_level, s.step_order, s.status,
                   s.focus_sub_topic_ids, s.lesson_id, s.retake_cooldown_until, p.cooldown_until
            FROM skill_bank.learning_path_step s
            LEFT JOIN skill_bank.employee_skill_progress p
              ON p.employee_id = $2 AND p.skill_id = s.skill_id
            WHERE s.learning_path_id = $1 AND s.status <> 'passed'
            ORDER BY s.step_order, s.id
            """,
            connection);
        command.Parameters.AddWithValue(pathId);
        command.Parameters.AddWithValue(employeeId);
        return await ReadStepRowsAsync(command, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<List<StepRow>> ReadStepRowsAsync(NpgsqlCommand command, CancellationToken cancellationToken)
    {
        var list = new List<StepRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            list.Add(new StepRow(
                reader.GetGuid(0),
                reader.GetString(1),
                reader.GetInt16(2),
                reader.GetInt16(3),
                reader.GetInt32(4),
                reader.GetString(5),
                reader.GetFieldValue<string[]>(6),
                reader.IsDBNull(7) ? null : reader.GetGuid(7),
                reader.IsDBNull(8) ? null : reader.GetFieldValue<DateTimeOffset>(8),
                reader.IsDBNull(9) ? null : reader.GetFieldValue<DateTimeOffset>(9)));
        }

        return list;
    }

    private static async Task<IReadOnlyList<LearningPathCompletedStep>> LoadCompletedStepsAsync(
        NpgsqlConnection connection,
        string employeeId,
        Guid? rolePathId,
        Guid? ownPathId,
        CancellationToken cancellationToken)
    {
        var pathIds = new List<Guid>();
        if (rolePathId is Guid r) pathIds.Add(r);
        if (ownPathId is Guid o) pathIds.Add(o);
        if (pathIds.Count == 0)
            return [];

        await using var command = new NpgsqlCommand(
            """
            SELECT s.id, s.skill_id, sk.display_name, s.from_level, s.to_level,
                   COALESCE(lp.completed_at::date, e.created_at::date)
            FROM skill_bank.learning_path_step s
            JOIN skill_language.skill sk ON sk.public_code = s.skill_id
            LEFT JOIN skill_bank.lesson_progress lp
              ON lp.learning_path_step_id = s.id AND lp.employee_id = $2
            LEFT JOIN LATERAL (
              SELECT created_at FROM skill_bank.learning_path_event
              WHERE learning_path_step_id = s.id AND event_type = 'retake_passed'
              ORDER BY created_at DESC LIMIT 1
            ) e ON true
            WHERE s.learning_path_id = ANY($1) AND s.status = 'passed'
            ORDER BY COALESCE(lp.completed_at, e.created_at) DESC NULLS LAST, s.step_order
            """,
            connection);
        command.Parameters.AddWithValue(pathIds.ToArray());
        command.Parameters.AddWithValue(employeeId);
        var list = new List<LearningPathCompletedStep>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            list.Add(new LearningPathCompletedStep(
                reader.GetGuid(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt16(3),
                reader.GetInt16(4),
                reader.IsDBNull(5) ? null : reader.GetFieldValue<DateOnly>(5)));
        }

        return list;
    }

    private static async Task<Dictionary<string, (int Verified, int Target)>> LoadProgressBySkillAsync(
        NpgsqlConnection connection,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT skill_id, verified_level, target_level
            FROM skill_bank.employee_skill_progress
            WHERE employee_id = $1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        var map = new Dictionary<string, (int, int)>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            map[reader.GetString(0)] = (reader.GetInt16(1), reader.GetInt16(2));
        }

        return map;
    }

    private static async Task<Dictionary<string, string>> LoadSkillNamesAsync(
        NpgsqlConnection connection,
        IReadOnlyList<string> codes,
        CancellationToken cancellationToken)
    {
        if (codes.Count == 0)
            return new Dictionary<string, string>(StringComparer.Ordinal);
        await using var command = new NpgsqlCommand(
            "SELECT public_code, display_name FROM skill_language.skill WHERE public_code = ANY($1)",
            connection);
        command.Parameters.AddWithValue(codes.ToArray());
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            map[reader.GetString(0)] = reader.GetString(1);
        return map;
    }

    private static async Task<Dictionary<string, string>> LoadSubTopicNamesAsync(
        NpgsqlConnection connection,
        IReadOnlyList<string> ids,
        CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
            return new Dictionary<string, string>(StringComparer.Ordinal);
        await using var command = new NpgsqlCommand(
            "SELECT id, name FROM skill_bank.sub_topic WHERE id = ANY($1)",
            connection);
        command.Parameters.AddWithValue(ids.ToArray());
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            map[reader.GetString(0)] = reader.GetString(1);
        return map;
    }

    private static async Task<string> LoadDisplayNameAsync(
        NpgsqlConnection connection,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT display_name FROM workforce.person WHERE employee_id = $1",
            connection);
        command.Parameters.AddWithValue(employeeId);
        var name = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return name is string s && s.Length > 0 ? s : employeeId;
    }

    private static async Task<Guid?> FindActivePathIdAsync(
        NpgsqlConnection connection,
        string employeeId,
        string kind,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT id FROM skill_bank.learning_path
            WHERE employee_id = $1 AND kind = $2 AND status = 'active'
            ORDER BY started_at DESC
            LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(kind);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is Guid id ? id : null;
    }

    private static async Task<int> CountStepsAsync(
        NpgsqlConnection connection,
        Guid pathId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT count(*)::int FROM skill_bank.learning_path_step WHERE learning_path_id = $1",
            connection);
        command.Parameters.AddWithValue(pathId);
        return (int)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
    }

    private static DateOnly StartOfWeekUtc(DateOnly today)
    {
        var day = today.DayOfWeek switch
        {
            DayOfWeek.Sunday => 0,
            DayOfWeek.Monday => 1,
            DayOfWeek.Tuesday => 2,
            DayOfWeek.Wednesday => 3,
            DayOfWeek.Thursday => 4,
            DayOfWeek.Friday => 5,
            _ => 6,
        };
        return today.AddDays(-day);
    }

    private sealed record StepRow(
        Guid StepId,
        string SkillCode,
        int FromLevel,
        int ToLevel,
        int StepOrder,
        string Status,
        string[] FocusSubTopicIds,
        Guid? LessonId,
        DateTimeOffset? RetestCooldownUntil,
        DateTimeOffset? SkillCooldownUntil);
}