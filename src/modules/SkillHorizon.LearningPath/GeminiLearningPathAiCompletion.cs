using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SkillHorizon.LearningPath;

public sealed class GeminiLearningPathAiCompletion(
    GeminiApiKeyResolver apiKeyResolver,
    GeminiGenerateContentClient geminiClient,
    LearningPathSkillPackPrompts prompts,
    LessonWriterInvocationCounter writerInvocations,
    IOptions<GeminiLearningPathOptions> geminiOptions,
    ILogger<GeminiLearningPathAiCompletion> logger) : ILearningPathAiCompletion
{
    public async Task<JsonDocument> RunLessonWriterAsync(
        LessonWriterMaterial material,
        LessonRewriteContext? rewrite,
        CancellationToken cancellationToken)
    {
        var apiKey = await apiKeyResolver.TryGetApiKeyAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("Gemini API key is not configured.");

        writerInvocations.Count++;
        var userJson = LessonPromptPayloadBuilder.BuildWriterUserJson(material, rewrite);
        logger.LogInformation(
            "Calling Gemini lesson writer for {Skill} L{Level} attempt {Attempt}",
            material.SkillCode,
            material.TargetLevel,
            rewrite?.Attempt ?? 1);

        return await geminiClient
            .GenerateJsonAsync(
                apiKey,
                prompts.WriterInstruction,
                userJson,
                geminiOptions.Value.MaxOutputTokensWriter,
                cancellationToken)
            .ConfigureAwait(false);
    }
}