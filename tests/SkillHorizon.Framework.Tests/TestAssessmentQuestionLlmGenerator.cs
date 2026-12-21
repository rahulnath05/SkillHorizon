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

        var questions = BuildQuestions(context);
        return Task.FromResult(new GeneratedSkillLevelBank(questions));
    }

    private static IReadOnlyList<GeneratedAssessmentQuestion> BuildQuestions(AssessmentQuestionGenerationContext context)
    {
        var level = context.Level;
        var subTopics = context.SubTopics.OrderBy(row => row.SortOrder).ToList();
        var list = new List<GeneratedAssessmentQuestion>(SkillBankBlueprintDefaults.QuestionsPerLevel);

        for (var index = 1; index <= SkillBankBlueprintDefaults.QuestionsPerLevel; index++)
        {
            var subTopic = subTopics[(index - 1) % subTopics.Count];
            var isWritten = level == 5 && index <= SkillBankBlueprintDefaults.L5JustificationSlotCount;
            var format = isWritten ? "choice_with_justification" : level switch
            {
                4 when index % 3 == 0 => "multi_select",
                _ => "single_choice",
            };
            var style = level switch
            {
                1 => "recall",
                2 => "apply",
                3 => "analyse_debug",
                4 => format == "multi_select" ? "multi_select" : "tradeoff_scenario",
                _ => isWritten ? "case_study" : "strategy_standards",
            };

            var options = BuildOptions(format, index);
            var rubrics = isWritten ? BuildRubrics() : [];

            list.Add(new GeneratedAssessmentQuestion(
                index,
                subTopic.Id,
                $"F{index:00}",
                style,
                format,
                $"Generated assessment item {index} for {context.SkillCode} at L{level} covering {subTopic.Name}.",
                null,
                null,
                "This checks understanding at the target level.",
                0.35m,
                45,
                false,
                options,
                rubrics));
        }

        return list;
    }

    private static IReadOnlyList<GeneratedQuestionOption> BuildOptions(string format, int seed)
    {
        if (format == "multi_select")
        {
            return
            [
                new("A", $"Correct multi A {seed}", true, null, "Correct."),
                new("B", $"Correct multi B {seed}", true, null, "Correct."),
                new("C", $"Wrong multi C {seed}", false, null, "Incorrect."),
                new("D", $"Wrong multi D {seed}", false, null, "Incorrect."),
                new("E", $"Wrong multi E {seed}", false, null, "Incorrect."),
            ];
        }

        return
        [
            new("A", $"Correct answer {seed}", true, null, "Correct."),
            new("B", $"Distractor one {seed}", false, null, "Incorrect."),
            new("C", $"Distractor two {seed}", false, null, "Incorrect."),
            new("D", $"Distractor three {seed}", false, null, "Incorrect."),
        ];
    }

    private static IReadOnlyList<GeneratedQuestionRubricCriterion> BuildRubrics() =>
    [
        new(1, "Explains the trade-off", 2, "Full trade-off.", "Partial trade-off.", "No trade-off.", "Strong example.", "Weak example."),
        new(2, "References team context", 2, "Full context.", "Partial context.", "No context.", null, null),
        new(3, "Proposes a clear next step", 1, "Clear step.", "Vague step.", "No step.", null, null),
    ];
}