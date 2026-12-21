using SkillHorizon.SkillAssessment;

namespace SkillHorizon.LearningPath;

public sealed class AdaptiveAssessmentQuestionLlmGenerator(
    GeminiApiKeyResolver apiKeyResolver,
    GeminiAssessmentQuestionLlmGenerator gemini,
    DeterministicAssessmentQuestionLlmGenerator deterministic) : IAssessmentQuestionLlmGenerator
{
    public async Task<GeneratedSkillLevelBank> GenerateAsync(
        AssessmentQuestionGenerationContext context,
        CancellationToken cancellationToken)
    {
        if (!await apiKeyResolver.IsConfiguredAsync(cancellationToken).ConfigureAwait(false))
        {
            if (IsLocalZone())
                return await deterministic.GenerateAsync(context, cancellationToken).ConfigureAwait(false);

            throw new SkillAssessmentException(
                503,
                "question_bank_unavailable",
                "Assessment questions are not available right now. Please try again in a few minutes.");
        }

        try
        {
            return await gemini.GenerateAsync(context, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception) when (IsLocalZone())
        {
            return await deterministic.GenerateAsync(context, cancellationToken).ConfigureAwait(false);
        }
    }

    private static bool IsLocalZone() =>
        string.Equals(
            Environment.GetEnvironmentVariable("SkillHorizon__ZoneId"),
            "local",
            StringComparison.OrdinalIgnoreCase);
}