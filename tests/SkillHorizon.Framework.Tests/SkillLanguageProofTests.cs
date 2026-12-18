using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Npgsql;

namespace SkillHorizon.Framework.Tests;

[Collection(FrameworkCollection.Name)]
public sealed class SkillLanguageProofTests
{
    private readonly FrameworkInfrastructure _infrastructure;
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..8];

    public SkillLanguageProofTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task The_skill_language_is_stored_apart_from_the_old_taxonomy()
    {
        await ApplySkillLanguageSeed();
        var before = await Count("SELECT count(*) FROM taxonomy.skill");
        using var author = WebClient();
        await SignIn(author, "person-ld");
        var catalogue = await Read(author, "/api/catalogue/skill-language");
        Assert.Equal(13, catalogue.GetProperty("areas").GetArrayLength());
        Assert.Equal(5, catalogue.GetProperty("proficiencies").GetArrayLength());
        var cloud = catalogue.GetProperty("areas").EnumerateArray().Single(area => area.GetProperty("code").GetString() == "CLD");
        Assert.Equal("Cloud platforms & infrastructure", cloud.GetProperty("name").GetString());
        var fundamentals = cloud.GetProperty("groups").EnumerateArray()
            .SelectMany(group => group.GetProperty("skills").EnumerateArray())
            .Single(skill => skill.GetProperty("code").GetString() == "CLD-001");
        Assert.Equal("Cloud computing fundamentals", fundamentals.GetProperty("name").GetString());
        Assert.Contains(fundamentals.GetProperty("aliases").EnumerateArray(), alias => alias.GetString() == "IaaS");
        Assert.Contains(
            fundamentals.GetProperty("competencies").EnumerateArray(),
            tag => tag.GetProperty("name").GetString() == "Application Technology" && tag.GetProperty("primary").GetBoolean());
        Assert.True(await Count("SELECT count(*) FROM skill_language.skill") >= 1298);
        Assert.Equal(4, await Count("SELECT count(*) FROM skill_language.competency"));

        var shell = await Read(author, "/api/shell");
        var token = shell.GetProperty("requestToken").GetString()!;
        var groupId = cloud.GetProperty("groups").EnumerateArray().First().GetProperty("groupId").GetGuid();
        var created = await Post(author, "/api/catalogue/skill-language/skills", new
        {
            areaId = cloud.GetProperty("areaId").GetGuid(),
            groupId,
            name = "Proof skill " + _suffix,
            type = "Technical",
            definition = "Proves a new skill is stored in the skill language.",
            aliases = new[] { "proof-alias-" + _suffix }
        }, token);
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var skill = JsonSerializer.Deserialize<JsonElement>(await created.Content.ReadAsStringAsync());
        Assert.StartsWith("CLD-", skill.GetProperty("code").GetString());
        var again = await Read(author, "/api/catalogue/skill-language");
        Assert.Contains("Proof skill " + _suffix, again.GetRawText(), StringComparison.Ordinal);

        var duplicate = await Post(author, "/api/catalogue/skill-language/skills", new
        {
            areaId = cloud.GetProperty("areaId").GetGuid(),
            groupId,
            name = "Proof skill " + _suffix,
            type = "Technical",
            definition = "This name is already stored.",
            aliases = Array.Empty<string>()
        }, token);
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Equal(before, await Count("SELECT count(*) FROM taxonomy.skill"));

        using var employee = WebClient();
        await SignIn(employee, "person-single");
        var employeeShell = await Read(employee, "/api/shell");
        var refused = await Post(employee, "/api/catalogue/skill-language/areas", new { name = "Refused area " + _suffix, description = "" }, employeeShell.GetProperty("requestToken").GetString()!);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
    }

    private HttpClient WebClient() =>
        _infrastructure.Web.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

    private static async Task SignIn(HttpClient client, string subjectId)
    {
        var shell = await Read(client, "/api/shell");
        var response = await Post(client, "/api/signin", new { subjectId, password = "password" }, shell.GetProperty("requestToken").GetString()!);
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
