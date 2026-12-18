using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SkillHorizon.Database;
using SkillHorizon.JobRoles;
using SkillHorizon.SkillAssessment;

namespace SkillHorizon.Framework.Tests;

[Collection(FrameworkCollection.Name)]
public sealed class ExpansionV2SeedTests
{
    private static readonly SemaphoreSlim SeedGate = new(1, 1);
    private static bool _expansionSeedsApplied;

    private readonly FrameworkInfrastructure _infrastructure;

    public ExpansionV2SeedTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task Expansion_v2_skill_bank_roles_and_demo_personas_load_idempotently()
    {
        await SimulateExistingDbExpansionUpgradeAsync();
        await EnsureExpansionSeedsAsync();

        Assert.Equal(50, await Count(
            "SELECT count(*) FROM skill_bank.question WHERE skill_id = 'PRG-032' AND status = 'active'"));
        Assert.Equal(50, await Count(
            "SELECT count(*) FROM skill_bank.question WHERE skill_id = 'SEP-007' AND status = 'active'"));

        Assert.True(await Count(
            """
            SELECT count(*) FROM job_roles.variant_extra_skill e
            JOIN job_roles.role_variant v ON v.variant_id = e.variant_id
            JOIN job_roles.role_family rf ON rf.role_family_id = v.role_family_id
            JOIN skill_language.skill s ON s.skill_id = e.skill_id
            JOIN skill_language.competency c ON c.competency_id = v.competency_id
            WHERE rf.code = 'RF-BE' AND c.display_name = 'Microsoft' AND s.public_code = 'PRG-032'
            """) >= 5);

        Assert.Equal(
            "Principal",
            await Text(
                """
                SELECT rl.level_code FROM job_roles.role_level rl
                JOIN job_roles.role_family rf ON rf.role_family_id = rl.role_family_id
                WHERE rf.code = 'RF-FE' AND rl.level_code = 'Principal'
                """));

        Assert.True(await Count(
            """
            SELECT count(*) FROM job_roles.role_skill rs
            JOIN job_roles.role_family rf ON rf.role_family_id = rs.role_family_id
            JOIN skill_language.skill s ON s.skill_id = rs.skill_id
            WHERE rf.code = 'RF-FE' AND s.public_code IN ('APP-005', 'SEP-011')
            """) >= 2);

        foreach (var employeeId in new[]
                 {
                     "lead-dotnet", "principal-dotnet", "lead-ai", "lead-react", "principal-arch", "lead-arch",
                 })
        {
            Assert.Equal(
                "approved",
                await Text(
                    """
                    SELECT decision_status FROM job_roles.employee_role_assignment
                    WHERE employee_id = $1 AND assignment_type = 'primary' AND decision_status = 'approved' AND effective_to IS NULL
                    """,
                    employeeId == "lead-arch" ? "lead-arch" : employeeId));

            Assert.True(
                await Count(
                    """
                    SELECT count(*) FROM skill_bank.learning_path_step s
                    JOIN skill_bank.learning_path p ON p.id = s.learning_path_id
                    WHERE p.employee_id = $1 AND p.status = 'active' AND s.lesson_id IS NOT NULL
                    """,
                    employeeId) >= 1);
        }

        Assert.Equal(
            "pending_employee",
            await Text(
                """
                SELECT decision_status FROM job_roles.employee_role_assignment
                WHERE employee_id = 'lead-arch' AND assignment_type = 'primary' AND decision_status = 'pending_employee'
                """));

        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await progress.SyncFromCurrentRoleAsync("lead-dotnet", today, "primary", CancellationToken.None);

        using var api = _infrastructure.Api.CreateClient();
        var role = await Send(api, HttpMethod.Get, "/employee/role", "lead-dotnet", "employee", null);
        Assert.Equal(HttpStatusCode.OK, role.StatusCode);
        var roleBody = JsonSerializer.Deserialize<JsonElement>(await role.Content.ReadAsStringAsync());
        Assert.True(roleBody.GetProperty("lifecycle").GetString() is "pursuing" or "active");

        // Re-run seeds to confirm idempotency
        await ExecuteSqlFilesAsync(
            "deploy/local/seed-expansion-v2-job-roles.sql",
            "deploy/local/seed-employee-expansion-v2-demo.sql");
        Assert.Equal(50, await Count(
            "SELECT count(*) FROM skill_bank.question WHERE skill_id = 'PRG-032' AND status = 'active'"));
    }

    private async Task EnsureExpansionSeedsAsync()
    {
        await SeedGate.WaitAsync();
        try
        {
            if (_expansionSeedsApplied)
                return;

            SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);

            var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
            await roles.SeedAsync(CancellationToken.None);

            await ExecuteSqlFilesAsync(
                "deploy/local/seed-competency-job-roles.sql",
                "deploy/local/seed-workforce-demo.sql",
                "deploy/local/seed-manager-team.sql",
                "deploy/local/seed-expansion-v2-job-roles.sql",
                "deploy/local/seed-employee-demo-journey.sql",
                "deploy/local/seed-employee-expansion-v2-demo.sql");

            _expansionSeedsApplied = true;
        }
        finally
        {
            SeedGate.Release();
        }
    }

    private async Task SimulateExistingDbExpansionUpgradeAsync()
    {
        var root = FindRepoRoot();
        var scriptPath = Path.Combine(
            root,
            "src/building-blocks/SkillHorizon.Database/Scripts/SkillBank/0012_seed_expansion_v2_skill_bank.sql");
        var sql = await File.ReadAllTextAsync(scriptPath);
        Assert.Contains(
            "SET search_path TO skill_bank, public;",
            sql,
            StringComparison.OrdinalIgnoreCase);

        Assert.True(
            await Count("SELECT count(*) FROM skill_bank.question WHERE skill_id = 'PRG-015'") > 0,
            "Starter bank must exist before simulating an upgrade.");

        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await PurgeExpansionSkillBankAsync(connection);
        await DeleteSkillBankJournalEntryAsync(connection, "0012_seed_expansion_v2_skill_bank");

        await using (var resetPath = new NpgsqlCommand("SET search_path TO public", connection))
            await resetPath.ExecuteNonQueryAsync();
        await using (var apply = new NpgsqlCommand(sql, connection))
            await apply.ExecuteNonQueryAsync();

        Assert.Equal(
            1,
            await Count("SELECT count(*) FROM skill_bank.skill_level_descriptor WHERE id = 'PRG-032-L3'"));

        await PurgeExpansionSkillBankAsync(connection);
        await DeleteSkillBankJournalEntryAsync(connection, "0012_seed_expansion_v2_skill_bank");
        Assert.Equal(
            0,
            await Count("SELECT count(*) FROM skill_bank.skill_level_descriptor WHERE id = 'PRG-032-L3'"));

        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);

        Assert.Equal(
            1,
            await Count("SELECT count(*) FROM skill_bank.skill_level_descriptor WHERE id = 'PRG-032-L3'"));
        Assert.Equal(50, await Count(
            "SELECT count(*) FROM skill_bank.question WHERE skill_id = 'PRG-032' AND status = 'active'"));
    }

    private static async Task PurgeExpansionSkillBankAsync(NpgsqlConnection connection)
    {
        const string purge = """
            DELETE FROM skill_bank.lesson_progress
            WHERE lesson_id IN (SELECT id FROM skill_bank.lesson WHERE skill_id IN ('PRG-032', 'SEP-007'));
            UPDATE skill_bank.learning_path_step
            SET lesson_id = NULL
            WHERE lesson_id IN (SELECT id FROM skill_bank.lesson WHERE skill_id IN ('PRG-032', 'SEP-007'));
            DELETE FROM skill_bank.lesson WHERE skill_id IN ('PRG-032', 'SEP-007');
            DELETE FROM skill_bank.question_rubric
            WHERE question_id IN (SELECT id FROM skill_bank.question WHERE skill_id IN ('PRG-032', 'SEP-007'));
            DELETE FROM skill_bank.question_option
            WHERE question_id IN (SELECT id FROM skill_bank.question WHERE skill_id IN ('PRG-032', 'SEP-007'));
            DELETE FROM skill_bank.question WHERE skill_id IN ('PRG-032', 'SEP-007');
            DELETE FROM skill_bank.test_blueprint_slot
            WHERE blueprint_id IN (
                SELECT id FROM skill_bank.test_blueprint WHERE skill_id IN ('PRG-032', 'SEP-007'));
            DELETE FROM skill_bank.test_blueprint WHERE skill_id IN ('PRG-032', 'SEP-007');
            DELETE FROM skill_bank.question_family WHERE skill_id IN ('PRG-032', 'SEP-007');
            DELETE FROM skill_bank.sub_topic WHERE skill_id IN ('PRG-032', 'SEP-007');
            DELETE FROM skill_bank.skill_level_descriptor WHERE skill_id IN ('PRG-032', 'SEP-007');
            """;
        await using var command = new NpgsqlCommand(purge, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task DeleteSkillBankJournalEntryAsync(NpgsqlConnection connection, string scriptSuffix)
    {
        await using var command = new NpgsqlCommand(
            "DELETE FROM public.schema_versions WHERE scriptname LIKE '%' || $1 || '%'",
            connection);
        command.Parameters.AddWithValue(scriptSuffix);
        await command.ExecuteNonQueryAsync();
    }

    private async Task ExecuteSqlFilesAsync(params string[] relativePaths)
    {
        var root = FindRepoRoot();
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        foreach (var relative in relativePaths)
        {
            var sql = await File.ReadAllTextAsync(Path.Combine(root, relative));
            await using var command = new NpgsqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync();
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "SkillHorizon.slnx")))
                return dir.FullName;
            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate SkillHorizon repository root.");
    }

    private async Task<int> Count(string sql, params object[] args)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        for (var i = 0; i < args.Length; i++)
            command.Parameters.AddWithValue(args[i]);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private async Task<string> Text(string sql, params object?[] args)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        for (var i = 0; i < args.Length; i++)
            command.Parameters.AddWithValue(args[i] ?? DBNull.Value);
        return (await command.ExecuteScalarAsync())?.ToString() ?? "";
    }

    private async Task<HttpResponseMessage> Send(
        HttpClient client,
        HttpMethod method,
        string path,
        string subjectId,
        string workspace,
        object? body)
    {
        var token = await _infrastructure.IssueTokenAsync(subjectId, "LE-LOCAL");
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-Active-Workspace", workspace);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }
}