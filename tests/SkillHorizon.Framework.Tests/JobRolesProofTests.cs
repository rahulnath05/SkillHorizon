using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SkillHorizon.JobRoles;

namespace SkillHorizon.Framework.Tests;

[Collection(FrameworkCollection.Name)]
public sealed class JobRolesProofTests
{
    private readonly FrameworkInfrastructure _infrastructure;
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..8];

    public JobRolesProofTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task Progression_blocks_submit_and_a_variant_stores_only_its_override()
    {
        using var author = WebClient();
        await SignIn(author, "person-ld");
        var shell = await Read(author, "/api/shell");
        var token = shell.GetProperty("requestToken").GetString()!;
        var catalogue = await Read(author, "/api/catalogue/skill-language");
        string areaId;
        string groupId;
        if (catalogue.GetProperty("areas").GetArrayLength() == 0)
        {
            var area = await PostOk(author, "/api/catalogue/skill-language/areas", new { name = "Job role area " + _suffix, description = "" }, token);
            areaId = area.GetProperty("areaId").GetString()!;
            var group = await PostOk(author, "/api/catalogue/skill-language/groups", new { areaId, name = "Job role group " + _suffix, description = "" }, token);
            groupId = group.GetProperty("groupId").GetString()!;
        }
        else
        {
            var area = catalogue.GetProperty("areas")[0];
            areaId = area.GetProperty("areaId").GetString()!;
            groupId = area.GetProperty("groups")[0].GetProperty("groupId").GetString()!;
        }

        var first = await PostOk(author, "/api/catalogue/skill-language/skills", new { areaId, groupId, name = "Role skill A " + _suffix, type = "Technical", definition = "First skill.", aliases = Array.Empty<string>() }, token);
        var second = await PostOk(author, "/api/catalogue/skill-language/skills", new { areaId, groupId, name = "Role skill B " + _suffix, type = "Technical", definition = "Second skill.", aliases = Array.Empty<string>() }, token);
        var third = await PostOk(author, "/api/catalogue/skill-language/skills", new { areaId, groupId, name = "Role skill C " + _suffix, type = "Technical", definition = "Third skill.", aliases = Array.Empty<string>() }, token);
        var codeA = first.GetProperty("code").GetString()!;
        var codeB = second.GetProperty("code").GetString()!;
        var codeC = third.GetProperty("code").GetString()!;
        await EnsureCompetency();

        var dropped = await Post(author, "/api/catalogue/roles", Role(codeA, codeB, codeC, drop: true), token);
        Assert.Equal(HttpStatusCode.Created, dropped.StatusCode);
        var saved = JsonSerializer.Deserialize<JsonElement>(await dropped.Content.ReadAsStringAsync());
        Assert.NotEmpty(saved.GetProperty("validation").GetProperty("progression").EnumerateArray());
        var droppedRole = await Read(author, "/api/catalogue/roles/" + saved.GetProperty("id").GetString());
        var droppedVariant = droppedRole.GetProperty("variants").EnumerateArray().Single().GetProperty("id").GetString();
        var submit = await Post(author, "/api/catalogue/roles/" + saved.GetProperty("id").GetString() + "/submit", new { variantIds = new[] { droppedVariant }, comment = "" }, token);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, submit.StatusCode);

        var uneven = await PostOk(author, "/api/catalogue/roles", Role(codeA, codeB, codeC, drop: false), token);
        Assert.NotEmpty(uneven.GetProperty("validation").GetProperty("fairness").EnumerateArray());
        var detail = await Read(author, "/api/catalogue/roles/" + uneven.GetProperty("id").GetString());
        Assert.Equal(3, detail.GetProperty("roleSkills").GetArrayLength());
        var variant = detail.GetProperty("variants").EnumerateArray().Single();
        Assert.Single(variant.GetProperty("overrides").EnumerateArray());
        Assert.Empty(variant.GetProperty("extraSkills").EnumerateArray());
        var submitted = await Post(author, "/api/catalogue/roles/" + detail.GetProperty("id").GetString() + "/submit", new { variantIds = new[] { variant.GetProperty("id").GetString() }, comment = "Ready for the lead" }, token);
        Assert.Equal(HttpStatusCode.OK, submitted.StatusCode);
        Assert.Equal(1, await Count($"SELECT count(*) FROM job_roles.role_approval_event WHERE role_family_id = '{detail.GetProperty("id").GetString()}' AND action = 'submit'"));

        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO access.practice_scope (subject_id, practice_code, granted_at)
                VALUES ('person-lead', 'data', now())
                ON CONFLICT DO NOTHING
                """,
                connection);
            await command.ExecuteNonQueryAsync();
        }

        using var lead = WebClient();
        await SignIn(lead, "person-lead@local");
        var leadShell = await Read(lead, "/api/shell");
        var rejected = await Post(lead, "/api/catalogue/variants/" + variant.GetProperty("id").GetString() + "/approve", new { decision = "reject", comment = "Please raise the mid target." }, leadShell.GetProperty("requestToken").GetString()!);
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        var after = JsonSerializer.Deserialize<JsonElement>(await rejected.Content.ReadAsStringAsync());
        Assert.Equal("Changes requested", after.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Seeding_the_catalog_twice_does_not_duplicate_families()
    {
        await ApplySkillLanguageSeed();
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var catalogue = await Count("SELECT count(*) FROM skill_language.skill WHERE public_code = 'PRG-015'");
        if (catalogue == 0)
        {
            var before = await Count("SELECT count(*) FROM job_roles.role_family");
            await Assert.ThrowsAsync<JobRoleException>(() => roles.SeedAsync(CancellationToken.None));
            Assert.Equal(before, await Count("SELECT count(*) FROM job_roles.role_family"));
            return;
        }

        await roles.SeedAsync(CancellationToken.None);
        var second = await roles.SeedAsync(CancellationToken.None);
        Assert.Equal(0, second);
        Assert.True(await Count("SELECT count(DISTINCT code) FROM job_roles.role_family") >= 24);
    }

    private object Role(string common, string trackA, string trackB, bool drop) => new
    {
        code = (drop ? "RF-DROP-" : "RF-FAIR-") + _suffix,
        name = (drop ? "Drop " : "Fair ") + _suffix,
        summary = "Proof role",
        levels = new[] { new { level = "Junior", designationBand = "G1" }, new { level = "Mid", designationBand = "G3" } },
        tracks = new[] { new { name = "Alpha" }, new { name = "Beta" } },
        roleSkills = new object[]
        {
            new { skillId = common, track = (string?)null, isCore = true, choiceGroup = (string?)null, targets = new Dictionary<string, int> { ["Junior"] = 2, ["Mid"] = drop ? 1 : 2 } },
            new { skillId = trackA, track = "Alpha", isCore = true, choiceGroup = (string?)null, targets = new Dictionary<string, int> { ["Junior"] = 2, ["Mid"] = 2 } },
            new { skillId = trackB, track = "Beta", isCore = true, choiceGroup = (string?)null, targets = new Dictionary<string, int> { ["Junior"] = 3, ["Mid"] = 3 } },
        },
        variants = new[]
        {
            new
            {
                competency = "Data & Analytics",
                enabledTracks = new[] { "Alpha", "Beta" },
                disabledTracks = Array.Empty<string>(),
                overrides = new[] { new { skillId = common, level = "Mid", target = drop ? 1 : 3 } },
                excludedSkills = Array.Empty<string>(),
                extraSkills = Array.Empty<object>(),
                notes = "",
            },
        },
    };

    private async Task EnsureCompetency()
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

    private HttpClient WebClient() =>
        _infrastructure.Web.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
        });

    private static async Task SignIn(HttpClient client, string subjectId)
    {
        var shell = await Read(client, "/api/shell");
        var body = subjectId.Contains('@', StringComparison.Ordinal) ? (object)new { email = subjectId, password = "password" } : new { subjectId, password = "password" };
        var response = await Post(client, "/api/signin", body, shell.GetProperty("requestToken").GetString()!);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await Read(client, "/api/shell");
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

    private static async Task<JsonElement> PostOk(HttpClient client, string path, object body, string token)
    {
        var response = await Post(client, path, body, token);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.Created, text);
        return JsonSerializer.Deserialize<JsonElement>(text);
    }

    private async Task ApplySkillLanguageSeed()
    {
        var assembly = typeof(SkillHorizon.Database.SchemaMigrator).Assembly;
        var name = assembly.GetManifestResourceNames().Single(item => item.EndsWith("0019_skill_language.sql", StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException("The skill language seed is not embedded.");
        using var reader = new StreamReader(stream);
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(await reader.ReadToEndAsync(), connection) { CommandTimeout = 120 };
        await command.ExecuteNonQueryAsync();
    }

    private async Task<int> Count(string sql)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }
}
