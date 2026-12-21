namespace SkillHorizon.SkillAssessment;

public interface IAssessmentQuestionLlmGenerator
{
    Task<GeneratedSkillLevelBank> GenerateAsync(
        AssessmentQuestionGenerationContext context,
        CancellationToken cancellationToken);
}