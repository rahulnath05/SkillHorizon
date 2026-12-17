using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SkillHorizon.Hosting;
using SkillHorizon.LearningPath;

namespace SkillHorizon.Framework.Tests;

public sealed class GeminiLearningPathTests
{
    [Fact]
    public void Json_parser_extracts_object_from_fenced_response()
    {
        const string raw = """
            ```json
            {"schema_version":"lesson-1.0","skill_id":"PRG-015","level":2}
            ```
            """;
        using var doc = GeminiJsonResponseParser.ParseModelJson(raw);
        Assert.Equal("lesson-1.0", doc.RootElement.GetProperty("schema_version").GetString());
        Assert.Equal(2, doc.RootElement.GetProperty("level").GetInt32());
    }

    [Fact]
    public void Skill_pack_prompt_strips_yaml_front_matter()
    {
        const string md = """
            ---
            name: test
            ---
            # Body here
            """;
        var body = LearningPathSkillPackPrompts.StripYamlFrontMatter(md);
        Assert.StartsWith("# Body here", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Generate_client_parses_gemini_generateContent_response()
    {
        const string modelJson = """{"schema_version":"lesson-extra-1.0","job":"question","answer":"Hello"}""";
        var responseJson = JsonSerializer.Serialize(new
        {
            candidates = new[]
            {
                new
                {
                    content = new
                    {
                        parts = new[] { new { text = modelJson } },
                    },
                },
            },
        });

        var handler = new StubHttpHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseJson, Encoding.UTF8, "application/json"),
            });
        var client = new GeminiGenerateContentClient(
            new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") },
            Options.Create(new GeminiLearningPathOptions { Model = "gemini-3.5-flash-lite" }),
            NullLogger<GeminiGenerateContentClient>.Instance);

        using var doc = await client.GenerateJsonAsync("test-key", "system", "{}", 512, CancellationToken.None);
        Assert.Equal("Hello", doc.RootElement.GetProperty("answer").GetString());
        Assert.NotNull(handler.LastRequestHeaders);
        Assert.True(handler.LastRequestHeaders.TryGetValue("x-goog-api-key", out var keys));
        Assert.Equal("test-key", keys.First());
    }

    [Fact]
    public async Task Adaptive_completion_uses_file_backed_when_no_api_key()
    {
        var priorEnv = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        var priorKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Test");
        Environment.SetEnvironmentVariable("GEMINI_API_KEY", "");
        try
        {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection()
            .Build();
        var resolver = new GeminiApiKeyResolver(Options.Create(new GeminiLearningPathOptions()), new ConfigurationSecretStore(config));
        var counters = new LessonWriterInvocationCounter();
        var file = new FileBackedLearningPathAiCompletion(
            Options.Create(new LearningPathOptions { SkillPackDirectory = "docs/plans/learning-path" }),
            counters);
        var adaptive = new AdaptiveLearningPathAiCompletion(
            resolver,
            gemini: null!,
            fileBacked: file);

        Assert.False(await resolver.IsConfiguredAsync(CancellationToken.None));

        var material = new LessonWriterMaterial(
            "PRG-015",
            "SQL",
            null,
            null,
            null,
            3,
            "Practitioner",
            new DescriptorSnapshot("PRG-015-L3", "Practitioner", "k", "d", "i", "s", "o", []),
            null,
            [new SubTopicSnapshot("PRG-015-L3-ST1", "Joins", "desc", 1)],
            []);
        using var doc = await adaptive.RunLessonWriterAsync(material, null, CancellationToken.None);
        Assert.Equal("lesson-1.0", doc.RootElement.GetProperty("schema_version").GetString());
        Assert.True(counters.Count > 0);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", priorEnv);
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", priorKey);
        }
    }

    private sealed class StubHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public IReadOnlyDictionary<string, IEnumerable<string>>? LastRequestHeaders { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequestHeaders = request.Headers.ToDictionary(h => h.Key, h => h.Value);
            return Task.FromResult(responder(request));
        }
    }
}