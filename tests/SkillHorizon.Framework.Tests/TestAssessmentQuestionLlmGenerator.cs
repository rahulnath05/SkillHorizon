using SkillHorizon.SkillAssessment;

namespace SkillHorizon.Framework.Tests;

public sealed class TestAssessmentQuestionLlmGenerator : IAssessmentQuestionLlmGenerator
{
    public int InvocationCount { get; private set; }

    public bool FailNext { get; set; }

    public bool Unavailable { get; set; }

    public void Reset()
    {
        InvocationCount = 0;
        FailNext = false;
        Unavailable = false;
    }

    public Task<GeneratedSkillLevelBank> GenerateAsync(
        AssessmentQuestionGenerationContext context,
        CancellationToken cancellationToken)
    {
        InvocationCount++;

        if (Unavailable)
        {
            throw new SkillAssessmentException(
                503,
                "question_bank_unavailable",
                "Assessment questions are not available right now. Please try again in a few minutes.");
        }

        if (FailNext)
            throw new InvalidOperationException("Simulated LLM failure.");

        return new DeterministicAssessmentQuestionLlmGenerator().GenerateAsync(context, cancellationToken);
    }
}