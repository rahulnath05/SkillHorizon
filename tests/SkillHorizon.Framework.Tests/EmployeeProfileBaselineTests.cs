using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SkillHorizon.Benchmark;
using SkillHorizon.JobArchitecture;
using SkillHorizon.Taxonomy;

namespace SkillHorizon.Framework.Tests;

[Collection(FrameworkCollection.Name)]
public sealed class EmployeeProfileBaselineTests
{
    private readonly FrameworkInfrastructure _infrastructure;
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..8];

    public EmployeeProfileBaselineTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task Assigned_profile_anchor_skills_are_visible_before_a_seal()
    {
        await ClearDrafts();
        await FrameworkWaveTestHelper.PrepareAsync(_infrastructure);
        var jobs = _infrastructure.Api.Services.GetRequiredService<IJobArchitecture>();
        var taxonomy = _infrastructure.Api.Services.GetRequiredService<ITaxonomyAuthoring>();
        var benchmarks = _infrastructure.Api.Services.GetRequiredService<IBenchmarkAuthoring>();
        await jobs.ImportAsync(
            [
                new FrameworkImport(
                    Code("baseline"),
                    "Baseline",
                    [new LevelImport(Code("associate"), "Associate", 1)],
                    [new ProfileImport(Code("engineer"), "Baseline engineer", Code("associate"))])
            ],
            CancellationToken.None);
        var profile = (await jobs.ListAsync(CancellationToken.None)).Single(framework => framework.Code == Code("baseline")).Profiles.Single();
        var drafted = await taxonomy.SaveDraftAsync(
            new TaxonomyDraft(
            [
                new PracticeDraft(Code("practice"), "Baseline practice",
                [
                    new CompetencyDraft(Code("competency"), "Baseline competency",
                    [
                        new SkillDraft(Code("core"), "Core skill"),
                        new SkillDraft(Code("bench"), "Bench skill"),
                        new SkillDraft(Code("side"), "Side skill")
                    ])
                ])
            ],
            [new ProficiencyDraft(Code("held"), "Held", 1), new ProficiencyDraft(Code("reached"), "Reached", 2)]),
            CancellationToken.None);
        var publishedTaxonomy = await taxonomy.PublishAsync(drafted.TaxonomyVersionId, "person-ld", "taxonomy-" + _suffix, CancellationToken.None);
        var core = publishedTaxonomy.Skills.Single(skill => skill.Code == Code("core"));
        var bench = publishedTaxonomy.Skills.Single(skill => skill.Code == Code("bench"));
        var draftBenchmark = await benchmarks.SaveDraftAsync(
            new BenchmarkDraftWrite(profile.ProfileId, publishedTaxonomy.TaxonomyVersionId, [new TargetDraft(core.SkillId, 2), new TargetDraft(bench.SkillId, 1)]),
            CancellationToken.None);
        await benchmarks.PublishAsync(draftBenchmark.BenchmarkVersionId, "person-ld", "benchmark-" + _suffix, CancellationToken.None);

        await Execute(
            $"""
            UPDATE workforce.person SET job_profile_id = '{profile.ProfileId}'
            WHERE employee_id = 'person-single';
            DELETE FROM workforce.person_competency WHERE employee_id = 'person-single';
            INSERT INTO workforce.person_competency (employee_id, competency_id)
            SELECT 'person-single', competency.competency_id
            FROM taxonomy.competency AS competency
            WHERE competency.code = '{Code("competency")}';
            """);

        using var employee = WebClient();
        await SignIn(employee, "person-single");

        var skills = await Read(employee, "/api/skills");
        Assert.Equal("Baseline engineer", skills.GetProperty("profile").GetProperty("profileName").GetString());
        var rows = skills.GetProperty("skills").EnumerateArray().ToList();
        Assert.Equal(2, rows.Count);
        Assert.All(rows, row => Assert.Equal(0, row.GetProperty("currentRank").GetInt32()));

        var shell = await Read(employee, "/api/shell");
        var token = shell.GetProperty("requestToken").GetString()!;
        var catalog = await Read(employee, "/api/skill-catalog");
        var pick = catalog.GetProperty("skills").EnumerateArray().First();
        var pickCode = pick.GetProperty("skillCode").GetString()!;
        Assert.True(pick.TryGetProperty("areaName", out _));
        Assert.True(pick.TryGetProperty("groupName", out _));
        Assert.NotEmpty(catalog.GetProperty("levels").EnumerateArray());
        await Delete(employee, $"/api/declared-skills/{pickCode}", token);

        var added = await Post(employee, "/api/declared-skills", new { skillCode = pickCode, proficiencyRank = 1, note = "Side project" }, token);
        Assert.Equal(HttpStatusCode.OK, added.StatusCode);
        var changed = await Post(employee, "/api/declared-skills", new { skillCode = pickCode, proficiencyRank = 3 }, token);
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        var refused = await Post(employee, "/api/declared-skills", new { skillCode = pickCode, proficiencyRank = 9 }, token);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);

        var after = await Read(employee, "/api/skills");
        var declared = Assert.Single(after.GetProperty("declared").EnumerateArray(), row => row.GetProperty("skillCode").GetString() == pickCode);
        Assert.Equal(3, declared.GetProperty("proficiencyRank").GetInt32());
        Assert.True(declared.TryGetProperty("groupName", out _));

        var removed = await Delete(employee, $"/api/declared-skills/{pickCode}", token);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        var cleared = await Read(employee, "/api/skills");
        Assert.DoesNotContain(cleared.GetProperty("declared").EnumerateArray(), row => row.GetProperty("skillCode").GetString() == pickCode);
    }

    private static async Task<HttpResponseMessage> Delete(HttpClient client, string path, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, path);
        request.Headers.Add("RequestVerificationToken", token);
        return await client.SendAsync(request);
    }

    private string Code(string name) => name + "-" + _suffix;

    private HttpClient WebClient() =>
        _infrastructure.Web.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

    private static async Task<JsonElement> SignIn(HttpClient client, string subjectId)
    {
        var shell = await Read(client, "/api/shell");
        var response = await Post(client, "/api/signin", new { subjectId, password = "password" }, shell.GetProperty("requestToken").GetString()!);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return await Read(client, "/api/shell");
    }

    private static async Task<JsonElement> Read(HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
        return JsonSerializer.Deserialize<JsonElement>(body);
    }

    private static async Task<HttpResponseMessage> Post(HttpClient client, string path, object body, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Add("RequestVerificationToken", token);
        request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    private async Task ClearDrafts()
    {
        await Execute("DELETE FROM benchmark.target WHERE benchmark_version_id IN (SELECT benchmark_version_id FROM benchmark.version WHERE status = 'draft')");
        await Execute("DELETE FROM benchmark.version WHERE status = 'draft'");
        await Execute("DELETE FROM taxonomy.version_skill WHERE taxonomy_version_id IN (SELECT taxonomy_version_id FROM taxonomy.version WHERE status = 'draft')");
        await Execute("DELETE FROM taxonomy.proficiency WHERE taxonomy_version_id IN (SELECT taxonomy_version_id FROM taxonomy.version WHERE status = 'draft')");
        await Execute("DELETE FROM taxonomy.version WHERE status = 'draft'");
    }

    private async Task Execute(string sql)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}