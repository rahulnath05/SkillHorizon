using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SkillHorizon.LearningPath;

public sealed class GeminiLessonExtenderAiCompletion(
    GeminiApiKeyResolver apiKeyResolver,
    GeminiGenerateContentClient geminiClient,
    LearningPathSkillPackPrompts prompts,
    LessonExtenderInvocationCounter invocations,
    IOptions<GeminiLearningPathOptions> geminiOptions,
    ILogger<GeminiLessonExtenderAiCompletion> logger) : ILessonExtenderAiCompletion
{
    public async Task<JsonDocument> RunAsync(
        LessonExtenderRequest request,
        LessonExtenderRewriteContext? rewrite,
        CancellationToken cancellationToken)
    {
        var apiKey = await apiKeyResolver.TryGetApiKeyAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("Gemini API key is not configured.");

        invocations.Count++;
        var userJson = LessonPromptPayloadBuilder.BuildExtenderUserJson(request, rewrite);
        logger.LogInformation(
            "Calling Gemini lesson extender job {Job} for {Skill} L{Level}",
            request.Job,
            request.Material.SkillCode,
            request.Material.TargetLevel);

        return await geminiClient
            .GenerateJsonAsync(
                apiKey,
                prompts.ExtenderInstruction,
                userJson,
                geminiOptions.Value.MaxOutputTokensExtender,
                cancellationToken)
            .ConfigureAwait(false);
    }
}