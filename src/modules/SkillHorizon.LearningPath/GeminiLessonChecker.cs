using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SkillHorizon.LearningPath;

public sealed class GeminiLessonChecker(
    GeminiApiKeyResolver apiKeyResolver,
    GeminiGenerateContentClient geminiClient,
    LearningPathSkillPackPrompts prompts,
    IOptions<GeminiLearningPathOptions> geminiOptions,
    ILogger<GeminiLessonChecker> logger) : ILessonChecker
{
    public async Task<LessonCheckOutcome> CheckAsync(
        JsonElement lesson,
        LessonWriterMaterial material,
        int attempt,
        CancellationToken cancellationToken)
    {
        var apiKey = await apiKeyResolver.TryGetApiKeyAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("Gemini API key is not configured.");

        var userJson = LessonPromptPayloadBuilder.BuildCheckerUserJson(lesson, material, attempt);
        using var checkDoc = await geminiClient
            .GenerateJsonAsync(
                apiKey,
                prompts.CheckerInstruction,
                userJson,
                geminiOptions.Value.MaxOutputTokensChecker,
                cancellationToken)
            .ConfigureAwait(false);

        var outcome = MapOutcome(checkDoc.RootElement);
        logger.LogInformation(
            "Gemini lesson check for {Skill} L{Level}: result={Result} next={Next}",
            material.SkillCode,
            material.TargetLevel,
            outcome.Result,
            outcome.NextAction);
        return outcome;
    }

    public async Task<LessonCheckOutcome> CheckExtraAsync(
        JsonElement extra,
        LessonWriterMaterial material,
        string extraType,
        string sectionId,
        int attempt,
        CancellationToken cancellationToken)
    {
        var apiKey = await apiKeyResolver.TryGetApiKeyAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("Gemini API key is not configured.");

        var userJson = LessonPromptPayloadBuilder.BuildCheckerExtraUserJson(extra, material, extraType, sectionId, attempt);
        using var checkDoc = await geminiClient
            .GenerateJsonAsync(
                apiKey,
                prompts.CheckerInstruction,
                userJson,
                geminiOptions.Value.MaxOutputTokensChecker,
                cancellationToken)
            .ConfigureAwait(false);

        var outcome = MapOutcome(checkDoc.RootElement);
        logger.LogInformation(
            "Gemini extra check for {Skill} L{Level} {Type}: result={Result} next={Next}",
            material.SkillCode,
            material.TargetLevel,
            extraType,
            outcome.Result,
            outcome.NextAction);
        return outcome;
    }

    private static LessonCheckOutcome MapOutcome(JsonElement root)
    {
        var result = root.TryGetProperty("result", out var resultProp) ? resultProp.GetString() ?? "fail" : "fail";
        var next = root.TryGetProperty("next_action", out var nextProp) ? nextProp.GetString() ?? "fallback" : "fallback";
        var average = root.TryGetProperty("average_score", out var avgProp) && avgProp.TryGetDouble(out var avg)
            ? avg
            : string.Equals(result, "pass", StringComparison.Ordinal) ? 4.5 : 2.0;
        var fixes = new List<string>();
        if (root.TryGetProperty("fix_instructions", out var fixProp) && fixProp.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in fixProp.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                    fixes.Add(item.GetString() ?? "");
            }
        }

        var raw = JsonDocument.Parse(root.GetRawText());
        return new LessonCheckOutcome(result, next, average, fixes, raw);
    }
}