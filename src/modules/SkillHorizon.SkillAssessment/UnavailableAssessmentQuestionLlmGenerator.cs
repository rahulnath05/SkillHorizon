namespace SkillHorizon.SkillAssessment;

/// <summary>Default generator when no LLM integration is registered (overridden by LearningPath module).</summary>
public sealed class UnavailableAssessmentQuestionLlmGenerator : IAssessmentQuestionLlmGenerator
{
    public Task<GeneratedSkillLevelBank> GenerateAsync(
        AssessmentQuestionGenerationContext context,
        CancellationToken cancellationToken) =>
        throw new SkillAssessmentException(
            503,
            "question_bank_unavailable",
            "Assessment questions are not available right now. Please try again in a few minutes.");
}