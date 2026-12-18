using System.Text.Json;

namespace SkillHorizon.LearningPath;

public sealed class AdaptiveLessonExtenderAiCompletion(
    GeminiApiKeyResolver apiKeyResolver,
    GeminiLessonExtenderAiCompletion gemini,
    FileBackedLessonExtenderAiCompletion fileBacked) : ILessonExtenderAiCompletion
{
    public async Task<JsonDocument> RunAsync(
        LessonExtenderRequest request,
        LessonExtenderRewriteContext? rewrite,
        CancellationToken cancellationToken)
    {
        if (await apiKeyResolver.IsConfiguredAsync(cancellationToken).ConfigureAwait(false))
            return await gemini.RunAsync(request, rewrite, cancellationToken).ConfigureAwait(false);
        return await fileBacked.RunAsync(request, rewrite, cancellationToken);
    }
}