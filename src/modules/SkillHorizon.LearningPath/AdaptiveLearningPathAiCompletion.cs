using System.Text.Json;

namespace SkillHorizon.LearningPath;

/// <summary>Uses Gemini when an API key is configured; otherwise file-backed / template completion.</summary>
public sealed class AdaptiveLearningPathAiCompletion(
    GeminiApiKeyResolver apiKeyResolver,
    GeminiLearningPathAiCompletion gemini,
    FileBackedLearningPathAiCompletion fileBacked) : ILearningPathAiCompletion
{
    public async Task<JsonDocument> RunLessonWriterAsync(
        LessonWriterMaterial material,
        LessonRewriteContext? rewrite,
        CancellationToken cancellationToken)
    {
        if (await apiKeyResolver.IsConfiguredAsync(cancellationToken).ConfigureAwait(false))
            return await gemini.RunLessonWriterAsync(material, rewrite, cancellationToken).ConfigureAwait(false);
        return await fileBacked.RunLessonWriterAsync(material, rewrite, cancellationToken).ConfigureAwait(false);
    }
}