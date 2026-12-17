using System.Text.Json;
using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLearningPathStepDetailView(
    NpgsqlDataSource dataSource,
    ILessonGenerator lessonGenerator,
    ILessonProgress lessonProgress,
    ILearningPathPracticeReader practiceReader) : ILearningPathStepDetailView
{
    private const string IntroSectionId = "intro";
    private const string RecapSectionId = "recap";

    public async Task<LearningPathStepDetailScreen> LoadAsync(
        string employeeId,
        Guid stepId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var step = await LoadStepAsync(connection, employeeId, stepId, cancellationToken).ConfigureAwait(false);
        if (step is null)
            throw new InvalidOperationException("Learning path step was not found.");

        var skillName = await LoadSkillNameAsync(connection, step.SkillCode, cancellationToken).ConfigureAwait(false);
        var tagLabel = string.Equals(step.PathKind, "own_choice", StringComparison.Ordinal) ? "Other" : "Core";

        var verified = 0;
        var target = 0;
        DateTimeOffset? skillCooldown = null;
        await using (var progressCmd = new NpgsqlCommand(
            """
            SELECT verified_level, target_level, cooldown_until
            FROM skill_bank.employee_skill_progress
            WHERE employee_id = $1 AND skill_id = $2
            """,
            connection))
        {
            progressCmd.Parameters.AddWithValue(employeeId);
            progressCmd.Parameters.AddWithValue(step.SkillCode);
            await using var reader = await progressCmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                verified = reader.GetInt16(0);
                target = reader.GetInt16(1);
                skillCooldown = reader.IsDBNull(2) ? null : reader.GetFieldValue<DateTimeOffset>(2);
            }
        }

        var uiStatus = MapUiStatus(step.Status, step.RetestCooldownUntil, skillCooldown);
        var passedOn = uiStatus == "passed"
            ? await LoadPassedOnAsync(connection, employeeId, stepId, cancellationToken).ConfigureAwait(false)
            : null;

        Guid? lessonId = step.LessonId;
        var preparing = false;
        if (lessonId is null && uiStatus != "passed")
        {
            preparing = true;
            using var generated = await lessonGenerator
                .GenerateDraftAsync(step.SkillCode, (short)step.ToLevel, step.FocusSubTopicIds, cancellationToken)
                .ConfigureAwait(false);
            await AttachLessonAsync(connection, stepId, generated.LessonId, cancellationToken).ConfigureAwait(false);
            lessonId = generated.LessonId;
            preparing = false;
        }

        LearningPathStepLessonCard? lessonCard = null;
        if (lessonId is Guid lid)
        {
            lessonCard = await BuildLessonCardAsync(
                employeeId,
                stepId,
                lid,
                step.FocusSubTopicIds,
                skillName,
                step.ToLevel,
                cancellationToken).ConfigureAwait(false);
        }

        LearningPathStepRetakeCard? retake = uiStatus == "passed"
            ? null
            : await BuildRetakeCardAsync(
                connection,
                step.SkillCode,
                step.ToLevel,
                uiStatus,
                step.RetestCooldownUntil,
                skillCooldown,
                cancellationToken).ConfigureAwait(false);

        LearningPathStepPracticeCard? practice = null;
        if (lessonId is Guid practiceLessonId)
        {
            var items = await practiceReader.ListForLessonAsync(practiceLessonId, cancellationToken).ConfigureAwait(false);
            if (items.Count > 0)
                practice = new LearningPathStepPracticeCard(items.Count, 0);
        }

        var markedDone = string.Equals(step.Status, "done_by_employee", StringComparison.Ordinal)
            || string.Equals(step.Status, "retake_waiting_cooldown", StringComparison.Ordinal)
            || string.Equals(step.Status, "retake_requested", StringComparison.Ordinal);

        return new LearningPathStepDetailScreen(
            stepId,
            step.SkillCode,
            skillName,
            tagLabel,
            step.FromLevel,
            step.ToLevel,
            verified,
            target,
            uiStatus,
            passedOn,
            preparing,
            lessonCard,
            step.FocusSubTopicIds,
            retake,
            practice,
            markedDone);
    }

    private static string MapUiStatus(
        string dbStatus,
        DateTimeOffset? stepCooldown,
        DateTimeOffset? skillCooldown)
    {
        var now = DateTimeOffset.UtcNow;
        var cooldown = stepCooldown ?? skillCooldown;
        var cooled = cooldown is null || cooldown <= now;

        return dbStatus switch
        {
            "retake_waiting_cooldown" => "retake_waiting",
            "retake_requested" => cooled ? "ready_for_retake" : "retake_waiting",
            "done_by_employee" => cooled ? "ready_for_retake" : "retake_waiting",
            _ => dbStatus,
        };
    }

    private async Task<LearningPathStepLessonCard?> BuildLessonCardAsync(
        string employeeId,
        Guid stepId,
        Guid lessonId,
        IReadOnlyList<string> focusIds,
        string skillName,
        int level,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            "SELECT content, intro_text FROM skill_bank.lesson WHERE id = $1",
            connection);
        command.Parameters.AddWithValue(lessonId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;

        using var doc = JsonDocument.Parse(reader.GetString(0));
        var root = doc.RootElement;
        var estimated = root.TryGetProperty("estimated_minutes", out var em) && em.TryGetInt32(out var mins)
            ? mins
            : 0;

        var focusSet = focusIds.ToHashSet(StringComparer.Ordinal);
        var topics = new List<(string Id, string Title, int Sort)>();
        if (root.TryGetProperty("sub_topics", out var subTopics))
        {
            var order = 0;
            foreach (var section in subTopics.EnumerateArray())
            {
                var id = section.GetProperty("sub_topic_id").GetString() ?? "";
                var sectionTitle = section.TryGetProperty("title", out var titleProp)
                    ? titleProp.GetString() ?? id
                    : id;
                topics.Add((id, sectionTitle, order++));
            }
        }

        var ordered = OrderSections(topics, focusSet);
        var subTopicIds = topics.Select(t => t.Id).ToList();

        var progress = await lessonProgress.GetForStepAsync(employeeId, stepId, cancellationToken).ConfigureAwait(false);
        var sectionsDone = progress?.SectionsDone ?? [];
        var doneSet = sectionsDone.ToHashSet(StringComparer.Ordinal);

        var percent = 0;
        if (subTopicIds.Count > 0)
        {
            var doneCount = subTopicIds.Count(id => doneSet.Contains(id));
            percent = (int)Math.Round(doneCount * 100m / subTopicIds.Count, MidpointRounding.AwayFromZero);
            if (string.Equals(progress?.Status, "completed", StringComparison.Ordinal))
                percent = 100;
        }

        var hasProgress = sectionsDone.Count > 0;
        var resumeTopic = hasProgress ? subTopicIds.FirstOrDefault(id => !doneSet.Contains(id)) : null;
        var resumeSection = resumeTopic ?? IntroSectionId;

        var sectionRows = new List<LearningPathLessonSectionRow>();
        foreach (var row in ordered)
        {
            var state = "unread";
            if (row.Kind == "topic" && doneSet.Contains(row.SectionId))
                state = "read";
            else if (hasProgress && row.SectionId == resumeTopic && resumeTopic is not null)
                state = "partial";

            sectionRows.Add(new LearningPathLessonSectionRow(
                row.SectionId,
                row.Title,
                row.Kind,
                state,
                row.Kind == "topic" && focusSet.Contains(row.SectionId)));
        }

        var title = root.TryGetProperty("title", out var titleRoot) && titleRoot.ValueKind == JsonValueKind.String
            ? titleRoot.GetString()!
            : $"Lesson: {skillName} L{level}";
        if (estimated <= 0)
            estimated = Math.Max(20, subTopicIds.Count * 10);

        return new LearningPathStepLessonCard(
            lessonId,
            title,
            estimated,
            Math.Clamp(percent, 0, 100),
            resumeSection,
            sectionRows);
    }

    private static List<(string SectionId, string Title, string Kind)> OrderSections(
        List<(string Id, string Title, int Sort)> topics,
        HashSet<string> focusSet)
    {
        var focus = topics.Where(t => focusSet.Contains(t.Id)).OrderBy(t => t.Sort).ToList();
        var rest = topics.Where(t => !focusSet.Contains(t.Id)).OrderBy(t => t.Sort).ToList();
        var list = new List<(string, string, string)>
        {
            (IntroSectionId, "Introduction", "intro"),
        };
        foreach (var topic in focus)
            list.Add((topic.Id, topic.Title, "topic"));
        foreach (var topic in rest)
            list.Add((topic.Id, topic.Title, "topic"));
        list.Add((RecapSectionId, "Recap", "recap"));
        return list;
    }

    private static async Task<LearningPathStepRetakeCard?> BuildRetakeCardAsync(
        NpgsqlConnection connection,
        string skillCode,
        int level,
        string uiStatus,
        DateTimeOffset? stepCooldown,
        DateTimeOffset? skillCooldown,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT question_count, time_limit_seconds
            FROM skill_bank.test_blueprint
            WHERE skill_id = $1 AND level = $2 AND is_active
            LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue(skillCode);
        command.Parameters.AddWithValue((short)level);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return new LearningPathStepRetakeCard(level, 0, 0, false, stepCooldown ?? skillCooldown, null);

        var questions = reader.GetInt16(0);
        var minutes = (int)Math.Ceiling(reader.GetInt32(1) / 60.0);
        var cooldown = stepCooldown ?? skillCooldown;
        var now = DateTimeOffset.UtcNow;
        var available = cooldown is null || cooldown <= now;
        available = available && uiStatus is not ("open" or "in_progress");
        if (uiStatus == "retake_waiting")
            available = false;

        return new LearningPathStepRetakeCard(
            level,
            questions,
            minutes,
            available,
            available ? null : cooldown,
            cooldown is not null && cooldown <= now ? cooldown : null);
    }

    private static async Task AttachLessonAsync(
        NpgsqlConnection connection,
        Guid stepId,
        Guid lessonId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "UPDATE skill_bank.learning_path_step SET lesson_id = $2 WHERE id = $1 AND lesson_id IS NULL",
            connection);
        command.Parameters.AddWithValue(stepId);
        command.Parameters.AddWithValue(lessonId);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<DateOnly?> LoadPassedOnAsync(
        NpgsqlConnection connection,
        string employeeId,
        Guid stepId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT COALESCE(lp.completed_at::date, e.created_at::date)
            FROM skill_bank.learning_path_step s
            LEFT JOIN skill_bank.lesson_progress lp
              ON lp.learning_path_step_id = s.id AND lp.employee_id = $2
            LEFT JOIN LATERAL (
              SELECT created_at FROM skill_bank.learning_path_event
              WHERE learning_path_step_id = s.id AND event_type = 'retake_passed'
              ORDER BY created_at DESC LIMIT 1
            ) e ON true
            WHERE s.id = $1
            """,
            connection);
        command.Parameters.AddWithValue(stepId);
        command.Parameters.AddWithValue(employeeId);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value switch
        {
            DateOnly d => d,
            DateTime dt => DateOnly.FromDateTime(dt),
            DateTimeOffset dto => DateOnly.FromDateTime(dto.UtcDateTime),
            _ => null,
        };
    }

    private static async Task<string> LoadSkillNameAsync(
        NpgsqlConnection connection,
        string skillCode,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT display_name FROM skill_language.skill WHERE public_code = $1",
            connection);
        command.Parameters.AddWithValue(skillCode);
        var name = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
        return name ?? skillCode;
    }

    private static async Task<StepRow?> LoadStepAsync(
        NpgsqlConnection connection,
        string employeeId,
        Guid stepId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT s.skill_id, s.from_level, s.to_level, s.status, s.lesson_id,
                   s.focus_sub_topic_ids, s.retake_cooldown_until, p.kind
            FROM skill_bank.learning_path_step s
            INNER JOIN skill_bank.learning_path p ON p.id = s.learning_path_id
            WHERE s.id = $1 AND p.employee_id = $2
            """,
            connection);
        command.Parameters.AddWithValue(stepId);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new StepRow(
            reader.GetString(0),
            reader.GetInt16(1),
            reader.GetInt16(2),
            reader.GetString(3),
            reader.IsDBNull(4) ? null : reader.GetGuid(4),
            reader.GetFieldValue<string[]>(5),
            reader.IsDBNull(6) ? null : reader.GetFieldValue<DateTimeOffset>(6),
            reader.GetString(7));
    }

    private sealed record StepRow(
        string SkillCode,
        int FromLevel,
        int ToLevel,
        string Status,
        Guid? LessonId,
        string[] FocusSubTopicIds,
        DateTimeOffset? RetestCooldownUntil,
        string PathKind);
}