using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SkillHorizon.Database;
using SkillHorizon.JobRoles;

namespace SkillHorizon.Framework.Tests;

[Collection(FrameworkCollection.Name)]
public sealed class CompetencyLeadProofTests
{
    private static readonly SemaphoreSlim SeedGate = new(1, 1);
    private static bool _demoSeedsApplied;

    private readonly FrameworkInfrastructure _infrastructure;

    public CompetencyLeadProofTests(FrameworkInfrastructure infrastructure) => _infrastructure = infrastructure;

    [Fact]
    public async Task Competency_lead_home_and_approval_queue_return_populated_demo_data()
    {
        await FrameworkWaveTestHelper.PrepareAsync(_infrastructure);
        await ApplyLeadSeedAsync();
        using var api = _infrastructure.Api.CreateClient();

        var home = await Send(api, HttpMethod.Get, "/practice/lead/home", "person-lead", "competency_lead", null);
        Assert.Equal(HttpStatusCode.OK, home.StatusCode);
        var homeBody = JsonSerializer.Deserialize<JsonElement>(await home.Content.ReadAsStringAsync());
        Assert.True(homeBody.GetProperty("pendingApprovals").GetProperty("total").GetInt32() > 0);
        var glance = homeBody.GetProperty("glance");
        var peopleTotal = glance.GetProperty("peopleTotal").GetInt32();
        var peopleAssigned = glance.GetProperty("peopleAssigned").GetInt32();
        var unmapped = glance.GetProperty("unmapped").GetInt32();
        Assert.True(peopleTotal >= peopleAssigned);
        Assert.True(unmapped >= 0);
        Assert.Equal(Math.Max(0, peopleTotal - peopleAssigned), unmapped);

        var queue = await Send(api, HttpMethod.Get, "/practice/lead/approval-queue", "person-lead", "competency_lead", null);
        Assert.Equal(HttpStatusCode.OK, queue.StatusCode);
        var families = JsonSerializer.Deserialize<JsonElement>(await queue.Content.ReadAsStringAsync()).GetProperty("families");
        Assert.True(families.GetArrayLength() > 0);
    }

    [Fact]
    public async Task Bulk_approve_moves_variants_to_approved_for_L_and_D_activation()
    {
        await FrameworkWaveTestHelper.PrepareAsync(_infrastructure);
        await ApplyLeadSeedAsync();
        using var api = _infrastructure.Api.CreateClient();
        var queue = await Send(api, HttpMethod.Get, "/practice/lead/approval-queue", "person-lead", "competency_lead", null);
        var families = JsonSerializer.Deserialize<JsonElement>(await queue.Content.ReadAsStringAsync()).GetProperty("families");
        var variantId = families[0].GetProperty("roles")[0].GetProperty("variantId").GetGuid();
        var decide = await Send(api, HttpMethod.Post, "/practice/lead/approval-queue/decide", "person-lead", "competency_lead", new
        {
            variantIds = new[] { variantId },
            decision = "approve",
        });
        Assert.Equal(HttpStatusCode.OK, decide.StatusCode);
        Assert.True(JsonSerializer.Deserialize<JsonElement>(await decide.Content.ReadAsStringAsync()).GetProperty("approved").GetInt32() >= 1);

        var centre = await Send(api, HttpMethod.Get, "/catalogue/activation-centre", "person-ld", "learning_and_development", null);
        Assert.Equal(HttpStatusCode.OK, centre.StatusCode);
    }

    [Fact]
    public async Task Manager_roles_endpoint_returns_active_assignable_catalog_for_competency()
    {
        await FrameworkWaveTestHelper.PrepareAsync(_infrastructure);
        await ApplyLeadSeedAsync();
        using var api = _infrastructure.Api.CreateClient();
        var roles = await Send(api, HttpMethod.Get, "/manager/roles", "mgr-data-analytics", "people_manager", null);
        Assert.Equal(HttpStatusCode.OK, roles.StatusCode);
    }

    private async Task ApplyLeadSeedAsync()
    {
        await SeedGate.WaitAsync();
        try
        {
            if (!_demoSeedsApplied)
            {
                SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
                var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
                await roles.SeedAsync(CancellationToken.None);
                await ExecuteSqlFilesAsync(
                    "deploy/local/seed-competency-job-roles.sql",
                    "deploy/local/seed-workforce-demo.sql",
                    "deploy/local/seed-manager-team.sql",
                    "deploy/local/seed-expansion-v2-job-roles.sql");
                _demoSeedsApplied = true;
            }

            await ExecuteSqlFilesAsync("deploy/local/seed-competency-lead-demo.sql");
        }
        finally
        {
            SeedGate.Release();
        }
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

    private async Task<HttpResponseMessage> Send(HttpClient client, HttpMethod method, string path, string subjectId, string workspace, object? body)
    {
        var token = await _infrastructure.IssueTokenAsync(subjectId, "LE-LOCAL");
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-Active-Workspace", workspace);
        request.Headers.Add("X-Correlation-Id", "lead-" + Guid.NewGuid().ToString("N"));
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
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
}