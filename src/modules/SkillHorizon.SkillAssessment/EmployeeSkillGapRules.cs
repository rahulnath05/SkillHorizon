namespace SkillHorizon.SkillAssessment;

public sealed record SkillGapInput(
    string SkillCode,
    int TargetLevel,
    int VerifiedLevel,
    bool IsCore,
    string? ChoiceGroupLabel,
    string Status);

public static class EmployeeSkillGapRules
{
    public static bool BenchmarkAchieved(IReadOnlyList<SkillGapInput> rows)
    {
        var core = rows.Where(row => row.IsCore && !IsNotAssessable(row.Status)).ToList();
        if (core.Count == 0)
            return true;

        foreach (var row in core.Where(row => string.IsNullOrWhiteSpace(row.ChoiceGroupLabel)))
        {
            if (row.VerifiedLevel < row.TargetLevel)
                return false;
        }

        foreach (var group in core.Where(row => !string.IsNullOrWhiteSpace(row.ChoiceGroupLabel))
            .GroupBy(row => row.ChoiceGroupLabel!, StringComparer.Ordinal))
        {
            if (!group.Any(member => member.VerifiedLevel >= member.TargetLevel))
                return false;
        }

        return true;
    }

    public static IReadOnlyList<SkillGapInput> ListGaps(IReadOnlyList<SkillGapInput> rows)
    {
        var assessable = rows.Where(row => !IsNotAssessable(row.Status)).ToList();
        var satisfiedGroups = assessable
            .Where(row => row.IsCore && !string.IsNullOrWhiteSpace(row.ChoiceGroupLabel))
            .GroupBy(row => row.ChoiceGroupLabel!, StringComparer.Ordinal)
            .Where(group => group.Any(member => member.VerifiedLevel >= member.TargetLevel))
            .Select(group => group.Key)
            .ToHashSet(StringComparer.Ordinal);

        var gaps = new List<SkillGapInput>();
        foreach (var row in assessable)
        {
            if (row.VerifiedLevel >= row.TargetLevel)
                continue;

            if (!string.IsNullOrWhiteSpace(row.ChoiceGroupLabel))
            {
                if (satisfiedGroups.Contains(row.ChoiceGroupLabel))
                    continue;
                var best = assessable
                    .Where(member => member.IsCore
                        && string.Equals(member.ChoiceGroupLabel, row.ChoiceGroupLabel, StringComparison.Ordinal))
                    .OrderByDescending(member => member.VerifiedLevel)
                    .ThenBy(member => member.TargetLevel)
                    .ThenBy(member => member.SkillCode, StringComparer.Ordinal)
                    .First();
                if (!string.Equals(best.SkillCode, row.SkillCode, StringComparison.Ordinal))
                    continue;
            }

            gaps.Add(row);
        }

        return gaps
            .OrderByDescending(row => row.TargetLevel - row.VerifiedLevel)
            .ThenByDescending(row => row.IsCore)
            .ThenBy(row => row.SkillCode, StringComparer.Ordinal)
            .ToList();
    }

    private static bool IsNotAssessable(string status) =>
        string.Equals(status, ProgressStatus.NotAssessable, StringComparison.Ordinal);
}