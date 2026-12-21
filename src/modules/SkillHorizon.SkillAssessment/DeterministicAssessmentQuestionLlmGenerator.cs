namespace SkillHorizon.SkillAssessment;

/// <summary>
/// Builds a valid scored bank without calling an external LLM (local zone fallback).
/// </summary>
public sealed class DeterministicAssessmentQuestionLlmGenerator : IAssessmentQuestionLlmGenerator
{
    public Task<GeneratedSkillLevelBank> GenerateAsync(
        AssessmentQuestionGenerationContext context,
        CancellationToken cancellationToken)
    {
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
            var subTopicPass = (index - 1) / subTopics.Count;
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

            var stem = subTopicPass == 0
                ? $"Which approach best reflects sound practice for “{subTopic.Name}” at L{level}?"
                : $"In a follow-up scenario about “{subTopic.Name}” at L{level}, which response is strongest?";

            var options = BuildOptions(format, index);
            var rubrics = isWritten ? BuildRubrics() : [];

            list.Add(new GeneratedAssessmentQuestion(
                index,
                subTopic.Id,
                $"F{index:00}",
                style,
                format,
                stem,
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
            var variant = (seed - 1) % 3;
            return
            [
                new("A", MultiCorrectA[variant], true, null, "Aligned with the descriptor."),
                new("B", MultiCorrectB[variant], true, null, "Aligned with the descriptor."),
                new("C", MultiWrong[variant], false, null, "Incomplete or risky."),
                new("D", MultiWrong[(variant + 1) % 3], false, null, "Incomplete or risky."),
                new("E", MultiWrong[(variant + 2) % 3], false, null, "Incomplete or risky."),
            ];
        }

        var pick = (seed - 1) % SingleCorrect.Length;
        return
        [
            new("A", SingleCorrect[pick], true, null, "Best fit at this level."),
            new("B", SingleDistractor[pick], false, null, "Common misconception."),
            new("C", SingleDistractor[(pick + 1) % SingleDistractor.Length], false, null, "Common misconception."),
            new("D", SingleDistractor[(pick + 2) % SingleDistractor.Length], false, null, "Common misconception."),
        ];
    }

    private static readonly string[] SingleCorrect =
    [
        "Plan the work explicitly, execute step by step with observations, and revise when results diverge from expectations.",
        "Separate planning from execution and record reasoning so failures can be diagnosed and re-planned.",
        "Use structured prompts and tool feedback loops rather than a single opaque model pass.",
        "Match reasoning effort to task difficulty and stop when the goal is met or blocked with clear evidence.",
    ];

    private static readonly string[] SingleDistractor =
    [
        "Skip planning whenever the model sounds confident in the first reply.",
        "Treat a fluent chain-of-thought trace as proof the outcome is correct without verification.",
        "Keep the same plan even when tool results contradict earlier assumptions.",
        "Use the heaviest reasoning model for every step regardless of cost or latency.",
    ];

    private static readonly string[] MultiCorrectA =
    [
        "Define success criteria before execution.",
        "Ground each step in observable tool output.",
        "Limit autonomy with explicit stop conditions.",
    ];

    private static readonly string[] MultiCorrectB =
    [
        "Log plans and revisions for later review.",
        "Decompose ambiguous goals before acting.",
        "Escalate when information is missing instead of guessing.",
    ];

    private static readonly string[] MultiWrong =
    [
        "Hide intermediate reasoning from operators.",
        "Retry the identical prompt indefinitely on failure.",
        "Merge planning and execution into one untracked prompt.",
    ];

    private static IReadOnlyList<GeneratedQuestionRubricCriterion> BuildRubrics() =>
    [
        new(1, "Explains the trade-off", 2, "Full trade-off.", "Partial trade-off.", "No trade-off.", "Strong example.", "Weak example."),
        new(2, "References team context", 2, "Full context.", "Partial context.", "No context.", null, null),
        new(3, "Proposes a clear next step", 1, "Clear step.", "Vague step.", "No step.", null, null),
    ];
}