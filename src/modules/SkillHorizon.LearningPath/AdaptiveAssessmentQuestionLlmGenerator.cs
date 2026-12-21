using SkillHorizon.SkillAssessment;

namespace SkillHorizon.LearningPath;

public sealed class AdaptiveAssessmentQuestionLlmGenerator(
    GeminiApiKeyResolver apiKeyResolver,
    GeminiAssessmentQuestionLlmGenerator gemini) : IAssessmentQuestionLlmGenerator
{
    public async Task<GeneratedSkillLevelBank> GenerateAsync(
        AssessmentQuestionGenerationContext context,
        CancellationToken cancellationToken)
    {
        if (await apiKeyResolver.IsConfiguredAsync(cancellationToken).ConfigureAwait(false))
            return await gemini.GenerateAsync(context, cancellationToken).ConfigureAwait(false);

        throw new SkillAssessmentException(
            503,
            "question_bank_unavailable",
            "Assessment questions are not available right now. Please try again in a few minutes.");
    }
}