namespace SkillHorizon.JobRoles;

internal static class LevelCatalog
{
    public static readonly string[] Names = ["Junior", "Mid", "Senior", "Lead", "Principal"];

    public static readonly IReadOnlyDictionary<string, (int Rank, string Band)> Bands =
        new Dictionary<string, (int, string)>(StringComparer.Ordinal)
        {
            ["Junior"] = (1, "Associate / Engineer - G1-G2"),
            ["Mid"] = (2, "Senior Engineer - G3"),
            ["Senior"] = (3, "Lead Engineer / Specialist - G4"),
            ["Lead"] = (4, "Principal / Architect - G5"),
            ["Principal"] = (5, "Distinguished / Fellow - G6"),
        };

    public static readonly IReadOnlyDictionary<string, string[]> PracticeCodes =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Data & Analytics"] = ["data", "data-analytics"],
            ["Microsoft"] = ["microsoft"],
            ["Application Technology"] = ["apptech", "application-technology"],
            ["Emerging Technology"] = ["emerging", "emerging-tech"],
        };
}

internal sealed class DraftFamily
{
    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    public string Summary { get; set; } = "";

    public int Version { get; set; } = 1;

    public List<DraftLevel> Levels { get; } = [];

    public List<string> Tracks { get; } = [];

    public List<DraftSkill> Skills { get; } = [];

    public List<DraftVariant> Variants { get; } = [];
}

internal sealed class DraftLevel
{
    public string Code { get; set; } = "";

    public int Rank { get; set; }

    public string Band { get; set; } = "";
}

internal sealed class DraftSkill
{
    public string Code { get; set; } = "";

    public string? Track { get; set; }

    public bool IsCore { get; set; } = true;

    public string? ChoiceGroup { get; set; }

    public Dictionary<string, int> Targets { get; } = new(StringComparer.Ordinal);
}

internal sealed class DraftVariant
{
    public string Competency { get; set; } = "";

    public string Notes { get; set; } = "";

    public HashSet<string> EnabledTracks { get; } = new(StringComparer.Ordinal);

    public HashSet<string> Excluded { get; } = new(StringComparer.Ordinal);

    public List<DraftOverride> Overrides { get; } = [];

    public List<DraftExtra> Extras { get; } = [];
}

internal sealed class DraftOverride
{
    public string SkillId { get; set; } = "";

    public string Level { get; set; } = "";

    public int Target { get; set; }
}

internal sealed class DraftExtra
{
    public string SkillId { get; set; } = "";

    public string? Track { get; set; }

    public bool IsCore { get; set; } = true;

    public Dictionary<string, int> Targets { get; } = new(StringComparer.Ordinal);
}

internal static class JobRoleRules
{
    public static RoleValidation Inspect(DraftFamily family, bool blockFairness)
    {
        var progression = new List<string>();
        var fairness = new List<string>();
        var warnings = new List<string>();
        var levels = family.Levels.OrderBy(level => level.Rank).ToList();
        foreach (var skill in family.Skills)
            CollectDrops(progression, skill.Code, skill.Track, levels, level => Target(skill, level));

        if (family.Tracks.Count > 1)
        {
            CollectFairness(fairness, levels, family.Tracks, (track, level) =>
            {
                var rows = family.Skills.Where(skill => skill.Track == track).ToList();
                return (rows.Count(skill => skill.Targets.GetValueOrDefault(level.Code) > 0), rows.Sum(skill => skill.Targets.GetValueOrDefault(level.Code)));
            }, null);
        }

        foreach (var skill in family.Skills.Where(skill => skill.ChoiceGroup is not null && skill.Track is not null))
            warnings.Add($"{skill.Code} is in a pick-any-1 group and also on a track.");

        var groups = family.Skills.Where(skill => skill.ChoiceGroup is not null).GroupBy(skill => skill.ChoiceGroup!);
        foreach (var group in groups)
        {
            if (group.Count() < 2)
                warnings.Add($"Pick-any-1 group \"{group.Key}\" needs at least two options.");
            if (group.Any(skill => !skill.IsCore))
                progression.Add($"Pick-any-1 group \"{group.Key}\" includes a secondary skill.");
        }

        foreach (var variant in family.Variants)
        {
            if (family.Tracks.Count > 0 && variant.EnabledTracks.Count == 0)
                progression.Add($"{variant.Competency} has no enabled track.");
            var resolved = Resolve(family, variant);
            foreach (var skill in resolved)
                CollectDrops(progression, skill.Code, variant.Competency, levels, level => skill.Targets.GetValueOrDefault(level.Code));
            if (variant.EnabledTracks.Count > 1)
            {
                CollectFairness(
                    fairness,
                    levels,
                    variant.EnabledTracks.OrderBy(name => name, StringComparer.Ordinal).ToList(),
                    (track, level) =>
                    {
                        var rows = resolved.Where(skill => skill.Track == track).ToList();
                        return (rows.Count(skill => skill.Targets.GetValueOrDefault(level.Code) > 0), rows.Sum(skill => skill.Targets.GetValueOrDefault(level.Code)));
                    },
                    variant.Competency);
            }

            foreach (var group in resolved.Where(skill => skill.ChoiceGroup is not null && skill.Track is null).GroupBy(skill => skill.ChoiceGroup!))
            {
                if (group.Count() == 1)
                    warnings.Add($"{variant.Competency}: pick-any-1 group \"{group.Key}\" has one option left.");
            }
        }

        if (blockFairness)
            progression.AddRange(fairness);

        return new RoleValidation(progression, blockFairness ? [] : fairness, warnings);
    }

    public static void RequireClear(RoleValidation validation, string action)
    {
        if (validation.Progression.Count == 0)
            return;
        throw new JobRoleException(422, "validation", $"{action} is blocked. {string.Join(" ", validation.Progression)}");
    }

    private static void CollectDrops(List<string> drops, string skill, string? scope, List<DraftLevel> levels, Func<DraftLevel, int> target)
    {
        int? previous = null;
        string? previousName = null;
        foreach (var level in levels)
        {
            var value = target(level);
            if (previous is not null && value < previous)
            {
                var where = scope is null ? "" : $" ({scope})";
                drops.Add($"{skill}{where} drops from {previousName} L{previous} to {level.Code} L{value}.");
            }

            previous = value;
            previousName = level.Code;
        }
    }

    private static void CollectFairness(
        List<string> fairness,
        List<DraftLevel> levels,
        IReadOnlyList<string> tracks,
        Func<string, DraftLevel, (int Count, int Points)> measure,
        string? competency)
    {
        foreach (var level in levels)
        {
            var counts = new HashSet<int>();
            var points = new HashSet<int>();
            foreach (var track in tracks)
            {
                var measured = measure(track, level);
                counts.Add(measured.Count);
                points.Add(measured.Points);
            }

            if (counts.Count > 1 || points.Count > 1)
            {
                var where = competency is null ? level.Code : $"{competency} {level.Code}";
                fairness.Add($"Tracks differ at {where}.");
            }
        }
    }

    private static int Target(DraftSkill skill, DraftLevel level) => skill.Targets.GetValueOrDefault(level.Code);

    private static List<ResolvedSkill> Resolve(DraftFamily family, DraftVariant variant)
    {
        var rows = new List<ResolvedSkill>();
        foreach (var skill in family.Skills)
        {
            if (variant.Excluded.Contains(skill.Code))
                continue;
            if (skill.Track is not null && !variant.EnabledTracks.Contains(skill.Track))
                continue;
            var copy = new ResolvedSkill(skill.Code, skill.Track, skill.IsCore, skill.ChoiceGroup);
            foreach (var level in family.Levels)
                copy.Targets[level.Code] = skill.Targets.GetValueOrDefault(level.Code);
            foreach (var over in variant.Overrides.Where(item => item.SkillId == skill.Code))
                copy.Targets[over.Level] = over.Target;
            rows.Add(copy);
        }

        foreach (var extra in variant.Extras)
        {
            if (extra.Track is not null && !variant.EnabledTracks.Contains(extra.Track))
                continue;
            var copy = new ResolvedSkill(extra.SkillId, extra.Track, extra.IsCore, null);
            foreach (var pair in extra.Targets)
                copy.Targets[pair.Key] = pair.Value;
            rows.Add(copy);
        }

        return rows;
    }

    private sealed class ResolvedSkill(string code, string? track, bool isCore, string? choiceGroup)
    {
        public string Code { get; } = code;

        public string? Track { get; } = track;

        public bool IsCore { get; } = isCore;

        public string? ChoiceGroup { get; } = choiceGroup;

        public Dictionary<string, int> Targets { get; } = new(StringComparer.Ordinal);
    }
}
