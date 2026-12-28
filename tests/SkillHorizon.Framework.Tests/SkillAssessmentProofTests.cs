using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SkillHorizon.Database;
using SkillHorizon.JobRoles;
using SkillHorizon.SkillAssessment;

namespace SkillHorizon.Framework.Tests;

[Collection(FrameworkCollection.Name)]
public sealed class SkillAssessmentProofTests
{
    private readonly FrameworkInfrastructure _infrastructure;

    public SkillAssessmentProofTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public void Known_item_scores_match_bank_scoring_rules()
    {
        var single = new[]
        {
            new ScoringOption("A", true, null),
            new ScoringOption("B", false, null),
            new ScoringOption("C", false, null),
            new ScoringOption("D", false, null),
        };
        Assert.Equal(1m, QuestionItemScoring.ScoreItem("exact", single, ["A"], 0, false, 0.4m, 0.6m));
        Assert.Equal(0m, QuestionItemScoring.ScoreItem("exact", single, ["B"], 0, false, 0.4m, 0.6m));

        var multi = new[]
        {
            new ScoringOption("A", true, null),
            new ScoringOption("B", true, null),
            new ScoringOption("C", false, null),
            new ScoringOption("D", false, null),
            new ScoringOption("E", false, null),
        };
        Assert.Equal(0.5m, QuestionItemScoring.ScoreItem("partial_credit", multi, ["A"], 0, false, 0.4m, 0.6m));
        Assert.Equal(0m, QuestionItemScoring.ScoreItem("partial_credit", multi, ["C"], 0, false, 0.4m, 0.6m));
        Assert.Equal(1m, QuestionItemScoring.ScoreItem("partial_credit", multi, ["A", "B"], 0, false, 0.4m, 0.6m));
        Assert.Equal(0m, QuestionItemScoring.ScoreItem("partial_credit", multi, ["A", "C"], 0, false, 0.4m, 0.6m));

        var rank = new[]
        {
            new ScoringOption("R1", false, 1),
            new ScoringOption("R2", false, 2),
            new ScoringOption("R3", false, 3),
            new ScoringOption("R4", false, 4),
        };
        Assert.Equal(1m, QuestionItemScoring.ScoreItem("pairwise_order", rank, ["R1", "R2", "R3", "R4"], 0, false, 0.4m, 0.6m));
        Assert.Equal(0m, QuestionItemScoring.ScoreItem("pairwise_order", rank, ["R4", "R3", "R2", "R1"], 0, false, 0.4m, 0.6m));

        Assert.Equal(1m, QuestionItemScoring.ScoreItem("choice_plus_rubric", single, ["A"], 0, false, 0.4m, 0.6m));
        Assert.Equal(1m, QuestionItemScoring.ScoreItem("choice_plus_rubric", single, ["A"], 1m, true, 0.4m, 0.6m));
        Assert.Equal(0.52m, QuestionItemScoring.ScoreItem("choice_plus_rubric", single, ["A"], 0.2m, true, 0.4m, 0.6m));
    }

    [Fact]
    public void Gap_rules_honor_choice_groups_and_benchmark_core_only()
    {
        var rows = new[]
        {
            new SkillGapInput("A", 4, 4, true, null, ProgressStatus.AtTarget),
            new SkillGapInput("B", 3, 1, true, null, ProgressStatus.Gap),
            new SkillGapInput("C", 3, 3, true, "pick-1", ProgressStatus.AtTarget),
            new SkillGapInput("D", 3, 1, true, "pick-1", ProgressStatus.Gap),
            new SkillGapInput("E", 2, 0, false, null, ProgressStatus.Gap),
            new SkillGapInput("Z", 2, 0, true, null, ProgressStatus.NotAssessable),
        };
        Assert.False(EmployeeSkillGapRules.BenchmarkAchieved(rows));
        var gaps = EmployeeSkillGapRules.ListGaps(rows);
        Assert.DoesNotContain(gaps, row => row.SkillCode == "D");
        Assert.DoesNotContain(gaps, row => row.SkillCode == "Z");
        Assert.Contains(gaps, row => row.SkillCode == "B");
        Assert.Equal(2, gaps.Count);

        var benchmarkReady = new[]
        {
            new SkillGapInput("A", 4, 4, true, null, ProgressStatus.AtTarget),
            new SkillGapInput("C", 3, 2, true, "pick-1", ProgressStatus.Gap),
            new SkillGapInput("D", 3, 3, true, "pick-1", ProgressStatus.AtTarget),
        };
        Assert.True(EmployeeSkillGapRules.BenchmarkAchieved(benchmarkReady));
        Assert.Empty(EmployeeSkillGapRules.ListGaps(benchmarkReady));
    }

    [Fact]
    public void Adaptive_sitting_moves_levels_and_stops_on_plan_rules()
    {
        Assert.Equal(4, AdaptiveSittingRules.NextLevelAfter(3, passed: true));
        Assert.Equal(2, AdaptiveSittingRules.NextLevelAfter(3, passed: false));
        Assert.Null(AdaptiveSittingRules.NextLevelAfter(5, passed: true));
        Assert.Null(AdaptiveSittingRules.NextLevelAfter(1, passed: false));

        var boundary = new List<LevelTestResult>
        {
            new(3, true),
            new(4, false),
        };
        var (stopBoundary, reasonBoundary) = AdaptiveSittingRules.ShouldStop(boundary);
        Assert.True(stopBoundary);
        Assert.Equal("boundary", reasonBoundary);

        var l5Pass = new List<LevelTestResult> { new(5, true) };
        Assert.Equal(("l5_passed", true), (AdaptiveSittingRules.ShouldStop(l5Pass).Reason, AdaptiveSittingRules.ShouldStop(l5Pass).Stop));

        var l1Fail = new List<LevelTestResult> { new(1, false) };
        Assert.Equal("l1_failed", AdaptiveSittingRules.ShouldStop(l1Fail).Reason);

        var threeTests = new List<LevelTestResult>
        {
            new(3, true),
            new(4, true),
            new(5, false),
        };
        Assert.Equal("max_tests", AdaptiveSittingRules.ShouldStop(threeTests).Reason);

        var keepsGoing = new List<LevelTestResult> { new(3, false) };
        Assert.False(AdaptiveSittingRules.ShouldStop(keepsGoing).Stop);
    }

    [Fact]
    public void Verified_level_is_highest_passed_or_keeps_prior_on_failed_retake()
    {
        Assert.Equal(3, VerifiedLevelRules.Compute(
            [new LevelTestResult(3, true), new LevelTestResult(4, false)],
            0,
            SessionKind.Initial));
        Assert.Equal(0, VerifiedLevelRules.Compute(
            [new LevelTestResult(2, false)],
            0,
            SessionKind.Initial));
        Assert.Equal(3, VerifiedLevelRules.Compute(
            [new LevelTestResult(4, false)],
            3,
            SessionKind.Retake));
        Assert.Equal(4, VerifiedLevelRules.Compute(
            [new LevelTestResult(4, true)],
            3,
            SessionKind.Retake));
    }

    [Fact]
    public async Task Runtime_schema_links_session_attempt_and_progress()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);

        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using (var exists = new NpgsqlCommand(
            """
            SELECT EXISTS (
              SELECT 1 FROM information_schema.columns
              WHERE table_schema = 'skill_bank' AND table_name = 'assessment_attempt' AND column_name = 'session_id')
            """,
            connection))
        {
            Assert.True((bool)(await exists.ExecuteScalarAsync())!);
        }

        await using var setup = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.assessment_session (employee_id, skill_id, kind, start_level, status)
            VALUES ('person-single', 'PRG-015', 'initial', 3, 'in_progress')
            RETURNING id
            """,
            connection);
        var sessionId = (long)(await setup.ExecuteScalarAsync())!;

        await using var attempt = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.assessment_attempt (employee_id, skill_id, blueprint_id, level_tested, session_id, outcome)
            VALUES ('person-single', 'PRG-015', 'PRG-015-L3-BP1', 3, $1, 'in_progress')
            RETURNING id
            """,
            connection);
        attempt.Parameters.AddWithValue(sessionId);
        var attemptId = (long)(await attempt.ExecuteScalarAsync())!;

        await using var progress = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.employee_skill_progress (employee_id, skill_id, target_level, status)
            VALUES ('person-single', 'PRG-015', 4, 'not_tested')
            ON CONFLICT (employee_id, skill_id) DO UPDATE SET target_level = EXCLUDED.target_level
            """,
            connection);
        await progress.ExecuteNonQueryAsync();

        await using var exposure = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.question_exposure (attempt_id, employee_id, question_id, is_scored, grading_status)
            VALUES ($1, 'person-single', 'PRG-015-L5-Q01', true, 'pending')
            """,
            connection);
        exposure.Parameters.AddWithValue(attemptId);
        await exposure.ExecuteNonQueryAsync();

        await using var check = new NpgsqlCommand(
            "SELECT session_id FROM skill_bank.assessment_attempt WHERE id = $1",
            connection);
        check.Parameters.AddWithValue(attemptId);
        Assert.Equal(sessionId, (long)(await check.ExecuteScalarAsync())!);
    }

    [Fact]
    public async Task Start_session_allows_retake_while_legacy_cooldown_set_and_duplicate_open()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var sittings = _infrastructure.Api.Services.GetRequiredService<IAssessmentSitting>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);
        await AbandonOpenSessionsAsync(employeeId);

        const string skillInBank = "PRG-015";
        var started = await sittings.StartInitialAsync(employeeId, skillInBank, today, "primary", CancellationToken.None);
        Assert.Equal("in_progress", started.Status);
        Assert.InRange(started.StartLevel, 1, 5);

        var resumed = await sittings.StartInitialAsync(employeeId, skillInBank, today, "primary", CancellationToken.None);
        Assert.Equal(started.SessionId, resumed.SessionId);
        Assert.True(resumed.Resumed);

        var roleSkills = await _infrastructure.Api.Services.GetRequiredService<IRoleSkillTargets>()
            .ListForEmployeeAsync(employeeId, today, "primary", CancellationToken.None);
        var notBank = await FindSkillWithoutDescriptorOrBankAsync(roleSkills.Skills.Select(s => s.SkillCode).ToArray());
        if (notBank is not null)
        {
            var notAssessable = await Assert.ThrowsAsync<SkillAssessmentException>(() =>
                sittings.StartInitialAsync(employeeId, notBank, today, "primary", CancellationToken.None));
            Assert.Equal("not_assessable", notAssessable.Code);
        }

        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using (var cooldown = new NpgsqlCommand(
            """
            UPDATE skill_bank.employee_skill_progress
            SET cooldown_until = now() + interval '14 days', status = 'gap'
            WHERE employee_id = $1 AND skill_id = $2
            """,
            connection))
        {
            cooldown.Parameters.AddWithValue(employeeId);
            cooldown.Parameters.AddWithValue("PRG-031");
            await cooldown.ExecuteNonQueryAsync();
        }
        await using (var close = new NpgsqlCommand(
            "UPDATE skill_bank.assessment_session SET status = 'completed', ended_at = now() WHERE id = $1",
            connection))
        {
            close.Parameters.AddWithValue(started.SessionId);
            await close.ExecuteNonQueryAsync();
        }

        if (roleSkills.Skills.Any(skill => skill.SkillCode == "PRG-031"))
        {
            var retake = await sittings.StartInitialAsync(employeeId, "PRG-031", today, "primary", CancellationToken.None);
            Assert.Equal("in_progress", retake.Status);
            Assert.False(retake.Resumed);
        }
    }

    [Fact]
    public async Task Retake_pass_writes_notice_and_raises_verified_level()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var sittings = _infrastructure.Api.Services.GetRequiredService<IAssessmentSitting>();
        var draw = _infrastructure.Api.Services.GetRequiredService<ILevelTestDraw>();
        var scoring = _infrastructure.Api.Services.GetRequiredService<ILevelTestScoring>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        const string skillCode = "PRG-015";
        var stepId = Guid.Parse("11111111-1111-1111-1111-111111111101");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);
        await AbandonOpenSessionsAsync(employeeId);

        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var seed = new NpgsqlCommand(
                """
                UPDATE skill_bank.employee_skill_progress
                SET verified_level = 1, gap = target_level - 1, status = 'gap', cooldown_until = NULL
                WHERE employee_id = $1 AND skill_id = $2
                """,
                connection);
            seed.Parameters.AddWithValue(employeeId);
            seed.Parameters.AddWithValue(skillCode);
            await seed.ExecuteNonQueryAsync();
        }

        var session = await sittings.StartRetakeAsync(
            employeeId, skillCode, stepId, levelToTest: 2, today, "primary", CancellationToken.None);
        Assert.Equal("retake", session.Kind);
        Assert.Equal(2, session.StartLevel);

        var drawn = await draw.DrawAsync(session.SessionId, employeeId, 2, CancellationToken.None);
        var answers = await BuildCorrectAnswersAsync(drawn.AttemptId);
        var submitted = await scoring.SubmitAsync(session.SessionId, drawn.AttemptId, employeeId, answers, CancellationToken.None);

        Assert.Equal("completed", submitted.SessionStatus);
        Assert.Equal("retake_passed", submitted.StopReason);
        Assert.Equal(2, submitted.SessionVerifiedLevel);
        Assert.NotNull(submitted.ResultNotice);
        Assert.Equal(stepId, submitted.ResultNotice!.LearningPathStepId);
        Assert.True(submitted.ResultNotice.Passed);

        await using var verify = new NpgsqlConnection(_infrastructure.DomainConnection);
        await verify.OpenAsync();
        await using (var progressRow = new NpgsqlCommand(
            "SELECT verified_level, cooldown_until FROM skill_bank.employee_skill_progress WHERE employee_id = $1 AND skill_id = $2",
            verify))
        {
            progressRow.Parameters.AddWithValue(employeeId);
            progressRow.Parameters.AddWithValue(skillCode);
            await using var reader = await progressRow.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.Equal(2, reader.GetInt16(0));
            Assert.True(reader.IsDBNull(1));
        }
    }

    [Fact]
    public async Task Retake_fail_keeps_verified_level_without_cooldown_and_marks_timeline_retake_pending()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var sittings = _infrastructure.Api.Services.GetRequiredService<IAssessmentSitting>();
        var draw = _infrastructure.Api.Services.GetRequiredService<ILevelTestDraw>();
        var scoring = _infrastructure.Api.Services.GetRequiredService<ILevelTestScoring>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        const string skillCode = "PRG-015";
        var stepId = Guid.Parse("11111111-1111-1111-1111-111111111102");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);
        await AbandonOpenSessionsAsync(employeeId);

        const short priorVerified = 2;
        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using (var seed = new NpgsqlCommand(
                """
                UPDATE skill_bank.employee_skill_progress
                SET verified_level = $3, gap = target_level - $3, status = 'gap', cooldown_until = NULL
                WHERE employee_id = $1 AND skill_id = $2
                """,
                connection))
            {
                seed.Parameters.AddWithValue(employeeId);
                seed.Parameters.AddWithValue(skillCode);
                seed.Parameters.AddWithValue(priorVerified);
                await seed.ExecuteNonQueryAsync();
            }

            await using (var assessed = new NpgsqlCommand(
                """
                INSERT INTO job_roles.person_skill_level (
                    person_skill_level_id, employee_id, skill_id, current_level, source, assessed_on)
                SELECT gen_random_uuid(), $1, s.skill_id, $3, 'assessment', $4
                FROM skill_language.skill s
                WHERE s.public_code = $2
                ON CONFLICT ON CONSTRAINT person_skill_level_once
                DO UPDATE SET current_level = EXCLUDED.current_level, created_at = now()
                """,
                connection))
            {
                assessed.Parameters.AddWithValue(employeeId);
                assessed.Parameters.AddWithValue(skillCode);
                assessed.Parameters.AddWithValue(priorVerified);
                assessed.Parameters.AddWithValue(today);
                await assessed.ExecuteNonQueryAsync();
            }
        }

        var session = await sittings.StartRetakeAsync(
            employeeId, skillCode, stepId, levelToTest: 3, today, "primary", CancellationToken.None);
        var drawn = await draw.DrawAsync(session.SessionId, employeeId, 3, CancellationToken.None);
        var submitted = await scoring.SubmitAsync(
            session.SessionId,
            drawn.AttemptId,
            employeeId,
            await BuildWrongAnswersAsync(drawn.AttemptId),
            CancellationToken.None);

        Assert.Equal("completed", submitted.SessionStatus);
        Assert.Equal("retake_failed", submitted.StopReason);
        Assert.Equal(priorVerified, submitted.SessionVerifiedLevel);
        Assert.NotNull(submitted.ResultNotice);
        Assert.False(submitted.ResultNotice!.Passed);

        await using var verify = new NpgsqlConnection(_infrastructure.DomainConnection);
        await verify.OpenAsync();
        await using var progressRow = new NpgsqlCommand(
            "SELECT verified_level, cooldown_until FROM skill_bank.employee_skill_progress WHERE employee_id = $1 AND skill_id = $2",
            verify);
        progressRow.Parameters.AddWithValue(employeeId);
        progressRow.Parameters.AddWithValue(skillCode);
        await using (var reader = await progressRow.ExecuteReaderAsync())
        {
            Assert.True(await reader.ReadAsync());
            Assert.Equal(priorVerified, reader.GetInt16(0));
            Assert.True(reader.IsDBNull(1));
        }

        await using var timeline = new NpgsqlCommand(
            """
            SELECT status, missed_sub_topics::text, soft_retake_start_day
            FROM job_roles.role_assignment_skill_progress p
            JOIN job_roles.employee_role_assignment a ON a.assignment_id = p.assignment_id
            WHERE a.employee_id = $1 AND p.skill_code = $2
            """,
            verify);
        timeline.Parameters.AddWithValue(employeeId);
        timeline.Parameters.AddWithValue(skillCode);
        await using var timelineReader = await timeline.ExecuteReaderAsync();
        Assert.True(await timelineReader.ReadAsync());
        Assert.Equal("retake_pending", timelineReader.GetString(0));
        Assert.NotEqual("[]", timelineReader.GetString(1));
        Assert.False(timelineReader.IsDBNull(2));
    }

    [Fact]
    public async Task Start_session_resumes_within_24_hours_and_abandons_after()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var sittings = _infrastructure.Api.Services.GetRequiredService<IAssessmentSitting>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        const string skillCode = "PRG-015";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);
        await AbandonOpenSessionsAsync(employeeId);

        var first = await sittings.StartInitialAsync(employeeId, skillCode, today, "primary", CancellationToken.None);
        var within = await sittings.StartInitialAsync(employeeId, skillCode, today, "primary", CancellationToken.None);
        Assert.Equal(first.SessionId, within.SessionId);
        Assert.True(within.Resumed);

        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using (var age = new NpgsqlCommand(
            """
            UPDATE skill_bank.assessment_session
            SET started_at = now() - interval '25 hours'
            WHERE id = $1
            """,
            connection))
        {
            age.Parameters.AddWithValue(first.SessionId);
            await age.ExecuteNonQueryAsync();
        }

        var afterStale = await sittings.StartInitialAsync(employeeId, skillCode, today, "primary", CancellationToken.None);
        Assert.NotEqual(first.SessionId, afterStale.SessionId);
        Assert.False(afterStale.Resumed);

        await using (var oldStatus = new NpgsqlCommand(
            "SELECT status FROM skill_bank.assessment_session WHERE id = $1",
            connection))
        {
            oldStatus.Parameters.AddWithValue(first.SessionId);
            Assert.Equal("abandoned", (string)(await oldStatus.ExecuteScalarAsync())!);
        }
    }

    [Fact]
    public async Task Level_test_draw_marks_limited_pool_when_reusing_prior_exposure()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var sittings = _infrastructure.Api.Services.GetRequiredService<IAssessmentSitting>();
        var draw = _infrastructure.Api.Services.GetRequiredService<ILevelTestDraw>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        const string skillCode = "PRG-015";
        const int level = 1;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);
        await AbandonOpenSessionsAsync(employeeId);
        await SeedPriorExposuresForSkillLevelAsync(employeeId, skillCode, level);

        var session = await sittings.StartInitialAsync(employeeId, skillCode, today, "primary", CancellationToken.None);
        var drawn = await draw.DrawAsync(session.SessionId, employeeId, level, CancellationToken.None);
        Assert.True(drawn.LimitedPool);
        Assert.NotEmpty(drawn.Questions);
    }

    [Fact(Skip = "Part 1 defers session time limits; time_limit_seconds is not enforced yet.")]
    public void Sitting_timeout_not_enforced_in_part_one()
    {
    }

    [Fact]
    public async Task Level_test_draw_fills_blueprint_without_repeats()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var sittings = _infrastructure.Api.Services.GetRequiredService<IAssessmentSitting>();
        var draw = _infrastructure.Api.Services.GetRequiredService<ILevelTestDraw>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);
        await AbandonOpenSessionsAsync(employeeId);

        var session = await sittings.StartInitialAsync(employeeId, "PRG-015", today, "primary", CancellationToken.None);
        var level = session.StartLevel;
        var result = await draw.DrawAsync(session.SessionId, employeeId, level, CancellationToken.None);

        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        short expectedCount;
        await using (var slots = new NpgsqlCommand(
            "SELECT question_count FROM skill_bank.test_blueprint WHERE id = $1",
            connection))
        {
            slots.Parameters.AddWithValue(result.BlueprintId);
            expectedCount = (short)(await slots.ExecuteScalarAsync())!;
        }

        Assert.Equal(expectedCount, result.Questions.Count);
        Assert.Equal(expectedCount, result.Questions.Select(q => q.QuestionId).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(expectedCount, result.Questions.Select(q => q.SlotNo).Distinct().Count());

        await using (var families = new NpgsqlCommand(
            """
            SELECT count(DISTINCT q.question_family_id), count(DISTINCT q.question_family_id)
            FROM skill_bank.question_exposure e
            JOIN skill_bank.question q ON q.id = e.question_id
            WHERE e.attempt_id = $1
            """,
            connection))
        {
            families.Parameters.AddWithValue(result.AttemptId);
            await using var reader = await families.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.Equal(reader.GetInt64(0), reader.GetInt64(1));
        }

        var l5 = result.Questions.Where(q =>
            string.Equals(q.ResponseFormat, "choice_with_justification", StringComparison.Ordinal)).ToList();
        if (l5.Count > 0)
        {
            await using var grading = new NpgsqlCommand(
                "SELECT grading_status FROM skill_bank.question_exposure WHERE attempt_id = $1 AND question_id = $2",
                connection);
            grading.Parameters.AddWithValue(result.AttemptId);
            grading.Parameters.AddWithValue(l5[0].QuestionId);
            Assert.Equal(GradingStatus.Pending, (string)(await grading.ExecuteScalarAsync())!);
        }
    }

    [Fact]
    public async Task Submit_level_test_scores_answers_and_sets_pass_fail()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var sittings = _infrastructure.Api.Services.GetRequiredService<IAssessmentSitting>();
        var draw = _infrastructure.Api.Services.GetRequiredService<ILevelTestDraw>();
        var scoring = _infrastructure.Api.Services.GetRequiredService<ILevelTestScoring>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);
        await AbandonOpenSessionsAsync(employeeId);

        var session = await sittings.StartInitialAsync(employeeId, "PRG-015", today, "primary", CancellationToken.None);
        var result = await draw.DrawAsync(session.SessionId, employeeId, 1, CancellationToken.None);
        Assert.True(result.Questions.Count > 0);

        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        var answers = new List<LevelTestAnswer>();
        foreach (var slot in result.Questions)
        {
            await using var correct = new NpgsqlCommand(
                """
                SELECT e.id, o.id
                FROM skill_bank.question_exposure e
                JOIN skill_bank.question_option o ON o.question_id = e.question_id AND o.is_correct
                WHERE e.attempt_id = $1 AND e.question_id = $2
                ORDER BY o.label
                LIMIT 1
                """,
                connection);
            correct.Parameters.AddWithValue(result.AttemptId);
            correct.Parameters.AddWithValue(slot.QuestionId);
            await using var reader = await correct.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            answers.Add(new LevelTestAnswer(reader.GetInt64(0), [reader.GetString(1)], null));
        }

        var submitted = await scoring.SubmitAsync(session.SessionId, result.AttemptId, employeeId, answers, CancellationToken.None);
        Assert.True(submitted.Passed);
        Assert.Equal("passed", submitted.Outcome);
        Assert.Equal(100m, submitted.ScorePercent);
        Assert.Equal(70, submitted.PassMarkPercent);
        Assert.Equal("in_progress", submitted.SessionStatus);
        Assert.Equal(1, submitted.LevelTestsCount);
        Assert.Equal(2, submitted.NextLevel);
        Assert.Null(submitted.StopReason);
        Assert.Equal(1, submitted.SessionVerifiedLevel);

        await using (var attempt = new NpgsqlCommand(
            "SELECT outcome, score_percent FROM skill_bank.assessment_attempt WHERE id = $1",
            connection))
        {
            attempt.Parameters.AddWithValue(result.AttemptId);
            await using var reader = await attempt.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.Equal("passed", reader.GetString(0));
            Assert.Equal(100m, reader.GetDecimal(1));
        }
    }

    [Fact]
    public async Task Completed_sitting_stores_assessment_level_without_cooldown_on_fail_at_target()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var sittings = _infrastructure.Api.Services.GetRequiredService<IAssessmentSitting>();
        var draw = _infrastructure.Api.Services.GetRequiredService<ILevelTestDraw>();
        var scoring = _infrastructure.Api.Services.GetRequiredService<ILevelTestScoring>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        const string skillCode = "PRG-015";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        var synced = await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);
        var target = synced.First(row => row.SkillCode == skillCode).TargetLevel;
        await AbandonOpenSessionsAsync(employeeId);

        var session = await sittings.StartInitialAsync(employeeId, skillCode, today, "primary", CancellationToken.None);
        LevelTestSubmitResult? last = null;
        var level = session.StartLevel;
        for (var step = 0; step < 6; step++)
        {
            var drawn = await draw.DrawAsync(session.SessionId, employeeId, level, CancellationToken.None);
            last = await scoring.SubmitAsync(
                session.SessionId,
                drawn.AttemptId,
                employeeId,
                await BuildWrongAnswersAsync(drawn.AttemptId),
                CancellationToken.None);
            if (string.Equals(last.SessionStatus, "completed", StringComparison.Ordinal))
                break;
            Assert.NotNull(last.NextLevel);
            level = last.NextLevel.Value;
        }

        Assert.NotNull(last);
        Assert.Equal("completed", last.SessionStatus);
        Assert.Equal("l1_failed", last.StopReason);
        Assert.Equal(0, last.SessionVerifiedLevel);

        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using (var levelRow = new NpgsqlCommand(
            """
            SELECT p.current_level
            FROM job_roles.person_skill_level p
            JOIN skill_language.skill s ON s.skill_id = p.skill_id
            WHERE p.employee_id = $1 AND s.public_code = $2 AND p.source = 'assessment'
            ORDER BY p.assessed_on DESC, p.created_at DESC
            LIMIT 1
            """,
            connection))
        {
            levelRow.Parameters.AddWithValue(employeeId);
            levelRow.Parameters.AddWithValue(skillCode);
            Assert.Equal(0, (short)(await levelRow.ExecuteScalarAsync())!);
        }

        await using (var progressRow = new NpgsqlCommand(
            """
            SELECT verified_level, gap, status, cooldown_until, last_session_id
            FROM skill_bank.employee_skill_progress
            WHERE employee_id = $1 AND skill_id = $2
            """,
            connection))
        {
            progressRow.Parameters.AddWithValue(employeeId);
            progressRow.Parameters.AddWithValue(skillCode);
            await using var reader = await progressRow.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.Equal(0, reader.GetInt16(0));
            Assert.Equal(target, reader.GetInt16(1));
            Assert.Equal(ProgressStatus.Gap, reader.GetString(2));
            Assert.True(reader.IsDBNull(3));
            Assert.Equal(session.SessionId, reader.GetInt64(4));
        }

        await using (var timelineRow = new NpgsqlCommand(
            """
            SELECT status FROM job_roles.role_assignment_skill_progress p
            JOIN job_roles.employee_role_assignment a ON a.assignment_id = p.assignment_id
            WHERE a.employee_id = $1 AND p.skill_code = $2
            """,
            connection))
        {
            timelineRow.Parameters.AddWithValue(employeeId);
            timelineRow.Parameters.AddWithValue(skillCode);
            Assert.Equal("retake_pending", (string)(await timelineRow.ExecuteScalarAsync())!);
        }
    }

    private async Task SeedPriorExposuresForSkillLevelAsync(string employeeId, string skillCode, int level)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var attempt = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.assessment_attempt (
                employee_id, skill_id, blueprint_id, level_tested, outcome)
            VALUES (
                $1, $2,
                (SELECT id FROM skill_bank.test_blueprint WHERE skill_id = $2 AND level = $3 AND is_active LIMIT 1),
                $3, 'abandoned')
            RETURNING id
            """,
            connection);
        attempt.Parameters.AddWithValue(employeeId);
        attempt.Parameters.AddWithValue(skillCode);
        attempt.Parameters.AddWithValue((short)level);
        var attemptId = (long)(await attempt.ExecuteScalarAsync())!;

        await using var questions = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.question_exposure (attempt_id, employee_id, question_id, is_scored)
            SELECT $1, $2, q.id, true
            FROM skill_bank.question q
            WHERE q.skill_id = $3 AND q.level = $4 AND q.status = 'active' AND q.is_scored
            """,
            connection);
        questions.Parameters.AddWithValue(attemptId);
        questions.Parameters.AddWithValue(employeeId);
        questions.Parameters.AddWithValue(skillCode);
        questions.Parameters.AddWithValue((short)level);
        await questions.ExecuteNonQueryAsync();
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

    private async Task AbandonOpenSessionsAsync(string employeeId)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using (var cleanup = new NpgsqlCommand(
            """
            UPDATE skill_bank.assessment_session
            SET status = 'abandoned', ended_at = now()
            WHERE employee_id = $1 AND status = 'in_progress'
            """,
            connection))
        {
            cleanup.Parameters.AddWithValue(employeeId);
            await cleanup.ExecuteNonQueryAsync();
        }

        await using (var clearCooldown = new NpgsqlCommand(
            """
            UPDATE skill_bank.employee_skill_progress
            SET cooldown_until = NULL
            WHERE employee_id = $1 AND cooldown_until IS NOT NULL
            """,
            connection))
        {
            clearCooldown.Parameters.AddWithValue(employeeId);
            await clearCooldown.ExecuteNonQueryAsync();
        }
    }

    [Fact]
    public async Task Session_result_loads_after_completed_sitting()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var sittings = _infrastructure.Api.Services.GetRequiredService<IAssessmentSitting>();
        var draw = _infrastructure.Api.Services.GetRequiredService<ILevelTestDraw>();
        var scoring = _infrastructure.Api.Services.GetRequiredService<ILevelTestScoring>();
        var results = _infrastructure.Api.Services.GetRequiredService<IAssessmentSessionResultView>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        const string skillCode = "PRG-015";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);
        await AbandonOpenSessionsAsync(employeeId);

        var session = await sittings.StartInitialAsync(employeeId, skillCode, today, "primary", CancellationToken.None);
        LevelTestSubmitResult? last = null;
        var level = session.StartLevel;
        for (var step = 0; step < 6; step++)
        {
            var drawn = await draw.DrawAsync(session.SessionId, employeeId, level, CancellationToken.None);
            last = await scoring.SubmitAsync(
                session.SessionId,
                drawn.AttemptId,
                employeeId,
                await BuildWrongAnswersAsync(drawn.AttemptId),
                CancellationToken.None);
            if (string.Equals(last.SessionStatus, "completed", StringComparison.Ordinal))
                break;
            Assert.NotNull(last.NextLevel);
            level = last.NextLevel.Value;
        }

        Assert.NotNull(last);
        Assert.Equal("completed", last.SessionStatus);

        var screen = await results.LoadAsync(session.SessionId, employeeId, CancellationToken.None);
        Assert.Equal(session.SessionId, screen.SessionId);
        Assert.Equal(skillCode, screen.SkillCode);
        Assert.False(string.IsNullOrWhiteSpace(screen.SkillName));
        Assert.NotEmpty(screen.Levels);
        Assert.False(screen.L5PendingGrading);
        Assert.True(screen.ResultSaved);
        Assert.All(screen.Levels, row => Assert.True(row.QuestionCount > 0));

        await Assert.ThrowsAsync<SkillAssessmentException>(() =>
            results.LoadAsync(session.SessionId, "person-other", CancellationToken.None));
    }

    [Fact]
    public async Task Level_test_screen_loads_drawn_questions_without_scoring_fields()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var sittings = _infrastructure.Api.Services.GetRequiredService<IAssessmentSitting>();
        var draw = _infrastructure.Api.Services.GetRequiredService<ILevelTestDraw>();
        var player = _infrastructure.Api.Services.GetRequiredService<ILevelTestPlayer>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);
        await AbandonOpenSessionsAsync(employeeId);

        var session = await sittings.StartInitialAsync(employeeId, "PRG-015", today, "primary", CancellationToken.None);
        await draw.DrawAsync(session.SessionId, employeeId, session.StartLevel, CancellationToken.None);

        var view = await player.LoadAsync(session.SessionId, employeeId, CancellationToken.None);
        Assert.NotNull(view.ActiveAttempt);
        Assert.NotEmpty(view.ActiveAttempt!.Questions);
        Assert.All(view.ActiveAttempt.Questions, q =>
        {
            Assert.False(string.IsNullOrWhiteSpace(q.Stem));
            Assert.NotEmpty(q.Options);
            Assert.All(q.Options, o => Assert.False(o.Text.Contains("is_correct", StringComparison.OrdinalIgnoreCase)));
        });
        Assert.InRange(view.ActiveAttempt.SecondsLeft, 0, view.ActiveAttempt.TimeLimitSeconds);
    }

    [Fact]
    public async Task Assessment_intro_loads_blueprints_for_first_role_skill()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var mySkills = _infrastructure.Api.Services.GetRequiredService<IEmployeeMySkills>();
        var intro = _infrastructure.Api.Services.GetRequiredService<IAssessmentIntro>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await AbandonOpenSessionsAsync(employeeId);

        var skills = await mySkills.LoadAsync(employeeId, today, "primary", CancellationToken.None);
        var skillCode = skills.RoleSkills.First(row => row.Status != ProgressStatus.NotAssessable).SkillCode;

        var view = await intro.LoadAsync(employeeId, skillCode, null, today, "primary", CancellationToken.None);
        Assert.Equal("assessment", view.Mode);
        Assert.NotEmpty(view.LikelyLevels);
        Assert.InRange(view.LikelyLevels.Count, 1, 3);
        Assert.All(view.LikelyLevels, row => Assert.True(row.QuestionCount > 0));
        Assert.Equal("none", view.Block.Kind);
    }

    [Fact]
    public async Task My_skills_view_lists_role_rows_and_core_counts()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var mySkills = _infrastructure.Api.Services.GetRequiredService<IEmployeeMySkills>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);

        var view = await mySkills.LoadAsync(employeeId, today, "primary", CancellationToken.None);
        Assert.NotEmpty(view.RoleSkills);
        Assert.Empty(view.AddedSkills);
        Assert.NotNull(view.RoleTitle);
        Assert.True(view.RoleTitle!.Length > 0);
        Assert.InRange(view.CoreAtTarget, 0, view.CoreAssessable);
        Assert.Equal(view.CoreAssessable, view.RoleSkills.Count(row => row.IsCore && row.Status != ProgressStatus.NotAssessable));
    }

    [Fact]
    public async Task Gaps_endpoint_lists_assessable_gaps_and_benchmark_flag()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var gaps = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillGaps>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);
        await AbandonOpenSessionsAsync(employeeId);

        var result = await gaps.ListForEmployeeAsync(employeeId, CancellationToken.None);
        Assert.False(result.BenchmarkAchieved);
        Assert.NotEmpty(result.Gaps);
        Assert.DoesNotContain(result.Gaps, row => row.Status == ProgressStatus.NotAssessable);
        Assert.All(result.Gaps, row => Assert.True(row.Gap > 0));
    }

    [Fact]
    public async Task Sync_progress_matches_role_skills_and_marks_non_bank()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var targets = _infrastructure.Api.Services.GetRequiredService<IRoleSkillTargets>();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        await EnsureCompetencyAsync();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);

        var roleSkills = await targets.ListForEmployeeAsync(employeeId, today, "primary", CancellationToken.None);
        var rows = await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);

        Assert.Equal(roleSkills.Skills.Count, rows.Count);
        Assert.Equal(
            roleSkills.Skills.Select(skill => skill.SkillCode).OrderBy(code => code, StringComparer.Ordinal),
            rows.Select(row => row.SkillCode).OrderBy(code => code, StringComparer.Ordinal));

        var bankSkills = await AssessableSkillCodesAsync(roleSkills.Skills.Select(skill => skill.SkillCode).ToArray());
        foreach (var row in rows)
        {
            if (bankSkills.Contains(row.SkillCode))
                Assert.NotEqual(ProgressStatus.NotAssessable, row.Status);
            else
                Assert.Equal(ProgressStatus.NotAssessable, row.Status);
        }

        var dbCount = await CountAsync(
            $"SELECT count(*) FROM skill_bank.employee_skill_progress WHERE employee_id = '{employeeId}'");
        Assert.Equal(roleSkills.Skills.Count, dbCount);
    }

    [Fact]
    public async Task Role_skill_targets_match_readiness_for_seeded_assignment()
    {
        await EnsureSkillLanguageSeedAsync().ConfigureAwait(false);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var targets = _infrastructure.Api.Services.GetRequiredService<IRoleSkillTargets>();
        await EnsureCompetencyAsync().ConfigureAwait(false);
        await roles.SeedAsync(CancellationToken.None).ConfigureAwait(false);

        const string employeeId = "person-single";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var assignment = await EnsureActiveAssignmentAsync(employeeId, today).ConfigureAwait(false);

        var detail = await roles.GetAsync(assignment.FamilyId, CancellationToken.None).ConfigureAwait(false);
        var variant = detail.Variants.Single(v => v.Id == assignment.VariantId);

        var targetView = await targets.ListForEmployeeAsync(employeeId, today, "primary", CancellationToken.None).ConfigureAwait(false);
        var readiness = await roles.ReadinessAsync(employeeId, today, "primary", "person-ld", "learning_and_development", CancellationToken.None).ConfigureAwait(false);

        Assert.Equal(readiness.Role, targetView.RoleName);
        Assert.Equal(readiness.Level, targetView.LevelCode);
        var expected = readiness.Skills
            .OrderBy(skill => skill.SkillId, StringComparer.Ordinal)
            .Select(skill => (skill.SkillId, skill.Target))
            .ToList();
        var actual = targetView.Skills
            .OrderBy(skill => skill.SkillCode, StringComparer.Ordinal)
            .Select(skill => (skill.SkillCode, skill.TargetLevel))
            .ToList();
        Assert.Equal(expected, actual);
    }

    private async Task<(Guid FamilyId, Guid VariantId, string LevelCode)> EnsureActiveAssignmentAsync(string employeeId, DateOnly effective)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync().ConfigureAwait(false);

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
            await using var reader = await pick.ExecuteReaderAsync().ConfigureAwait(false);
            Assert.True(await reader.ReadAsync().ConfigureAwait(false));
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
            await promote.ExecuteNonQueryAsync().ConfigureAwait(false);
        }

        await using (var insert = new NpgsqlCommand(
            """
            INSERT INTO job_roles.employee_role_assignment (
                assignment_id, employee_id, variant_id, role_level_id, track_id, assignment_type, effective_from, assigned_by, is_provisional, seen_version_id)
            SELECT gen_random_uuid(), $1, $2, $3, $4, 'primary', $5, 'skill-assessment-proof', false, $6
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
            await insert.ExecuteNonQueryAsync().ConfigureAwait(false);
        }

        return (familyId, variantId, levelCode);
    }

    private async Task EnsureCompetencyAsync()
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_language.competency (competency_id, display_name)
            VALUES ('e8bf1aa1-b71d-5b53-9a9e-ebe1cac714c7', 'Data & Analytics')
            ON CONFLICT DO NOTHING
            """,
            connection);
        await command.ExecuteNonQueryAsync().ConfigureAwait(false);
    }

    private async Task EnsureSkillLanguageSeedAsync()
    {
        var count = await CountAsync("SELECT count(*) FROM skill_language.skill WHERE public_code = 'PRG-015'").ConfigureAwait(false);
        if (count > 0)
            return;
        SchemaMigrator.ApplyCatalogueSeed(_infrastructure.DomainConnection);
    }

    private async Task<string?> FindSkillWithoutDescriptorOrBankAsync(string[] codes)
    {
        var assessable = await AssessableSkillCodesAsync(codes);
        foreach (var code in codes)
        {
            if (!assessable.Contains(code))
                return code;
        }

        return null;
    }

    private async Task<HashSet<string>> AssessableSkillCodesAsync(string[] codes)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT DISTINCT skill_id
            FROM skill_bank.question
            WHERE skill_id = ANY($1) AND status = 'active' AND is_scored = true
            UNION
            SELECT DISTINCT d.skill_id
            FROM skill_bank.skill_level_descriptor d
            INNER JOIN skill_bank.sub_topic st ON st.descriptor_id = d.id
            WHERE d.skill_id = ANY($1)
            """,
            connection);
        command.Parameters.Add(new NpgsqlParameter
        {
            NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.Array | NpgsqlTypes.NpgsqlDbType.Text,
            Value = codes
        });
        var set = new HashSet<string>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            set.Add(reader.GetString(0));
        return set;
    }

    private async Task<long> CountAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync().ConfigureAwait(false))!;
    }
}