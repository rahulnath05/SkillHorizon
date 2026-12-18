using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SkillHorizon.Framework.Tests;

[Collection(FrameworkCollection.Name)]
public sealed class LdHomeProofTests
{
    private readonly FrameworkInfrastructure _infrastructure;

    public LdHomeProofTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task Learning_workspace_reads_home_overview()
    {
        using var client = WebClient();
        await SignIn(client, "person-ld");
        var response = await client.GetAsync("/api/catalogue/home");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        Assert.True(body.TryGetProperty("attention", out var attention));
        Assert.True(attention.TryGetProperty("newRequests", out _));
        Assert.True(attention.TryGetProperty("reviewsOver7", out _));
        Assert.True(body.TryGetProperty("competencies", out var competencies));
        Assert.True(competencies.GetArrayLength() >= 1);
        Assert.True(body.TryGetProperty("activity", out _));
    }

    [Fact]
    public async Task Employee_workspace_is_refused_for_home()
    {
        using var client = WebClient();
        await SignIn(client, "person-single");
        var response = await client.GetAsync("/api/catalogue/home");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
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
}