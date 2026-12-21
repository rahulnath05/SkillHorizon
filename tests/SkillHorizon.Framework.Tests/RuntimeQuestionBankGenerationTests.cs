using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SkillHorizon.Database;
using SkillHorizon.JobRoles;
using SkillHorizon.SkillAssessment;

namespace SkillHorizon.Framework.Tests;

[Collection(FrameworkCollection.Name)]
public sealed class RuntimeQuestionBankGenerationTests : IAsyncLifetime
{
    private readonly FrameworkInfrastructure _infrastructure;
    private const string RuntimeTestSkill = "SEP-047";

    public RuntimeQuestionBankGenerationTests(FrameworkInfrastructure infrastructure) => _infrastructure = infrastructure;

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await SkillBankTestCleanup.PurgeGeneratedBankAsync(_infrastructure.DomainConnection, RuntimeTestSkill);
    }

    [Fact]
    public async Task Pre_seeded_skill_draw_does_not_invoke_llm()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var generator = _infrastructure.Api.Services.GetRequiredService<TestAssessmentQuestionLlmGenerator>();
        generator.Reset();
        var draw = _infrastructure.Api.Services.GetRequiredService<ILevelTestDraw>();

        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "person-single";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await EnsureActiveAssignmentAsync(employeeId, today);
        await AbandonOpenSessionsAsync(employeeId);

        var sitting = _infrastructure.Api.Services.GetRequiredService<IAssessmentSitting>();
        var session = await sitting.StartInitialAsync(employeeId, "PRG-015", today, "primary", CancellationToken.None);
        await draw.DrawAsync(session.SessionId, employeeId, session.StartLevel, CancellationToken.None);
        Assert.Equal(0, generator.InvocationCount);
    }

    [Fact]
    public async Task Descriptor_only_skill_generates_once_then_caches()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        await EnsureSkillLanguageForSep047Async();

        var generator = _infrastructure.Api.Services.GetRequiredService<TestAssessmentQuestionLlmGenerator>();
        generator.Reset();
        var ensurer = _infrastructure.Api.Services.GetRequiredService<IAssessmentQuestionBankEnsurer>();

        const string skillCode = RuntimeTestSkill;
        const int level = 1;
        Assert.Equal(0, await CountQuestionsAsync(skillCode, level));

        await ensurer.EnsureSkillLevelBankAsync(skillCode, level, CancellationToken.None);
        Assert.Equal(1, generator.InvocationCount);
        Assert.True(await HasBlueprintAsync(skillCode, level));
        Assert.Equal(SkillBankBlueprintDefaults.QuestionsPerLevel, await CountQuestionsAsync(skillCode, level));

        generator.Reset();
        await ensurer.EnsureSkillLevelBankAsync(skillCode, level, CancellationToken.None);
        Assert.Equal(0, generator.InvocationCount);
    }

    [Fact]
    public async Task Skill_without_descriptors_is_not_assessable_and_skips_llm()
    {
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var generator = _infrastructure.Api.Services.GetRequiredService<TestAssessmentQuestionLlmGenerator>();
        generator.Reset();

        var ensurer = _infrastructure.Api.Services.GetRequiredService<IAssessmentQuestionBankEnsurer>();
        var error = await Assert.ThrowsAsync<SkillAssessmentException>(() =>
            ensurer.EnsureSkillLevelBankAsync("PRG-999", 1, CancellationToken.None));
        Assert.Equal("not_assessable", error.Code);
        Assert.Equal(0, generator.InvocationCount);
    }

    [Fact]
    public async Task Llm_failure_leaves_bank_clean()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        await EnsureSkillLanguageForSep047Async();
        var generator = _infrastructure.Api.Services.GetRequiredService<TestAssessmentQuestionLlmGenerator>();
        generator.Reset();
        generator.FailNext = true;

        var ensurer = _infrastructure.Api.Services.GetRequiredService<IAssessmentQuestionBankEnsurer>();
        await Assert.ThrowsAsync<SkillAssessmentException>(() =>
            ensurer.EnsureSkillLevelBankAsync(RuntimeTestSkill, 2, CancellationToken.None));

        Assert.Equal(0, await CountQuestionsAsync(RuntimeTestSkill, 2));
        Assert.False(await HasBlueprintAsync(RuntimeTestSkill, 2));
    }

    [Fact]
    public async Task Missing_llm_configuration_returns_clean_error()
    {
        await EnsureSkillLanguageSeedAsync();
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        await EnsureSkillLanguageForSep047Async();
        var generator = _infrastructure.Api.Services.GetRequiredService<TestAssessmentQuestionLlmGenerator>();
        generator.Reset();
        generator.Unavailable = true;

        var ensurer = _infrastructure.Api.Services.GetRequiredService<IAssessmentQuestionBankEnsurer>();
        var error = await Assert.ThrowsAsync<SkillAssessmentException>(() =>
            ensurer.EnsureSkillLevelBankAsync(RuntimeTestSkill, 3, CancellationToken.None));
        Assert.Equal("question_bank_unavailable", error.Code);
        Assert.Equal(0, await CountQuestionsAsync(RuntimeTestSkill, 3));
    }

    private async Task EnsureSkillLanguageSeedAsync()
    {
        var count = await CountSkillLanguageAsync("PRG-015");
        if (count == 0)
            SchemaMigrator.ApplyCatalogueSeed(_infrastructure.DomainConnection);
    }

    private async Task<int> CountSkillLanguageAsync(string code)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT count(*) FROM skill_language.skill WHERE public_code = $1",
            connection);
        command.Parameters.AddWithValue(code);
        return (int)(long)(await command.ExecuteScalarAsync())!;
    }

    private async Task EnsureSkillLanguageForSep047Async()
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_language.skill (skill_id, group_id, public_code, display_name, skill_type, definition, sort_order)
            SELECT gen_random_uuid(), g.group_id, 'SEP-047', 'Version control (Git)', 'Technical',
                   'Version control with Git in team delivery.', coalesce((SELECT max(sort_order) FROM skill_language.skill WHERE group_id = g.group_id), 0) + 1
            FROM (SELECT group_id FROM skill_language.skill WHERE public_code = 'PRG-015' LIMIT 1) g
            WHERE NOT EXISTS (SELECT 1 FROM skill_language.skill WHERE public_code = 'SEP-047')
            """,
            connection);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<int> CountQuestionsAsync(string skillCode, int level)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT count(*) FROM skill_bank.question
            WHERE skill_id = $1 AND level = $2 AND status = 'active' AND is_scored = true
            """,
            connection);
        command.Parameters.AddWithValue(skillCode);
        command.Parameters.AddWithValue((short)level);
        return (int)(long)(await command.ExecuteScalarAsync())!;
    }

    private async Task<bool> HasBlueprintAsync(string skillCode, int level)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        return await SkillBankAssessability.ActiveBlueprintExistsAsync(connection, null, skillCode, level, CancellationToken.None);
    }

    private async Task AbandonOpenSessionsAsync(string employeeId)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "UPDATE skill_bank.assessment_session SET status = 'abandoned', ended_at = now() WHERE employee_id = $1 AND status = 'in_progress'",
            connection);
        command.Parameters.AddWithValue(employeeId);
        await command.ExecuteNonQueryAsync();
    }

    private async Task EnsureActiveAssignmentAsync(string employeeId, DateOnly effective)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO job_roles.employee_role_assignment (
                assignment_id, employee_id, variant_id, role_level_id, assignment_type, effective_from, assigned_by, is_provisional)
            SELECT gen_random_uuid(), $1, v.variant_id, lv.role_level_id, 'primary', $2, 'runtime-bank-test', false
            FROM job_roles.role_variant v
            JOIN job_roles.role_level lv ON lv.role_family_id = v.role_family_id
            WHERE NOT EXISTS (
                SELECT 1 FROM job_roles.employee_role_assignment a
                WHERE a.employee_id = $1 AND a.assignment_type = 'primary' AND a.effective_to IS NULL)
            ORDER BY lv.rank
            LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(effective);
        await command.ExecuteNonQueryAsync();
    }
}