using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SkillHorizon.JobRoles;
using SkillHorizon.SkillAssessment;

namespace SkillHorizon.Framework.Tests;

[Collection(FrameworkCollection.Name)]
public sealed class EmployeeDemoJourneySeedTests
{
    private static readonly SemaphoreSlim SeedGate = new(1, 1);
    private static bool _localSeedsApplied;

    private readonly FrameworkInfrastructure _infrastructure;

    public EmployeeDemoJourneySeedTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task Local_demo_journey_seeds_load_and_wire_five_employees()
    {
        await EnsureLocalDemoSeedsAsync();

        foreach (var employeeId in new[] { "da-05", "da-08", "at-03", "ms-03", "et-02" })
        {
            Assert.Equal(
                "approved",
                await Text(
                    "SELECT decision_status FROM job_roles.employee_role_assignment WHERE employee_id = $1 AND assignment_type = 'primary' AND effective_to IS NULL",
                    employeeId));
            Assert.True(
                await Count(
                    "SELECT count(*) FROM skill_bank.learning_path_step s JOIN skill_bank.learning_path p ON p.id = s.learning_path_id WHERE p.employee_id = $1 AND p.status = 'active' AND s.lesson_id IS NOT NULL",
                    employeeId) >= 1);
            Assert.True(
                await Count(
                    """
                    SELECT count(*) FROM skill_bank.lesson l
                    JOIN skill_bank.learning_path_step s ON s.lesson_id = l.id
                    JOIN skill_bank.learning_path p ON p.id = s.learning_path_id
                    WHERE p.employee_id = $1 AND l.status = 'live' AND jsonb_array_length(l.content->'sub_topics') > 0
                    """,
                    employeeId) >= 1);
        }

        Assert.Equal(
            "pending_employee",
            await Text(
                "SELECT decision_status FROM job_roles.employee_role_assignment WHERE employee_id = 'pm-ready' AND assignment_type = 'primary' AND effective_to IS NULL"));

        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await progress.SyncFromCurrentRoleAsync("da-05", today, "primary", CancellationToken.None);

        using var api = _infrastructure.Api.CreateClient();
        var role = await Send(api, HttpMethod.Get, "/employee/role", "da-05", "employee", null);
        Assert.Equal(HttpStatusCode.OK, role.StatusCode);
        var roleBody = JsonSerializer.Deserialize<JsonElement>(await role.Content.ReadAsStringAsync());
        Assert.True(roleBody.GetProperty("lifecycle").GetString() is "pursuing" or "active");
        Assert.True(roleBody.GetProperty("sections").GetArrayLength() > 0);

        var stepId = Guid.Parse(
            await Text(
                """
                SELECT s.id::text FROM skill_bank.learning_path_step s
                JOIN skill_bank.learning_path p ON p.id = s.learning_path_id
                WHERE p.employee_id = 'da-05' AND p.status = 'active' AND s.lesson_id IS NOT NULL
                LIMIT 1
                """));

        var lesson = await Send(api, HttpMethod.Get, $"/learning-path/steps/{stepId}/lesson", "da-05", "employee", null);
        Assert.Equal(HttpStatusCode.OK, lesson.StatusCode);
        var lessonJson = JsonSerializer.Deserialize<JsonElement>(await lesson.Content.ReadAsStringAsync());
        Assert.True(lessonJson.GetProperty("sections").GetArrayLength() > 0);
    }

    private async Task EnsureLocalDemoSeedsAsync()
    {
        await SeedGate.WaitAsync();
        try
        {
            if (_localSeedsApplied)
                return;

            var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
            await roles.SeedAsync(CancellationToken.None);

            var root = FindRepoRoot();
            foreach (var relative in new[]
                     {
                         "deploy/local/seed-competency-job-roles.sql",
                         "deploy/local/seed-workforce-demo.sql",
                         "deploy/local/seed-manager-team.sql",
                         "deploy/local/seed-employee-journey.sql",
                         "deploy/local/seed-employee-demo-journey.sql",
                     })
            {
                var path = Path.Combine(root, relative);
                var sql = await File.ReadAllTextAsync(path);
                await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
                await connection.OpenAsync();
                await using var command = new NpgsqlCommand(sql, connection);
                await command.ExecuteNonQueryAsync();
            }

            _localSeedsApplied = true;
        }
        finally
        {
            SeedGate.Release();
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