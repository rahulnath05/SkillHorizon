using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace SkillHorizon.LearningPath;

public sealed class AdaptiveLessonChecker(
    GeminiApiKeyResolver apiKeyResolver,
    GeminiLessonChecker geminiChecker,
    DeterministicLessonChecker deterministicChecker,
    ILogger<AdaptiveLessonChecker> logger) : ILessonChecker
{
    public async Task<LessonCheckOutcome> CheckAsync(
        JsonElement lesson,
        LessonWriterMaterial material,
        int attempt,
        CancellationToken cancellationToken)
    {
        if (await apiKeyResolver.IsConfiguredAsync(cancellationToken).ConfigureAwait(false))
        {
            try
            {
                return await geminiChecker.CheckAsync(lesson, material, attempt, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Gemini lesson check failed for {Skill} L{Level}; using deterministic checker",
                    material.SkillCode,
                    material.TargetLevel);
            }
        }

        return await deterministicChecker.CheckAsync(lesson, material, attempt, cancellationToken).ConfigureAwait(false);
    }

    public async Task<LessonCheckOutcome> CheckExtraAsync(
        JsonElement extra,
        LessonWriterMaterial material,
        string extraType,
        string sectionId,
        int attempt,
        CancellationToken cancellationToken)
    {
        if (await apiKeyResolver.IsConfiguredAsync(cancellationToken).ConfigureAwait(false))
        {
            try
            {
                return await geminiChecker
                    .CheckExtraAsync(extra, material, extraType, sectionId, attempt, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Gemini extra check failed for {Skill} L{Level}; using deterministic checker",
                    material.SkillCode,
                    material.TargetLevel);
            }
        }

        return await deterministicChecker
            .CheckExtraAsync(extra, material, extraType, sectionId, attempt, cancellationToken)
            .ConfigureAwait(false);
    }
}