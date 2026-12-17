using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SkillHorizon.Database;
using SkillHorizon.JobRoles;
using SkillHorizon.LearningPath;
using SkillHorizon.SkillAssessment;

namespace SkillHorizon.Framework.Tests;

[Collection(FrameworkCollection.Name)]
public sealed class LearningPathProofTests
{
    private readonly FrameworkInfrastructure _infrastructure;

    public LearningPathProofTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task Learning_path_tables_have_planned_columns()
    {
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();

        var pathColumns = new[]
        {
            "id", "employee_id", "assignment_id", "kind", "status", "started_at", "benchmark_achieved_at",
        };
        foreach (var column in pathColumns)
            Assert.True(await ColumnExistsAsync(connection, "learning_path", column));

        var stepColumns = new[]
        {
            "id", "learning_path_id", "skill_id", "from_level", "to_level", "step_order", "lesson_id", "status",
            "retake_session_id", "retake_cooldown_until", "focus_sub_topic_ids",
        };
        foreach (var column in stepColumns)
            Assert.True(await ColumnExistsAsync(connection, "learning_path_step", column));

        var eventColumns = new[]
        {
            "id", "employee_id", "learning_path_id", "learning_path_step_id", "event_type", "details", "created_at",
        };
        foreach (var column in eventColumns)
            Assert.True(await ColumnExistsAsync(connection, "learning_path_event", column));

        var practiceItemColumns = new[] { "id", "lesson_id", "sort_order", "prompt" };
        foreach (var column in practiceItemColumns)
            Assert.True(await ColumnExistsAsync(connection, "practice_item", column));

        var practiceOptionColumns = new[] { "id", "practice_item_id", "label", "option_text", "is_correct" };
        foreach (var column in practiceOptionColumns)
            Assert.True(await ColumnExistsAsync(connection, "practice_item_option", column));

        var weeklyPlanColumns = new[]
        {
            "id", "learning_path_id", "employee_id", "hours_per_week", "week_start",
            "planned_step_ids", "expected_finish_date", "updated_at",
        };
        foreach (var column in weeklyPlanColumns)
            Assert.True(await ColumnExistsAsync(connection, "weekly_plan", column));
    }

    [Fact]
    public async Task Skipping_optional_practice_and_weekly_plan_never_blocks_step_or_retake()
    {
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        await EnsureLessonCheckerAiSkillAsync();
        await ClearLessonsAsync("PRG-015", 3);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var stepActions = _infrastructure.Api.Services.GetRequiredService<ILearningPathStepActions>();
        var practiceReader = _infrastructure.Api.Services.GetRequiredService<ILearningPathPracticeReader>();
        var weeklyPlanReader = _infrastructure.Api.Services.GetRequiredService<IWeeklyPlanReader>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        const string skill = "PRG-015";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);
        await AbandonOpenSessionsAsync(employeeId);

        var (stepId, _) = await SeedStepWithLiveLessonAsync(employeeId);
        Guid pathId;
        Guid lessonId;
        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var pathLookup = new NpgsqlCommand(
                "SELECT learning_path_id, lesson_id FROM skill_bank.learning_path_step WHERE id = $1",
                connection);
            pathLookup.Parameters.AddWithValue(stepId);
            await using (var reader = await pathLookup.ExecuteReaderAsync())
            {
                Assert.True(await reader.ReadAsync());
                pathId = reader.GetGuid(0);
                lessonId = reader.GetGuid(1);
            }

            await using var clear = new NpgsqlCommand(
                """
                UPDATE skill_bank.employee_skill_progress
                SET cooldown_until = NULL, verified_level = 2, gap = target_level - 2, status = 'gap'
                WHERE employee_id = $1 AND skill_id = $2
                """,
                connection);
            clear.Parameters.AddWithValue(employeeId);
            clear.Parameters.AddWithValue(skill);
            await clear.ExecuteNonQueryAsync();
        }

        Assert.Empty(await practiceReader.ListForLessonAsync(lessonId, CancellationToken.None));
        Assert.Null(await weeklyPlanReader.GetForWeekAsync(employeeId, pathId, today, CancellationToken.None));

        var done = await stepActions.MarkDoneByEmployeeAsync(employeeId, stepId, CancellationToken.None);
        Assert.Equal("done_by_employee", done.Status);

        var retake = await stepActions.RequestRetakeAsync(employeeId, stepId, CancellationToken.None);
        Assert.Equal("accepted", retake.Outcome);
        Assert.Equal("retake_requested", retake.Status);
    }

    [Fact]
    public async Task Skill_prerequisites_load_seeded_pairs()
    {
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var prerequisites = _infrastructure.Api.Services.GetRequiredService<ISkillPrerequisites>();
        var rows = await prerequisites.ListAllAsync(CancellationToken.None);

        Assert.Contains(
            rows,
            row => row.SkillCode == "DBS-043"
                && row.PrerequisiteSkillCode == "PRG-015"
                && row.Note.Contains("SQL", StringComparison.Ordinal));
        Assert.Contains(
            rows,
            row => row.SkillCode == "DBS-043" && row.PrerequisiteSkillCode == "DBS-041");
        Assert.True(rows.Count >= 2);
    }

    [Fact]
    public async Task Lesson_generation_includes_intro_and_every_sub_topic_section()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        await EnsureLessonCheckerAiSkillAsync();
        var generator = _infrastructure.Api.Services.GetRequiredService<ILessonGenerator>();
        var loader = _infrastructure.Api.Services.GetRequiredService<PostgresLessonMaterialLoader>();

        const string skill = "PRG-015";
        const short level = 3;
        await ClearLessonsAsync(skill, level);
        var material = await loader.LoadAsync(skill, level, null, CancellationToken.None);
        using var generated = await generator.GenerateDraftAsync(skill, level, null, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, generated.LessonId);
        Assert.Equal("live", generated.Status);
        Assert.False(generated.UsedFallback);
        Assert.False(generated.FromCache);
        var root = generated.Content.RootElement;
        Assert.True(root.TryGetProperty("intro", out _));
        var sections = root.GetProperty("sub_topics");
        Assert.Equal(material.SubTopics.Count, sections.GetArrayLength());
        LessonWriterOutputValidator.EnsureComplete(root, material.SubTopics.Select(t => t.Id).ToList());
    }

    [Fact]
    public async Task Forced_lesson_check_failures_end_in_fallback_and_log()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        await EnsureLessonCheckerAiSkillAsync();
        await ClearLessonsAsync("PRG-015", 3);
        var checkFailedBefore = await CountEventsAsync(employeeId: null, stepId: null, LearningPathEventTypes.LessonCheckFailed);
        var fallbackBefore = await CountEventsAsync(employeeId: null, stepId: null, LearningPathEventTypes.FallbackUsed);
        var overrides = _infrastructure.Api.Services.GetRequiredService<LessonCheckTestOverrides>();
        var generator = _infrastructure.Api.Services.GetRequiredService<ILessonGenerator>();
        overrides.ForcedFailuresRemaining = 3;
        try
        {
            using var generated = await generator.GenerateDraftAsync("PRG-015", 3, null, CancellationToken.None);
            Assert.True(generated.UsedFallback);
            Assert.Equal("fallback", generated.Status);
            Assert.Equal("failed", generated.CheckResult);
            Assert.Equal(3, generated.GenerationAttempts);
        }
        finally
        {
            overrides.ForcedFailuresRemaining = 0;
        }

        Assert.Contains(
            _infrastructure.Logs.Messages,
            message => message.Contains("Lesson check forced fail", StringComparison.Ordinal));
        Assert.Contains(
            _infrastructure.Logs.Messages,
            message => message.Contains("Lesson fallback stored", StringComparison.Ordinal));

        Assert.Equal(checkFailedBefore + 3, await CountEventsAsync(employeeId: null, stepId: null, LearningPathEventTypes.LessonCheckFailed));
        Assert.Equal(fallbackBefore + 1, await CountEventsAsync(employeeId: null, stepId: null, LearningPathEventTypes.FallbackUsed));
    }

    [Fact]
    public async Task Finishing_lesson_sections_updates_step_progress()
    {
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        await EnsureLessonCheckerAiSkillAsync();
        await ClearLessonsAsync("PRG-015", 3);

        const string employeeId = "person-single";
        var (stepId, subTopicIds) = await SeedStepWithLiveLessonAsync(employeeId);
        var progress = _infrastructure.Api.Services.GetRequiredService<ILessonProgress>();

        var first = (await progress.RecordSectionAsync(
            employeeId,
            stepId,
            subTopicIds[0],
            markSectionRead: true,
            exerciseCompleted: true,
            CancellationToken.None)).Snapshot;
        Assert.Equal("in_progress", first.Status);
        Assert.Contains(subTopicIds[0], first.SectionsDone);

        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var stepStatus = new NpgsqlCommand(
                "SELECT status FROM skill_bank.learning_path_step WHERE id = $1",
                connection);
            stepStatus.Parameters.AddWithValue(stepId);
            Assert.Equal("in_progress", (string)(await stepStatus.ExecuteScalarAsync())!);
        }

        LessonProgressSnapshot? latest = first;
        foreach (var subTopicId in subTopicIds.Skip(1))
        {
            latest = (await progress.RecordSectionAsync(
                employeeId,
                stepId,
                subTopicId,
                markSectionRead: true,
                exerciseCompleted: true,
                CancellationToken.None)).Snapshot;
        }

        Assert.NotNull(latest);
        Assert.Equal("completed", latest!.Status);
        Assert.NotNull(latest.CompletedAt);
        Assert.Equal(subTopicIds.Count, latest.SectionsDone.Count);
    }

    [Fact]
    public async Task Step_done_warns_when_lesson_unfinished_but_still_marks_done()
    {
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        await EnsureLessonCheckerAiSkillAsync();
        await ClearLessonsAsync("PRG-015", 3);

        const string employeeId = "person-single";
        var (stepId, subTopicIds) = await SeedStepWithLiveLessonAsync(employeeId);
        var progress = _infrastructure.Api.Services.GetRequiredService<ILessonProgress>();
        var stepActions = _infrastructure.Api.Services.GetRequiredService<ILearningPathStepActions>();

        _ = await progress.RecordSectionAsync(
            employeeId,
            stepId,
            subTopicIds[0],
            markSectionRead: true,
            exerciseCompleted: false,
            CancellationToken.None);

        var result = await stepActions.MarkDoneByEmployeeAsync(employeeId, stepId, CancellationToken.None);
        Assert.Equal("done_by_employee", result.Status);
        Assert.False(string.IsNullOrWhiteSpace(result.Warning));
        Assert.Contains("not finished", result.Warning!, StringComparison.OrdinalIgnoreCase);

        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var stepStatus = new NpgsqlCommand(
            "SELECT status FROM skill_bank.learning_path_step WHERE id = $1",
            connection);
        stepStatus.Parameters.AddWithValue(stepId);
        Assert.Equal("done_by_employee", (string)(await stepStatus.ExecuteScalarAsync())!);

        Assert.Equal(1, await CountEventsAsync(employeeId, stepId, LearningPathEventTypes.StepDone));
        Assert.Equal(1, await CountEventsAsync(employeeId, stepId, LearningPathEventTypes.WarningShown));
    }

    [Fact]
    public async Task Retake_request_blocked_by_cooldown_stores_date_on_step()
    {
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var stepActions = _infrastructure.Api.Services.GetRequiredService<ILearningPathStepActions>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        const string skill = "PRG-015";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);
        await AbandonOpenSessionsAsync(employeeId);

        var stepId = await SeedDoneStepAsync(employeeId, skill, fromLevel: 2, toLevel: 3);

        DateTimeOffset expectedCooldown;
        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var cooldown = new NpgsqlCommand(
                """
                UPDATE skill_bank.employee_skill_progress
                SET cooldown_until = now() + interval '14 days', status = 'gap'
                WHERE employee_id = $1 AND skill_id = $2
                RETURNING cooldown_until
                """,
                connection);
            cooldown.Parameters.AddWithValue(employeeId);
            cooldown.Parameters.AddWithValue(skill);
            var rawCooldown = await cooldown.ExecuteScalarAsync();
            expectedCooldown = rawCooldown switch
            {
                DateTimeOffset dto => dto,
                DateTime dt => new DateTimeOffset(DateTime.SpecifyKind(dt, DateTimeKind.Utc)),
                _ => throw new InvalidOperationException("Expected cooldown_until from progress seed."),
            };
        }

        var result = await stepActions.RequestRetakeAsync(employeeId, stepId, CancellationToken.None);
        Assert.Equal("blocked", result.Outcome);
        Assert.Equal("retake_waiting_cooldown", result.Status);
        Assert.Equal("cool_down", result.BlockCode);
        Assert.NotNull(result.CooldownUntil);
        Assert.True(result.CooldownUntil >= expectedCooldown.AddMinutes(-1));

        await using var verify = new NpgsqlConnection(_infrastructure.DomainConnection);
        await verify.OpenAsync();
        await using var stepRow = new NpgsqlCommand(
            "SELECT status, retake_cooldown_until FROM skill_bank.learning_path_step WHERE id = $1",
            verify);
        stepRow.Parameters.AddWithValue(stepId);
        await using var reader = await stepRow.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal("retake_waiting_cooldown", reader.GetString(0));
        Assert.False(reader.IsDBNull(1));
        Assert.Equal(result.CooldownUntil, reader.GetFieldValue<DateTimeOffset>(1));

        Assert.Equal(1, await CountEventsAsync(employeeId, stepId, LearningPathEventTypes.RetakeBlocked));
    }

    [Fact]
    public async Task Retake_request_accepted_starts_session_and_updates_step()
    {
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var stepActions = _infrastructure.Api.Services.GetRequiredService<ILearningPathStepActions>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        const string skill = "PRG-015";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);
        await AbandonOpenSessionsAsync(employeeId);

        var stepId = await SeedDoneStepAsync(employeeId, skill, fromLevel: 2, toLevel: 3);
        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var clear = new NpgsqlCommand(
                """
                UPDATE skill_bank.employee_skill_progress
                SET cooldown_until = NULL, verified_level = 2, gap = target_level - 2, status = 'gap'
                WHERE employee_id = $1 AND skill_id = $2
                """,
                connection);
            clear.Parameters.AddWithValue(employeeId);
            clear.Parameters.AddWithValue(skill);
            await clear.ExecuteNonQueryAsync();
        }

        var result = await stepActions.RequestRetakeAsync(employeeId, stepId, CancellationToken.None);
        Assert.Equal("accepted", result.Outcome);
        Assert.Equal("retake_requested", result.Status);
        Assert.NotNull(result.SessionId);
        Assert.Null(result.CooldownUntil);

        await using var verify = new NpgsqlConnection(_infrastructure.DomainConnection);
        await verify.OpenAsync();
        await using var stepRow = new NpgsqlCommand(
            "SELECT status, retake_session_id, retake_cooldown_until FROM skill_bank.learning_path_step WHERE id = $1",
            verify);
        stepRow.Parameters.AddWithValue(stepId);
        await using var reader = await stepRow.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal("retake_requested", reader.GetString(0));
        Assert.Equal(result.SessionId!.Value, reader.GetInt64(1));
        Assert.True(reader.IsDBNull(2));

        Assert.Equal(1, await CountEventsAsync(employeeId, stepId, LearningPathEventTypes.RetakeRequested));
    }

    [Fact]
    public async Task Retake_pass_notice_marks_learning_path_step_passed()
    {
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var stepActions = _infrastructure.Api.Services.GetRequiredService<ILearningPathStepActions>();
        var draw = _infrastructure.Api.Services.GetRequiredService<ILevelTestDraw>();
        var scoring = _infrastructure.Api.Services.GetRequiredService<ILevelTestScoring>();
        var applier = _infrastructure.Api.Services.GetRequiredService<IAssessmentResultNoticeApplier>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        const string skill = "PRG-015";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);
        await AbandonOpenSessionsAsync(employeeId);

        var stepId = await SeedDoneStepAsync(employeeId, skill, fromLevel: 2, toLevel: 3);
        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var clear = new NpgsqlCommand(
                """
                UPDATE skill_bank.employee_skill_progress
                SET cooldown_until = NULL, verified_level = 2, gap = target_level - 2, status = 'gap'
                WHERE employee_id = $1 AND skill_id = $2
                """,
                connection);
            clear.Parameters.AddWithValue(employeeId);
            clear.Parameters.AddWithValue(skill);
            await clear.ExecuteNonQueryAsync();
        }

        var retake = await stepActions.RequestRetakeAsync(employeeId, stepId, CancellationToken.None);
        Assert.Equal("accepted", retake.Outcome);
        var drawn = await draw.DrawAsync(retake.SessionId!.Value, employeeId, 3, CancellationToken.None);
        var submitted = await scoring.SubmitAsync(
            retake.SessionId!.Value,
            drawn.AttemptId,
            employeeId,
            await BuildCorrectAnswersAsync(drawn.AttemptId),
            CancellationToken.None);
        Assert.True(submitted.ResultNotice?.Passed);

        var applied = await applier.ApplyPendingForEmployeeAsync(employeeId, CancellationToken.None);
        Assert.Single(applied);
        Assert.True(applied[0].Passed);
        Assert.Equal("passed", applied[0].StepStatus);
        Assert.Equal(stepId, applied[0].LearningPathStepId);

        await using var verify = new NpgsqlConnection(_infrastructure.DomainConnection);
        await verify.OpenAsync();
        await using var stepRow = new NpgsqlCommand(
            "SELECT status FROM skill_bank.learning_path_step WHERE id = $1",
            verify);
        stepRow.Parameters.AddWithValue(stepId);
        Assert.Equal("passed", (string)(await stepRow.ExecuteScalarAsync())!);

        Assert.Equal(1, await CountEventsAsync(employeeId, stepId, LearningPathEventTypes.RetakePassed));
    }

    [Fact]
    public async Task Retake_fail_notice_reopens_step_with_missed_sub_topics_first()
    {
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var stepActions = _infrastructure.Api.Services.GetRequiredService<ILearningPathStepActions>();
        var draw = _infrastructure.Api.Services.GetRequiredService<ILevelTestDraw>();
        var scoring = _infrastructure.Api.Services.GetRequiredService<ILevelTestScoring>();
        var applier = _infrastructure.Api.Services.GetRequiredService<IAssessmentResultNoticeApplier>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        const string skill = "PRG-015";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);
        await AbandonOpenSessionsAsync(employeeId);

        var stepId = await SeedDoneStepAsync(employeeId, skill, fromLevel: 2, toLevel: 3);
        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var clear = new NpgsqlCommand(
                """
                UPDATE skill_bank.employee_skill_progress
                SET cooldown_until = NULL, verified_level = 2, gap = target_level - 2, status = 'gap'
                WHERE employee_id = $1 AND skill_id = $2
                """,
                connection);
            clear.Parameters.AddWithValue(employeeId);
            clear.Parameters.AddWithValue(skill);
            await clear.ExecuteNonQueryAsync();
        }

        var retake = await stepActions.RequestRetakeAsync(employeeId, stepId, CancellationToken.None);
        var drawn = await draw.DrawAsync(retake.SessionId!.Value, employeeId, 3, CancellationToken.None);
        var submitted = await scoring.SubmitAsync(
            retake.SessionId!.Value,
            drawn.AttemptId,
            employeeId,
            await BuildWrongAnswersAsync(drawn.AttemptId),
            CancellationToken.None);
        Assert.NotNull(submitted.ResultNotice);
        Assert.False(submitted.ResultNotice!.Passed);
        Assert.NotEmpty(submitted.ResultNotice.MissedSubTopicIds);

        var applied = await applier.ApplyPendingForEmployeeAsync(employeeId, CancellationToken.None);
        Assert.Single(applied);
        Assert.False(applied[0].Passed);
        Assert.Equal("open", applied[0].StepStatus);
        Assert.Equal(submitted.ResultNotice.MissedSubTopicIds, applied[0].FocusSubTopicIds);

        await using var verify = new NpgsqlConnection(_infrastructure.DomainConnection);
        await verify.OpenAsync();
        await using var stepRow = new NpgsqlCommand(
            "SELECT status, focus_sub_topic_ids FROM skill_bank.learning_path_step WHERE id = $1",
            verify);
        stepRow.Parameters.AddWithValue(stepId);
        await using var reader = await stepRow.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal("open", reader.GetString(0));
        Assert.Equal(
            submitted.ResultNotice.MissedSubTopicIds.ToArray(),
            reader.GetFieldValue<string[]>(1));

        Assert.Equal(1, await CountEventsAsync(employeeId, stepId, LearningPathEventTypes.RetakeFailed));
        Assert.Equal(1, await CountEventsAsync(employeeId, stepId, LearningPathEventTypes.Regenerated));
    }

    [Fact]
    public async Task Lesson_cache_reuses_live_lesson_without_second_generation()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        await EnsureLessonCheckerAiSkillAsync();
        var generator = _infrastructure.Api.Services.GetRequiredService<ILessonGenerator>();
        var writerCalls = _infrastructure.Api.Services.GetRequiredService<LessonWriterInvocationCounter>();

        const string skill = "PRG-015";
        const short level = 3;
        await ClearLessonsAsync(skill, level);
        using var first = await generator.GenerateDraftAsync(skill, level, null, CancellationToken.None);
        var callsAfterFirst = writerCalls.Count;

        using var second = await generator.GenerateDraftAsync(skill, level, null, CancellationToken.None);

        Assert.Equal(first.LessonId, second.LessonId);
        Assert.True(second.FromCache);
        Assert.Equal(callsAfterFirst, writerCalls.Count);

        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var count = new NpgsqlCommand(
            "SELECT count(*) FROM skill_bank.lesson WHERE skill_id = $1 AND level = $2 AND status = 'live'",
            connection);
        count.Parameters.AddWithValue(skill);
        count.Parameters.AddWithValue(level);
        Assert.Equal(1L, await count.ExecuteScalarAsync());
    }

    [Fact]
    public async Task Lesson_table_allows_one_live_lesson_per_skill_and_level()
    {
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        await ClearLessonsAsync("PRG-015", 3);

        const string skill = "PRG-015";
        const short level = 3;
        const string descriptorId = "PRG-015-L3";
        var minimalContent = """{"schema_version":"lesson-1.0","sections":[]}""";

        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();

        await InsertLessonAsync(connection, skill, level, descriptorId, "live", minimalContent);

        await using var draft = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status, ai_skill_version_id)
            VALUES ($1, $2, $3, 'Draft copy', $4::jsonb, 'draft', 'lesson-writer@1.0.0')
            """,
            connection);
        draft.Parameters.AddWithValue(skill);
        draft.Parameters.AddWithValue(level);
        draft.Parameters.AddWithValue(descriptorId);
        draft.Parameters.AddWithValue(minimalContent);
        await draft.ExecuteNonQueryAsync();

        var duplicate = () => InsertLessonAsync(connection, skill, level, descriptorId, "live", minimalContent);
        var ex = await Assert.ThrowsAsync<PostgresException>(duplicate);
        Assert.Equal("23505", ex.SqlState);
    }

    [Fact]
    public async Task Path_generation_splits_gap_into_open_level_steps()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var generator = _infrastructure.Api.Services.GetRequiredService<ILearningPathGenerator>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);

        const string gapSkill = "PRG-015";
        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var gapSample = new NpgsqlCommand(
                """
                UPDATE skill_bank.employee_skill_progress
                SET verified_level = 1, target_level = 3, gap = 2, status = 'gap'
                WHERE employee_id = $1 AND skill_id = $2
                """,
                connection);
            gapSample.Parameters.AddWithValue(employeeId);
            gapSample.Parameters.AddWithValue(gapSkill);
            await gapSample.ExecuteNonQueryAsync();
        }

        var regeneratedBefore = await CountEventsAsync(employeeId, stepId: null, LearningPathEventTypes.Regenerated);
        var generated = await generator.GenerateRolePathAsync(employeeId, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, generated.LearningPathId);
        Assert.Equal("role", generated.Kind);
        var skillSteps = generated.Steps.Where(s => s.SkillCode == gapSkill).OrderBy(s => s.StepOrder).ToList();
        Assert.Equal(2, skillSteps.Count);
        Assert.Equal((1, 2), (skillSteps[0].FromLevel, skillSteps[0].ToLevel));
        Assert.Equal((2, 3), (skillSteps[1].FromLevel, skillSteps[1].ToLevel));
        Assert.All(generated.Steps, step => Assert.Equal(LearningPathStepPlanner.StepStatusOpen, step.Status));

        Assert.Equal(
            regeneratedBefore + 1,
            await CountEventsAsync(employeeId, stepId: null, LearningPathEventTypes.Regenerated));
    }

    [Fact]
    public async Task Path_sync_appends_gap_steps_without_removing_existing()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var generator = _infrastructure.Api.Services.GetRequiredService<ILearningPathGenerator>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var employeeId = await PrepareIsolatedEmployeeForPathAsync(today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);

        const string gapSkill = "PRG-015";
        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var gap = new NpgsqlCommand(
                """
                UPDATE skill_bank.employee_skill_progress
                SET verified_level = 1, target_level = 2, gap = 1, status = 'gap'
                WHERE employee_id = $1 AND skill_id = $2
                """,
                connection);
            gap.Parameters.AddWithValue(employeeId);
            gap.Parameters.AddWithValue(gapSkill);
            await gap.ExecuteNonQueryAsync();
        }

        var first = await generator.SyncRolePathFromGapsAsync(employeeId, CancellationToken.None);
        Assert.Single(first.Steps);
        Assert.Equal((1, 2), (first.Steps[0].FromLevel, first.Steps[0].ToLevel));

        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var gap = new NpgsqlCommand(
                """
                UPDATE skill_bank.employee_skill_progress
                SET target_level = 3, gap = 2, status = 'gap'
                WHERE employee_id = $1 AND skill_id = $2
                """,
                connection);
            gap.Parameters.AddWithValue(employeeId);
            gap.Parameters.AddWithValue(gapSkill);
            await gap.ExecuteNonQueryAsync();
        }

        var second = await generator.SyncRolePathFromGapsAsync(employeeId, CancellationToken.None);
        Assert.Equal(first.LearningPathId, second.LearningPathId);
        Assert.Single(second.Steps);
        Assert.Equal((2, 3), (second.Steps[0].FromLevel, second.Steps[0].ToLevel));

        await using (var verify = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await verify.OpenAsync();
            await using var count = new NpgsqlCommand(
                """
                SELECT COUNT(*)::int
                FROM skill_bank.learning_path_step s
                INNER JOIN skill_bank.learning_path p ON p.id = s.learning_path_id
                WHERE p.employee_id = $1 AND p.kind = 'role'
                """,
                verify);
            count.Parameters.AddWithValue(employeeId);
            Assert.Equal(2, await count.ExecuteScalarAsync());
        }
    }

    [Fact]
    public async Task Lesson_extender_schema_tables_exist()
    {
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();

        foreach (var column in new[]
                 {
                     "id", "skill_id", "level", "section_id", "extra_type", "content_json", "status",
                     "generation_attempts", "check_result", "extender_ai_skill_version_id", "created_at",
                 })
            Assert.True(await ColumnExistsAsync(connection, "lesson_extra", column));

        foreach (var column in new[]
                 {
                     "id", "employee_id", "skill_id", "level", "section_id", "question", "answer_json", "created_at",
                 })
            Assert.True(await ColumnExistsAsync(connection, "lesson_question", column));

        Assert.True(await ColumnExistsAsync(connection, "employee_learning_preference", "employee_id"));
        Assert.True(await ColumnExistsAsync(connection, "employee_learning_preference", "lesson_reference_note_dismissed"));
        Assert.True(await ColumnExistsAsync(connection, "lesson", "where_next_json"));
        Assert.True(await ColumnExistsAsync(connection, "lesson", "where_next_status"));

        await using var unique = new NpgsqlCommand(
            """
            SELECT 1 FROM pg_constraint
            WHERE conname = 'uq_lesson_extra_key'
            """,
            connection);
        Assert.NotNull(await unique.ExecuteScalarAsync());
    }

    [Fact]
    public void Lesson_extender_skill_file_is_discoverable()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new LearningPathOptions
        {
            SkillPackDirectory = FrameworkInfrastructure.SkillPackDirectory,
        });
        LearningPathSkillPack.EnsureExtenderPresent(options);
        Assert.True(File.Exists(LearningPathSkillPack.ExtenderPath(options)));
    }

    [Fact]
    public async Task Lesson_extra_generates_once_and_reuses()
    {
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        await EnsureLessonCheckerAiSkillAsync();
        await EnsureLessonExtenderAiSkillAsync();
        await ClearLessonsAsync("PRG-015", 3);
        await ClearLessonExtrasAsync("PRG-015", 3);

        const string employeeId = "person-single";
        var (stepId, subTopicIds) = await SeedStepWithLiveLessonAsync(employeeId);
        var extras = _infrastructure.Api.Services.GetRequiredService<ILessonExtraService>();
        var invocations = _infrastructure.Api.Services.GetRequiredService<LessonExtenderInvocationCounter>();
        invocations.Count = 0;

        using var first = await extras.GetOrGenerateAsync(
            employeeId, stepId, subTopicIds[0], "more_examples", CancellationToken.None);
        Assert.True(first.Available);
        var callsAfterFirst = invocations.Count;

        using var second = await extras.GetOrGenerateAsync(
            employeeId, stepId, subTopicIds[0], "more_examples", CancellationToken.None);
        Assert.True(second.Available);
        Assert.Equal(callsAfterFirst, invocations.Count);

        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var count = new NpgsqlCommand(
            """
            SELECT count(*) FROM skill_bank.lesson_extra
            WHERE skill_id = 'PRG-015' AND level = 3 AND section_id = $1 AND extra_type = 'more_examples' AND status = 'live'
            """,
            connection);
        count.Parameters.AddWithValue(subTopicIds[0]);
        Assert.Equal(1L, await count.ExecuteScalarAsync());
    }

    [Fact]
    public async Task Lesson_extra_fallback_after_forced_check_failures()
    {
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        await EnsureLessonCheckerAiSkillAsync();
        await EnsureLessonExtenderAiSkillAsync();
        await ClearLessonsAsync("PRG-015", 3);
        await ClearLessonExtrasAsync("PRG-015", 3);

        const string employeeId = "person-single";
        var (stepId, subTopicIds) = await SeedStepWithLiveLessonAsync(employeeId);
        var extras = _infrastructure.Api.Services.GetRequiredService<ILessonExtraService>();
        var overrides = _infrastructure.Api.Services.GetRequiredService<LessonCheckTestOverrides>();
        overrides.ForcedFailuresRemaining = 3;
        try
        {
            using var result = await extras.GetOrGenerateAsync(
                employeeId, stepId, subTopicIds[0], "explain_simpler", CancellationToken.None);
            Assert.False(result.Available);
            Assert.Equal(LessonExtenderConstants.ExtraUnavailableMessage, result.Message);
        }
        finally
        {
            overrides.ForcedFailuresRemaining = 0;
        }
    }

    [Fact]
    public async Task Lesson_question_saves_on_and_off_topic()
    {
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        await EnsureLessonCheckerAiSkillAsync();
        await ClearLessonsAsync("PRG-015", 3);

        const string employeeId = "person-single";
        await ClearLessonQuestionsAsync(employeeId);
        var (stepId, subTopicIds) = await SeedStepWithLiveLessonAsync(employeeId);
        var questions = _infrastructure.Api.Services.GetRequiredService<ILessonQuestionService>();

        using var onTopic = await questions.AskAsync(
            employeeId, stepId, subTopicIds[0], "How do joins work here?", CancellationToken.None);
        Assert.True(onTopic.Answered);
        Assert.True(onTopic.Answer!.RootElement.GetProperty("in_scope").GetBoolean());

        using var offTopic = await questions.AskAsync(
            employeeId, stepId, subTopicIds[0], "What is the weather today?", CancellationToken.None);
        Assert.True(offTopic.Answered);
        Assert.False(offTopic.Answer!.RootElement.GetProperty("in_scope").GetBoolean());

        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var count = new NpgsqlCommand(
            "SELECT count(*) FROM skill_bank.lesson_question WHERE employee_id = $1",
            connection);
        count.Parameters.AddWithValue(employeeId);
        Assert.Equal(2L, await count.ExecuteScalarAsync());
    }

    [Fact]
    public async Task Lesson_question_daily_limit()
    {
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        await EnsureLessonCheckerAiSkillAsync();
        await ClearLessonsAsync("PRG-015", 3);

        const string employeeId = "person-multi";
        await ClearLessonQuestionsAsync(employeeId);
        var (stepId, subTopicIds) = await SeedStepWithLiveLessonAsync(employeeId);
        var questions = _infrastructure.Api.Services.GetRequiredService<ILessonQuestionService>();

        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            for (var i = 0; i < 20; i++)
            {
                await using var insert = new NpgsqlCommand(
                    """
                    INSERT INTO skill_bank.lesson_question (
                        employee_id, skill_id, level, section_id, question, answer_json, created_at)
                    VALUES ($1, 'PRG-015', 3, $2, $3, '{"answer":"x"}'::jsonb, now())
                    """,
                    connection);
                insert.Parameters.AddWithValue(employeeId);
                insert.Parameters.AddWithValue(subTopicIds[0]);
                insert.Parameters.AddWithValue($"seed-{i}");
                await insert.ExecuteNonQueryAsync();
            }
        }

        using var limited = await questions.AskAsync(
            employeeId, stepId, subTopicIds[0], "One more question?", CancellationToken.None);
        Assert.False(limited.Answered);
        Assert.True(limited.LimitReached);
        Assert.Equal(LessonExtenderConstants.DailyQuestionLimitMessage, limited.Message);
    }

    [Fact]
    public async Task Lesson_where_next_and_preferences()
    {
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        await EnsureLessonCheckerAiSkillAsync();
        await ClearLessonsAsync("PRG-015", 3);

        const string employeeId = "person-single";
        var (stepId, _) = await SeedStepWithLiveLessonAsync(employeeId);
        var whereNext = _infrastructure.Api.Services.GetRequiredService<ILessonWhereNextService>();
        var prefs = _infrastructure.Api.Services.GetRequiredService<IEmployeeLearningPreferenceStore>();
        var invocations = _infrastructure.Api.Services.GetRequiredService<LessonExtenderInvocationCounter>();
        invocations.Count = 0;

        using var first = await whereNext.GetAsync(employeeId, stepId, CancellationToken.None);
        Assert.True(first.Available);
        Assert.DoesNotContain("http", first.WhereNext!.RootElement.GetRawText(), StringComparison.OrdinalIgnoreCase);
        var callsAfterFirst = invocations.Count;

        using var second = await whereNext.GetAsync(employeeId, stepId, CancellationToken.None);
        Assert.True(second.Available);
        Assert.Equal(callsAfterFirst, invocations.Count);

        await prefs.SetLessonReferenceNoteDismissedAsync(employeeId, true, CancellationToken.None);
        var read = await prefs.GetAsync(employeeId, CancellationToken.None);
        Assert.True(read.LessonReferenceNoteDismissed);
    }

    [Fact]
    public async Task Lesson_extender_does_not_change_skill_progress()
    {
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        await EnsureLessonCheckerAiSkillAsync();
        await EnsureLessonExtenderAiSkillAsync();
        await ClearLessonsAsync("PRG-015", 3);
        await ClearLessonExtrasAsync("PRG-015", 3);

        const string employeeId = "person-single";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);

        var (stepId, subTopicIds) = await SeedStepWithLiveLessonAsync(employeeId);
        int verifiedBefore;
        string stepStatusBefore;
        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var skill = new NpgsqlCommand(
                """
                SELECT verified_level FROM skill_bank.employee_skill_progress
                WHERE employee_id = $1 AND skill_id = 'PRG-015'
                """,
                connection);
            skill.Parameters.AddWithValue(employeeId);
            verifiedBefore = Convert.ToInt32(await skill.ExecuteScalarAsync());
            await using var step = new NpgsqlCommand(
                "SELECT status FROM skill_bank.learning_path_step WHERE id = $1",
                connection);
            step.Parameters.AddWithValue(stepId);
            stepStatusBefore = (string)(await step.ExecuteScalarAsync())!;
        }

        var extras = _infrastructure.Api.Services.GetRequiredService<ILessonExtraService>();
        var questions = _infrastructure.Api.Services.GetRequiredService<ILessonQuestionService>();
        var whereNext = _infrastructure.Api.Services.GetRequiredService<ILessonWhereNextService>();
        using (await extras.GetOrGenerateAsync(employeeId, stepId, subTopicIds[0], "go_deeper", CancellationToken.None)) { }
        using (await questions.AskAsync(employeeId, stepId, subTopicIds[0], "Explain this section briefly.", CancellationToken.None)) { }
        using (await whereNext.GetAsync(employeeId, stepId, CancellationToken.None)) { }

        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var skill = new NpgsqlCommand(
                """
                SELECT verified_level FROM skill_bank.employee_skill_progress
                WHERE employee_id = $1 AND skill_id = 'PRG-015'
                """,
                connection);
            skill.Parameters.AddWithValue(employeeId);
            Assert.Equal(verifiedBefore, Convert.ToInt32(await skill.ExecuteScalarAsync()));
            await using var step = new NpgsqlCommand(
                "SELECT status FROM skill_bank.learning_path_step WHERE id = $1",
                connection);
            step.Parameters.AddWithValue(stepId);
            Assert.Equal(stepStatusBefore, (string)(await step.ExecuteScalarAsync())!);
        }
    }

    [Fact]
    public async Task Learning_path_step_detail_loads()
    {
        SchemaMigrator.ApplyDomain(_infrastructure.DomainConnection);
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        await EnsureLessonCheckerAiSkillAsync();
        await ClearLessonsAsync("PRG-015", 3);
        var detailView = _infrastructure.Api.Services.GetRequiredService<ILearningPathStepDetailView>();

        const string employeeId = "person-single";
        var (stepId, subTopicIds) = await SeedStepWithLiveLessonAsync(employeeId);

        var screen = await detailView.LoadAsync(employeeId, stepId, CancellationToken.None);
        Assert.Equal(stepId, screen.StepId);
        Assert.Equal("PRG-015", screen.SkillCode);
        Assert.NotNull(screen.Lesson);
        Assert.True(screen.Lesson!.Sections.Count >= subTopicIds.Count + 2);
        Assert.NotNull(screen.Retake);
        Assert.Equal(3, screen.Retake!.Level);
    }

    [Fact]
    public async Task Learning_path_screen_loads_role_steps_and_summary()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var screenView = _infrastructure.Api.Services.GetRequiredService<ILearningPathScreenView>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);

        const string gapSkill = "PRG-015";
        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var gapSample = new NpgsqlCommand(
                """
                UPDATE skill_bank.employee_skill_progress
                SET verified_level = 1, target_level = 3, gap = 2, status = 'gap'
                WHERE employee_id = $1 AND skill_id = $2
                """,
                connection);
            gapSample.Parameters.AddWithValue(employeeId);
            gapSample.Parameters.AddWithValue(gapSkill);
            await gapSample.ExecuteNonQueryAsync();
        }

        var screen = await screenView.LoadAsync(employeeId, CancellationToken.None);
        Assert.False(string.IsNullOrWhiteSpace(screen.DisplayName));
        Assert.NotNull(screen.RolePathId);
        Assert.NotEmpty(screen.RoleSkillGroups);
        Assert.True(screen.StepsToGo > 0);
        Assert.All(screen.RoleSkillGroups, group =>
        {
            Assert.False(string.IsNullOrWhiteSpace(group.SkillName));
            Assert.NotEmpty(group.Steps);
        });
    }

    [Fact]
    public async Task Gap_reader_returns_only_gap_rows_and_not_tested_prompts()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var reader = _infrastructure.Api.Services.GetRequiredService<ILearningPathGapReader>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        var synced = await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);

        const string gapSkill = "PRG-015";
        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var gapSample = new NpgsqlCommand(
                """
                UPDATE skill_bank.employee_skill_progress
                SET verified_level = 1, gap = target_level - 1, status = 'gap'
                WHERE employee_id = $1 AND skill_id = $2
                """,
                connection);
            gapSample.Parameters.AddWithValue(employeeId);
            gapSample.Parameters.AddWithValue(gapSkill);
            await gapSample.ExecuteNonQueryAsync();
        }

        var snapshot = await reader.ReadForEmployeeAsync(employeeId, CancellationToken.None);

        var expectedPrompts = synced
            .Where(row => row.Status == ProgressStatus.NotTested && !string.Equals(row.SkillCode, gapSkill, StringComparison.Ordinal))
            .Select(row => row.SkillCode)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Contains(gapSkill, snapshot.Gaps.Select(row => row.SkillCode));
        Assert.Equal(expectedPrompts, snapshot.AssessmentPrompts.Select(row => row.SkillCode).ToHashSet(StringComparer.Ordinal));
        Assert.NotEmpty(snapshot.AssessmentPrompts);
        Assert.All(snapshot.Gaps, row => Assert.True(row.Gap > 0));
        Assert.All(snapshot.AssessmentPrompts, row =>
            Assert.Equal(PostgresLearningPathGapReader.TakeAssessmentMessage, row.Message));

        Assert.DoesNotContain(
            synced.Where(row => row.Status == ProgressStatus.NotAssessable).Select(row => row.SkillCode),
            code => snapshot.Gaps.Any(row => row.SkillCode == code)
                || snapshot.AssessmentPrompts.Any(row => row.SkillCode == code));
    }

    private async Task EnsureCompetencyAsync()
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_language.competency (competency_id, display_name)
            VALUES ('e8bf1aa1-b71d-5b53-9a9e-ebe1cac714c7', 'Data & Analytics')
            ON CONFLICT DO NOTHING
            """,
            connection);
        await command.ExecuteNonQueryAsync();
    }

    private async Task EnsureSkillLanguageSeedAsync()
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var count = new NpgsqlCommand(
            "SELECT count(*) FROM skill_language.skill WHERE public_code = 'PRG-015'",
            connection);
        if ((long)(await count.ExecuteScalarAsync())! > 0)
            return;
        SchemaMigrator.ApplyCatalogueSeed(_infrastructure.DomainConnection);
    }

    private async Task<string> PrepareIsolatedEmployeeForPathAsync(DateOnly effective)
    {
        var employeeId = "lp-sync-" + Guid.NewGuid().ToString("N")[..12];
        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var person = new NpgsqlCommand(
                """
                INSERT INTO workforce.person (
                    employee_id, legal_entity_id, country_code, manager_employee_id, employment_status,
                    personal_learning_assigned, display_name, projected_at, email)
                VALUES ($1, 'LE-LOCAL', 'ZZ', NULL, 'active', true, 'Path sync proof', now(), $1 || '@local')
                """,
                connection);
            person.Parameters.AddWithValue(employeeId);
            await person.ExecuteNonQueryAsync();
            await using var grant = new NpgsqlCommand(
                "INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), $1, 'employee', now())",
                connection);
            grant.Parameters.AddWithValue(employeeId);
            await grant.ExecuteNonQueryAsync();
        }

        await EnsureActiveAssignmentAsync(employeeId, effective);
        return employeeId;
    }

    private async Task EnsureActiveAssignmentAsync(string employeeId, DateOnly effective)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();

        Guid familyId;
        Guid variantId;
        Guid levelId;
        string levelCode;
        Guid? trackId;
        Guid? versionId;

        await using (var pick = new NpgsqlCommand(
            """
            SELECT v.variant_id, v.role_family_id, lv.role_level_id, lv.level_code,
                   (SELECT role_track_id FROM job_roles.role_track tr
                    WHERE tr.role_family_id = v.role_family_id ORDER BY tr.sort_order LIMIT 1),
                   v.active_version_id
            FROM job_roles.role_variant v
            JOIN skill_language.competency c ON c.competency_id = v.competency_id
            JOIN job_roles.role_level lv ON lv.role_family_id = v.role_family_id
            WHERE c.display_name = 'Data & Analytics'
            ORDER BY lv.rank
            LIMIT 1
            """,
            connection))
        {
            await using var reader = await pick.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            variantId = reader.GetGuid(0);
            familyId = reader.GetGuid(1);
            levelId = reader.GetGuid(2);
            levelCode = reader.GetString(3);
            trackId = reader.IsDBNull(4) ? null : reader.GetGuid(4);
            versionId = reader.IsDBNull(5) ? null : reader.GetGuid(5);
        }

        if (versionId is Guid version)
        {
            await using var promote = new NpgsqlCommand(
                """
                UPDATE job_roles.variant_version
                SET status = 'active', activated_at = now(), effective_from = $2
                WHERE variant_version_id = $1
                """,
                connection);
            promote.Parameters.AddWithValue(version);
            promote.Parameters.AddWithValue(effective);
            await promote.ExecuteNonQueryAsync();
        }

        await using (var insert = new NpgsqlCommand(
            """
            INSERT INTO job_roles.employee_role_assignment (
                assignment_id, employee_id, variant_id, role_level_id, track_id, assignment_type, effective_from, assigned_by, is_provisional, seen_version_id)
            SELECT gen_random_uuid(), $1, $2, $3, $4, 'primary', $5, 'learning-path-proof', false, $6
            WHERE NOT EXISTS (
                SELECT 1 FROM job_roles.employee_role_assignment a
                WHERE a.employee_id = $1 AND a.assignment_type = 'primary' AND a.effective_to IS NULL)
            """,
            connection))
        {
            insert.Parameters.AddWithValue(employeeId);
            insert.Parameters.AddWithValue(variantId);
            insert.Parameters.AddWithValue(levelId);
            insert.Parameters.AddWithValue(trackId is Guid track ? track : DBNull.Value);
            insert.Parameters.AddWithValue(effective);
            insert.Parameters.AddWithValue(versionId is Guid activeVersion ? activeVersion : DBNull.Value);
            await insert.ExecuteNonQueryAsync();
        }
    }

    private async Task<Guid> SeedDoneStepAsync(
        string employeeId,
        string skillCode,
        short fromLevel,
        short toLevel)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();

        Guid pathId;
        await using (var path = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.learning_path (employee_id, kind, status)
            VALUES ($1, 'role', 'active')
            RETURNING id
            """,
            connection))
        {
            path.Parameters.AddWithValue(employeeId);
            pathId = (Guid)(await path.ExecuteScalarAsync())!;
        }

        await using var step = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.learning_path_step (
                learning_path_id, skill_id, from_level, to_level, step_order, status)
            VALUES ($1, $2, $3, $4, 1, 'done_by_employee')
            RETURNING id
            """,
            connection);
        step.Parameters.AddWithValue(pathId);
        step.Parameters.AddWithValue(skillCode);
        step.Parameters.AddWithValue(fromLevel);
        step.Parameters.AddWithValue(toLevel);
        return (Guid)(await step.ExecuteScalarAsync())!;
    }

    private async Task AbandonOpenSessionsAsync(string employeeId)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            UPDATE skill_bank.assessment_session
            SET status = 'abandoned', ended_at = now()
            WHERE employee_id = $1 AND status = 'in_progress'
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<(Guid StepId, IReadOnlyList<string> SubTopicIds)> SeedStepWithLiveLessonAsync(string employeeId)
    {
        var generator = _infrastructure.Api.Services.GetRequiredService<ILessonGenerator>();
        using var lesson = await generator.GenerateDraftAsync("PRG-015", 3, null, CancellationToken.None);

        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();

        Guid pathId;
        await using (var path = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.learning_path (employee_id, kind, status)
            VALUES ($1, 'role', 'active')
            RETURNING id
            """,
            connection))
        {
            path.Parameters.AddWithValue(employeeId);
            pathId = (Guid)(await path.ExecuteScalarAsync())!;
        }

        Guid stepId;
        await using (var step = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.learning_path_step (
                learning_path_id, skill_id, from_level, to_level, step_order, lesson_id, status)
            VALUES ($1, 'PRG-015', 2, 3, 1, $2, 'open')
            RETURNING id
            """,
            connection))
        {
            step.Parameters.AddWithValue(pathId);
            step.Parameters.AddWithValue(lesson.LessonId);
            stepId = (Guid)(await step.ExecuteScalarAsync())!;
        }

        var subTopicIds = lesson.Content.RootElement
            .GetProperty("sub_topics")
            .EnumerateArray()
            .Select(section => section.GetProperty("sub_topic_id").GetString()!)
            .ToList();
        return (stepId, subTopicIds);
    }

    private async Task ClearLessonsAsync(string skill, short level)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        const string filter = "skill_id = $1 AND level = $2";
        await using (var progress = new NpgsqlCommand(
            $"""
            DELETE FROM skill_bank.lesson_progress
            WHERE lesson_id IN (SELECT id FROM skill_bank.lesson WHERE {filter})
            """,
            connection))
        {
            progress.Parameters.AddWithValue(skill);
            progress.Parameters.AddWithValue(level);
            await progress.ExecuteNonQueryAsync();
        }

        await using (var steps = new NpgsqlCommand(
            $"""
            UPDATE skill_bank.learning_path_step
            SET lesson_id = NULL
            WHERE lesson_id IN (SELECT id FROM skill_bank.lesson WHERE {filter})
            """,
            connection))
        {
            steps.Parameters.AddWithValue(skill);
            steps.Parameters.AddWithValue(level);
            await steps.ExecuteNonQueryAsync();
        }

        await using var command = new NpgsqlCommand(
            $"DELETE FROM skill_bank.lesson WHERE {filter}",
            connection);
        command.Parameters.AddWithValue(skill);
        command.Parameters.AddWithValue(level);
        await command.ExecuteNonQueryAsync();
    }

    private async Task ClearLessonExtrasAsync(string skill, short level)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "DELETE FROM skill_bank.lesson_extra WHERE skill_id = $1 AND level = $2",
            connection);
        command.Parameters.AddWithValue(skill);
        command.Parameters.AddWithValue(level);
        await command.ExecuteNonQueryAsync();
    }

    private async Task ClearLessonQuestionsAsync(string employeeId)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "DELETE FROM skill_bank.lesson_question WHERE employee_id = $1",
            connection);
        command.Parameters.AddWithValue(employeeId);
        await command.ExecuteNonQueryAsync();
    }

    private async Task EnsureLessonExtenderAiSkillAsync()
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.ai_skill_version (id, ai_skill_code, version, name, purpose, skill_md_path, released_on, is_current)
            VALUES (
                'lesson-extender@1.0.0',
                'lesson-extender',
                '1.0.0',
                'Lesson extender',
                'Optional lesson extras, section Q&A and where-to-learn-next for the learning path.',
                'docs/plans/learning-path/learning-path-lesson-extender.md',
                DATE '2026-12-17',
                true)
            ON CONFLICT (id) DO NOTHING
            """,
            connection);
        await command.ExecuteNonQueryAsync();
    }

    private async Task EnsureLessonCheckerAiSkillAsync()
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.ai_skill_version (id, ai_skill_code, version, name, purpose, skill_md_path, released_on, is_current)
            VALUES (
                'lesson-checker@1.0.0',
                'lesson-checker',
                '1.0.0',
                'Lesson checker',
                'Checks learning-path lesson JSON before employees see it.',
                'ai_skills/learning-path/learning-path-lesson-checker.md',
                DATE '2026-12-16',
                true)
            ON CONFLICT (id) DO NOTHING
            """,
            connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task InsertLessonAsync(
        NpgsqlConnection connection,
        string skill,
        short level,
        string descriptorId,
        string status,
        string contentJson)
    {
        await using var insert = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status, ai_skill_version_id)
            VALUES ($1, $2, $3, 'Intro', $4::jsonb, $5, 'lesson-writer@1.0.0')
            """,
            connection);
        insert.Parameters.AddWithValue(skill);
        insert.Parameters.AddWithValue(level);
        insert.Parameters.AddWithValue(descriptorId);
        insert.Parameters.AddWithValue(contentJson);
        insert.Parameters.AddWithValue(status);
        await insert.ExecuteNonQueryAsync();
    }

    private async Task<List<LevelTestAnswer>> BuildCorrectAnswersAsync(long attemptId)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT e.id, o.id
            FROM skill_bank.question_exposure e
            JOIN skill_bank.question_option o ON o.question_id = e.question_id AND o.is_correct
            WHERE e.attempt_id = $1
            ORDER BY e.slot_no, o.label
            """,
            connection);
        command.Parameters.AddWithValue(attemptId);
        var answers = new List<LevelTestAnswer>();
        await using var reader = await command.ExecuteReaderAsync();
        long? exposureId = null;
        while (await reader.ReadAsync())
        {
            var currentExposure = reader.GetInt64(0);
            if (exposureId == currentExposure)
                continue;
            exposureId = currentExposure;
            answers.Add(new LevelTestAnswer(currentExposure, [reader.GetString(1)], null));
        }

        return answers;
    }

    private async Task<List<LevelTestAnswer>> BuildWrongAnswersAsync(long attemptId)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT e.id, o.id
            FROM skill_bank.question_exposure e
            JOIN skill_bank.question_option o ON o.question_id = e.question_id AND NOT o.is_correct
            WHERE e.attempt_id = $1
            ORDER BY e.slot_no, o.label
            """,
            connection);
        command.Parameters.AddWithValue(attemptId);
        var answers = new List<LevelTestAnswer>();
        await using var reader = await command.ExecuteReaderAsync();
        long? exposureId = null;
        while (await reader.ReadAsync())
        {
            var currentExposure = reader.GetInt64(0);
            if (exposureId == currentExposure)
                continue;
            exposureId = currentExposure;
            answers.Add(new LevelTestAnswer(currentExposure, [reader.GetString(1)], null));
        }

        return answers;
    }

    private async Task<long> CountEventsAsync(string? employeeId, Guid? stepId, string eventType)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT count(*)
            FROM skill_bank.learning_path_event
            WHERE event_type = $1
              AND ($2::text IS NULL OR employee_id = $2)
              AND ($3::uuid IS NULL OR learning_path_step_id = $3)
            """,
            connection);
        command.Parameters.AddWithValue(eventType);
        command.Parameters.AddWithValue(string.IsNullOrWhiteSpace(employeeId) ? DBNull.Value : employeeId);
        command.Parameters.AddWithValue(stepId is Guid id ? id : DBNull.Value);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    private static async Task<bool> ColumnExistsAsync(NpgsqlConnection connection, string tableName, string columnName)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT EXISTS (
              SELECT 1 FROM information_schema.columns
              WHERE table_schema = 'skill_bank' AND table_name = $1 AND column_name = $2)
            """,
            connection);
        command.Parameters.AddWithValue(tableName);
        command.Parameters.AddWithValue(columnName);
        return (bool)(await command.ExecuteScalarAsync())!;
    }
}