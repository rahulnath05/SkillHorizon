namespace SkillHorizon.SkillAssessment;

public interface IAssessmentQuestionBankEnsurer
{
    /// <summary>
    /// Ensures an active blueprint and sufficient scored questions exist for the skill level.
    /// On cache miss, generates via LLM and persists transactionally (concurrency-safe).
    /// </summary>
    Task EnsureSkillLevelBankAsync(string skillId, int level, CancellationToken cancellationToken);
}