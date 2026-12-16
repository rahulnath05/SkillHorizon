namespace SkillHorizon.LearningPath;

public static class LearningPathStepPlanner
{
    public const string StepStatusOpen = "open";

    public static IReadOnlyList<LearningPathGapRow> OrderGapsForPath(
        IReadOnlyList<LearningPathGapRow> gaps,
        IReadOnlyList<SkillPrerequisite> prerequisites)
    {
        if (gaps.Count <= 1)
            return gaps;

        var codes = gaps.Select(g => g.SkillCode).ToHashSet(StringComparer.Ordinal);
        var prereqsBySkill = prerequisites
            .Where(p => codes.Contains(p.SkillCode) && codes.Contains(p.PrerequisiteSkillCode))
            .GroupBy(p => p.SkillCode, StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => g.Select(p => p.PrerequisiteSkillCode).Distinct(StringComparer.Ordinal).ToList(),
                StringComparer.Ordinal);

        var ordered = new List<LearningPathGapRow>(gaps.Count);
        var remaining = gaps.ToList();
        var placed = new HashSet<string>(StringComparer.Ordinal);

        while (remaining.Count > 0)
        {
            var ready = remaining.Where(g => PrerequisitesSatisfied(g.SkillCode, prereqsBySkill, placed)).ToList();
            if (ready.Count == 0)
                ready = remaining;

            var pick = ready
                .OrderByDescending(g => g.IsCore)
                .ThenByDescending(g => g.Gap)
                .ThenBy(g => g.SkillCode, StringComparer.Ordinal)
                .First();

            ordered.Add(pick);
            placed.Add(pick.SkillCode);
            remaining.Remove(pick);
        }

        return ordered;
    }

    public static IReadOnlyList<PlannedLearningPathStep> PlanLevelSteps(IReadOnlyList<LearningPathGapRow> orderedGaps)
    {
        var planned = new List<PlannedLearningPathStep>();
        foreach (var gap in orderedGaps)
        {
            for (var from = gap.VerifiedLevel; from < gap.TargetLevel; from++)
            {
                planned.Add(new PlannedLearningPathStep(
                    gap.SkillCode,
                    from,
                    from + 1,
                    gap.MissedSubTopicIds));
            }
        }

        return planned;
    }

    private static bool PrerequisitesSatisfied(
        string skillCode,
        IReadOnlyDictionary<string, List<string>> prereqsBySkill,
        IReadOnlySet<string> placed)
    {
        if (!prereqsBySkill.TryGetValue(skillCode, out var prereqs))
            return true;
        return prereqs.All(placed.Contains);
    }
}

public sealed record PlannedLearningPathStep(
    string SkillCode,
    int FromLevel,
    int ToLevel,
    IReadOnlyList<string> FocusSubTopicIds);