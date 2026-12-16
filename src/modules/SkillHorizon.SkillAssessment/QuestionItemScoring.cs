namespace SkillHorizon.SkillAssessment;

public sealed record ScoringOption(string Id, bool IsCorrect, int? CorrectRank);

/// <summary>
/// Fixed scoring for bank items (0–1 per question). L5 justifications use choice-only for the
/// sitting average until a grader returns agreeing rubric marks, then the 40/60 split applies.
/// </summary>
public static class QuestionItemScoring
{
    public static decimal ScoreItem(
        string scoringRule,
        IReadOnlyList<ScoringOption> options,
        IReadOnlyList<string> selectedOptionIds,
        decimal rubricScore,
        bool rubricCounts,
        decimal choiceWeight,
        decimal rubricWeight)
    {
        var choice = scoringRule switch
        {
            "exact" => ScoreExact(options, selectedOptionIds),
            "partial_credit" => ScorePartialCredit(options, selectedOptionIds),
            "pairwise_order" => ScorePairwiseOrder(options, selectedOptionIds),
            "choice_plus_rubric" => ScoreExact(options, selectedOptionIds),
            _ => throw new ArgumentOutOfRangeException(nameof(scoringRule), scoringRule, "Unknown scoring rule.")
        };

        if (scoringRule == "choice_plus_rubric")
        {
            if (rubricCounts)
                return Clamp01(choiceWeight * choice + rubricWeight * Clamp01(rubricScore));
            return choice;
        }

        return Clamp01(choice);
    }

    public static decimal ScoreExact(IReadOnlyList<ScoringOption> options, IReadOnlyList<string> selectedOptionIds)
    {
        var correct = options.SingleOrDefault(option => option.IsCorrect)?.Id;
        if (correct is null)
            return 0;
        if (selectedOptionIds.Count != 1)
            return 0;
        return string.Equals(selectedOptionIds[0], correct, StringComparison.Ordinal) ? 1m : 0m;
    }

    public static decimal ScorePartialCredit(IReadOnlyList<ScoringOption> options, IReadOnlyList<string> selectedOptionIds)
    {
        var correct = options.Where(option => option.IsCorrect).Select(option => option.Id).ToHashSet(StringComparer.Ordinal);
        var wrong = options.Where(option => !option.IsCorrect).Select(option => option.Id).ToHashSet(StringComparer.Ordinal);
        if (correct.Count == 0)
            return 0;

        var selected = selectedOptionIds.ToHashSet(StringComparer.Ordinal);
        var hits = selected.Count(correct.Contains);
        var falsePositives = selected.Count(wrong.Contains);
        var raw = (hits - falsePositives) / (decimal)correct.Count;
        return Clamp01(raw);
    }

    public static decimal ScorePairwiseOrder(IReadOnlyList<ScoringOption> options, IReadOnlyList<string> selectedOptionIds)
    {
        var ranks = options.ToDictionary(option => option.Id, option => option.CorrectRank ?? 0, StringComparer.Ordinal);
        var positions = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var index = 0; index < selectedOptionIds.Count; index++)
            positions[selectedOptionIds[index]] = index;

        var ids = options.Select(option => option.Id).ToArray();
        var satisfied = 0;
        var total = 0;
        for (var i = 0; i < ids.Length; i++)
        {
            for (var j = i + 1; j < ids.Length; j++)
            {
                var left = ids[i];
                var right = ids[j];
                if (ranks[left] >= ranks[right])
                    continue;
                total++;
                if (positions.TryGetValue(left, out var leftPos)
                    && positions.TryGetValue(right, out var rightPos)
                    && leftPos < rightPos)
                    satisfied++;
            }
        }

        return total == 0 ? 0m : satisfied / (decimal)total;
    }

    private static decimal Clamp01(decimal value) => value switch
    {
        < 0 => 0,
        > 1 => 1,
        _ => value
    };
}