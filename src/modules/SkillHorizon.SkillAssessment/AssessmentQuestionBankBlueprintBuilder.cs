namespace SkillHorizon.SkillAssessment;

public sealed record BuiltBlueprint(
    string BlueprintId,
    int Level,
    int QuestionCount,
    int TimeLimitSeconds,
    int PassMarkPercent,
    IReadOnlyList<BuiltBlueprintSlot> Slots);

public sealed record BuiltBlueprintSlot(short SlotNo, string SubTopicId, string? ResponseFormat);

public static class AssessmentQuestionBankBlueprintBuilder
{
    public static BuiltBlueprint Build(
        string skillId,
        int level,
        IReadOnlyList<GeneratedAssessmentQuestion> questions)
    {
        var defaults = SkillBankBlueprintDefaults.ForLevel(level);
        var blueprintId = $"{skillId}-L{level}-BP1";
        var bySubTopic = questions
            .GroupBy(row => row.SubTopicId, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => FamilyId(skillId, level, row.FamilyKey)).Distinct(StringComparer.Ordinal).ToList(),
                StringComparer.Ordinal);

        var subTopicOrder = questions
            .Select(row => row.SubTopicId)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList();

        var allocation = subTopicOrder.ToDictionary(id => id, _ => 0, StringComparer.Ordinal);
        var remaining = defaults.QuestionCount;
        while (remaining > 0)
        {
            var candidates = allocation.Keys
                .Where(subTopicId => allocation[subTopicId] < bySubTopic[subTopicId].Count)
                .ToList();
            if (candidates.Count == 0)
            {
                throw new AssessmentQuestionBankValidationException(
                    $"Not enough question families to fill {defaults.QuestionCount} blueprint slots at L{level}.");
            }

            var pick = candidates
                .OrderBy(subTopicId => allocation[subTopicId])
                .ThenByDescending(subTopicId => bySubTopic[subTopicId].Count)
                .ThenBy(subTopicId => subTopicId, StringComparer.Ordinal)
                .First();
            allocation[pick] += 1;
            remaining -= 1;
        }

        var slots = new List<BuiltBlueprintSlot>();
        short slotNo = 0;
        var justifyRemaining = level == 5 ? SkillBankBlueprintDefaults.L5JustificationSlotCount : 0;
        foreach (var subTopicId in subTopicOrder)
        {
            var count = allocation.GetValueOrDefault(subTopicId);
            for (var index = 0; index < count; index++)
            {
                slotNo += 1;
                string? responseFormat = null;
                if (justifyRemaining > 0
                    && questions.Any(row =>
                        string.Equals(row.SubTopicId, subTopicId, StringComparison.Ordinal)
                        && row.ResponseFormat == "choice_with_justification"))
                {
                    responseFormat = "choice_with_justification";
                    justifyRemaining -= 1;
                }

                slots.Add(new BuiltBlueprintSlot(slotNo, subTopicId, responseFormat));
            }
        }

        if (justifyRemaining > 0)
        {
            throw new AssessmentQuestionBankValidationException(
                $"Blueprint could not place {justifyRemaining} written justification slots at L{level}.");
        }

        return new BuiltBlueprint(
            blueprintId,
            level,
            defaults.QuestionCount,
            defaults.TimeLimitSeconds,
            defaults.PassMarkPercent,
            slots);
    }

    public static string FamilyId(string skillId, int level, string familyKey) =>
        $"{skillId}-L{level}-{familyKey}";

    public static string QuestionId(string skillId, int level, int questionNumber) =>
        $"{skillId}-L{level}-Q{questionNumber:00}";
}