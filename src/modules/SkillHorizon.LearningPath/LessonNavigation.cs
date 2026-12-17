namespace SkillHorizon.LearningPath;

internal static class LessonNavigation
{
    public static IReadOnlyList<string> BuildNavigableSectionIds(IReadOnlyList<string> subTopicIds) =>
        [LessonSectionContent.IntroSectionId, ..subTopicIds, LessonSectionContent.RecapSectionId];

    public static List<(string SectionId, string Title, string Kind)> OrderSectionsForDisplay(
        IReadOnlyList<(string Id, string Title, int Sort)> topics,
        IReadOnlySet<string> focusSet)
    {
        var focus = topics.Where(t => focusSet.Contains(t.Id)).OrderBy(t => t.Sort).ToList();
        var rest = topics.Where(t => !focusSet.Contains(t.Id)).OrderBy(t => t.Sort).ToList();
        var list = new List<(string, string, string)>
        {
            (LessonSectionContent.IntroSectionId, "Introduction", "intro"),
        };
        foreach (var topic in focus)
            list.Add((topic.Id, topic.Title, "topic"));
        foreach (var topic in rest)
            list.Add((topic.Id, topic.Title, "topic"));
        list.Add((LessonSectionContent.RecapSectionId, "Recap", "recap"));
        return list;
    }

    public static bool IsAllowedSectionId(string sectionId, IReadOnlyList<string> subTopicIds)
    {
        if (string.Equals(sectionId, LessonSectionContent.IntroSectionId, StringComparison.Ordinal)
            || string.Equals(sectionId, LessonSectionContent.RecapSectionId, StringComparison.Ordinal))
            return true;
        return subTopicIds.Contains(sectionId, StringComparer.Ordinal);
    }

    public static int PercentRead(IReadOnlyList<string> sectionsDone, IReadOnlyList<string> navigableSectionIds)
    {
        if (navigableSectionIds.Count == 0)
            return 0;
        var done = sectionsDone.ToHashSet(StringComparer.Ordinal);
        var readCount = navigableSectionIds.Count(id => done.Contains(id));
        return (int)Math.Round(readCount * 100m / navigableSectionIds.Count, MidpointRounding.AwayFromZero);
    }

    public static int RemainingMinutes(int estimatedTotal, int percentRead) =>
        Math.Max(0, (int)Math.Round(estimatedTotal * (100 - percentRead) / 100m, MidpointRounding.AwayFromZero));

    public static int PracticeDoneCount(short practiceMask, int totalItems)
    {
        var count = 0;
        for (var i = 0; i < Math.Min(totalItems, 15); i++)
        {
            if ((practiceMask & (1 << i)) != 0)
                count++;
        }

        return count;
    }
}