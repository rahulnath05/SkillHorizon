using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;

namespace SkillHorizon.Framework.Tests;

[Collection(FrameworkCollection.Name)]
public sealed class CompetencyLeadApprovalQueueLevelsTests
{
    private readonly FrameworkInfrastructure _infrastructure;
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..8];

    public CompetencyLeadApprovalQueueLevelsTests(FrameworkInfrastructure infrastructure) => _infrastructure = infrastructure;

    [Fact]
    public async Task Approval_queue_lists_every_enabled_level_for_a_submitted_variant()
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
            var area = await PostOk(author, "/api/catalogue/skill-language/areas", new { name = "Queue area " + _suffix, description = "" }, token);
            areaId = area.GetProperty("areaId").GetString()!;
            var group = await PostOk(author, "/api/catalogue/skill-language/groups", new { areaId, name = "Queue group " + _suffix, description = "" }, token);
            groupId = group.GetProperty("groupId").GetString()!;
        }
        else
        {
            var area = catalogue.GetProperty("areas")[0];
            areaId = area.GetProperty("areaId").GetString()!;
            groupId = area.GetProperty("groups")[0].GetProperty("groupId").GetString()!;
        }

        var first = await PostOk(author, "/api/catalogue/skill-language/skills", new { areaId, groupId, name = "Queue skill A " + _suffix, type = "Technical", definition = "A.", aliases = Array.Empty<string>() }, token);
        var second = await PostOk(author, "/api/catalogue/skill-language/skills", new { areaId, groupId, name = "Queue skill B " + _suffix, type = "Technical", definition = "B.", aliases = Array.Empty<string>() }, token);
        var codeA = first.GetProperty("code").GetString()!;
        var codeB = second.GetProperty("code").GetString()!;
        await EnsureCompetency();

        var created = await PostOk(author, "/api/catalogue/roles", ThreeLevelRole(codeA, codeB), token);
        var roleId = created.GetProperty("id").GetString()!;
        var detail = await Read(author, "/api/catalogue/roles/" + roleId);
        var variantId = detail.GetProperty("variants").EnumerateArray().Single().GetProperty("id").GetString()!;
        var submit = await Post(author, "/api/catalogue/roles/" + roleId + "/submit", new { variantIds = new[] { variantId }, comment = "Three levels ready" }, token);
        Assert.Equal(HttpStatusCode.OK, submit.StatusCode);

        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO access.practice_scope (subject_id, practice_code, granted_at)
                VALUES ('person-lead', 'data-analytics', now())
                ON CONFLICT DO NOTHING
                """,
                connection);
            await command.ExecuteNonQueryAsync();
        }

        using var api = _infrastructure.Api.CreateClient();
        var queue = await Send(api, HttpMethod.Get, "/practice/lead/approval-queue", "person-lead", "competency_lead", null);
        Assert.Equal(HttpStatusCode.OK, queue.StatusCode);
        var families = JsonSerializer.Deserialize<JsonElement>(await queue.Content.ReadAsStringAsync()).GetProperty("families");
        JsonElement? family = null;
        foreach (var item in families.EnumerateArray())
        {
            if (string.Equals(item.GetProperty("code").GetString(), "RF-QLV-" + _suffix, StringComparison.Ordinal))
            {
                family = item;
                break;
            }
        }

        Assert.NotNull(family);
        var roles = family.Value.GetProperty("roles");
        Assert.Equal(3, roles.GetArrayLength());
        var levels = roles.EnumerateArray().Select(role => role.GetProperty("levelCode").GetString()).OrderBy(code => code, StringComparer.Ordinal).ToArray();
        Assert.Equal(["Junior", "Mid", "Senior"], levels);
        Assert.All(roles.EnumerateArray(), role => Assert.Equal(variantId, role.GetProperty("variantId").GetString()));
    }

    private object ThreeLevelRole(string common, string extra) => new
    {
        code = "RF-QLV-" + _suffix,
        name = "Queue levels " + _suffix,
        summary = "Regression role for approval queue levels",
        levels = new[]
        {
            new { level = "Junior", designationBand = "G1" },
            new { level = "Mid", designationBand = "G3" },
            new { level = "Senior", designationBand = "G4" },
        },
        tracks = Array.Empty<object>(),
        roleSkills = new object[]
        {
            new { skillId = common, track = (string?)null, isCore = true, choiceGroup = (string?)null, targets = new Dictionary<string, int> { ["Junior"] = 2, ["Mid"] = 2, ["Senior"] = 3 } },
            new { skillId = extra, track = (string?)null, isCore = true, choiceGroup = (string?)null, targets = new Dictionary<string, int> { ["Junior"] = 2, ["Mid"] = 3, ["Senior"] = 3 } },
        },
        variants = new[]
        {
            new
            {
                competency = "Data & Analytics",
                enabledTracks = Array.Empty<string>(),
                disabledTracks = Array.Empty<string>(),
                overrides = Array.Empty<object>(),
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

    private async Task<HttpResponseMessage> Send(HttpClient client, HttpMethod method, string path, string subjectId, string workspace, object? body)
    {
        var token = await _infrastructure.IssueTokenAsync(subjectId, "LE-LOCAL");
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-Active-Workspace", workspace);
        request.Headers.Add("X-Correlation-Id", "queue-levels-" + Guid.NewGuid().ToString("N"));
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }
}