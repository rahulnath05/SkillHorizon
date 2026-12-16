namespace SkillHorizon.JobRoles;

public static class RoleSkillResolution
{
    public static IReadOnlyList<ResolvedRoleSkillTarget> ResolveTargets(
        string levelCode,
        string? primaryTrack,
        string? secondaryTrack,
        RoleDetail detail,
        VariantView variant)
    {
        var resolved = new List<ResolvedRoleSkillTarget>();

        void Add(string code, string name, bool core, string? choice, string? skillTrack, int target)
        {
            if (target <= 0)
                return;
            if (skillTrack is not null && skillTrack != primaryTrack && skillTrack != secondaryTrack)
                return;
            resolved.Add(new ResolvedRoleSkillTarget(
                code,
                name,
                target,
                core,
                choice,
                skillTrack is not null && skillTrack == secondaryTrack));
        }

        foreach (var skill in detail.RoleSkills)
        {
            if (variant.ExcludedSkills.Contains(skill.SkillId, StringComparer.Ordinal))
                continue;
            if (skill.Track is not null && !variant.EnabledTracks.Contains(skill.Track, StringComparer.Ordinal))
                continue;
            var target = skill.Targets.GetValueOrDefault(levelCode);
            var over = variant.Overrides.FirstOrDefault(item => item.SkillId == skill.SkillId && item.Level == levelCode);
            if (over is not null)
                target = over.Target;
            Add(skill.SkillId, skill.Name, skill.IsCore, skill.ChoiceGroup, skill.Track, target);
        }

        foreach (var extra in variant.ExtraSkills)
        {
            if (extra.Track is not null && !variant.EnabledTracks.Contains(extra.Track, StringComparer.Ordinal))
                continue;
            Add(extra.SkillId, extra.Name, extra.IsCore, null, extra.Track, extra.Targets.GetValueOrDefault(levelCode));
        }

        return resolved
            .OrderBy(row => row.SkillCode, StringComparer.Ordinal)
            .ToList();
    }
}

public sealed record ResolvedRoleSkillTarget(
    string SkillCode,
    string Name,
    int TargetLevel,
    bool IsCore,
    string? ChoiceGroupLabel,
    bool IsSecondaryTrack);