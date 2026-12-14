namespace SkillHorizon.JobRoles;

public static class ActivationChecks
{
    public static ActivationCheckBundle Evaluate(
        RoleDetail detail,
        VariantView variant,
        int versionNumber,
        ApprovalNotesContext? notes,
        IReadOnlySet<string> knownSkillCodes,
        VariantView? liveVariant,
        int? liveVersionNumber,
        RoleImpactCounts? impact)
    {
        var draft = ToDraft(detail, variant);
        var validation = JobRoleRules.Inspect(draft, blockFairness: true);
        var levels = detail.Levels.OrderBy(level => level.Rank).ToList();
        var resolved = ResolveSkills(draft, variant);
        var checks = new List<ActivationCheckItem>();

        var targetProblems = new List<string>(validation.Progression);
        foreach (var level in levels)
        {
            if (!resolved.Any(skill => skill.Targets.GetValueOrDefault(level.Level) > 0))
                targetProblems.Add($"{level.Level} has no skill targets");
        }

        checks.Add(new ActivationCheckItem(
            "targets",
            "block",
            targetProblems.Count == 0 ? "pass" : "block",
            "All levels have targets and progression holds",
            targetProblems.Count == 0
                ? $"{levels.Count} levels · {resolved.Count} skills · no progression drops"
                : string.Join("; ", targetProblems.Take(4)) + (targetProblems.Count > 4 ? $" (+{targetProblems.Count - 4} more)" : ""),
            null,
            targetProblems.Count == 0 ? null : ShortTargets(targetProblems)));

        var missing = resolved.Select(skill => skill.Code).Where(code => !knownSkillCodes.Contains(code)).ToList();
        checks.Add(new ActivationCheckItem(
            "taxonomy",
            "block",
            missing.Count == 0 ? "pass" : "block",
            "All skills still exist in the taxonomy",
            missing.Count == 0
                ? $"{resolved.Count} of {resolved.Count} skills active"
                : string.Join("; ", missing.Take(3)) + (missing.Count > 3 ? $" (+{missing.Count - 3} more)" : "") + ". Replace them in Job roles, then re-approve.",
            null,
            missing.Count == 0 ? null : $"{missing.Count} skill{(missing.Count == 1 ? "" : "s")} missing from taxonomy"));

        var usesTracks = detail.Tracks.Count > 0;
        var trackOk = !usesTracks || variant.EnabledTracks.Count > 0;
        checks.Add(new ActivationCheckItem(
            "tracks",
            "block",
            trackOk ? "pass" : "block",
            "At least one track is enabled",
            !usesTracks
                ? "This role does not use tracks"
                : trackOk
                    ? string.Join(", ", variant.EnabledTracks) + " enabled"
                    : "All tracks are switched off",
            null,
            trackOk ? null : "no track is enabled"));

        var mappedLevels = levels.Count(level => !string.IsNullOrWhiteSpace(level.DesignationBand));
        var designationOk = mappedLevels == levels.Count && levels.Count > 0;
        checks.Add(new ActivationCheckItem(
            "designations",
            "block",
            designationOk ? "pass" : "block",
            "Each designation maps to a level",
            designationOk
                ? $"{mappedLevels} designation bands across {levels.Count} levels"
                : "One or more levels are missing a designation band.",
            null,
            designationOk ? null : "designation mapping incomplete"));

        var hasNotes = notes is { HasNotes: true };
        var acked = notes is { Acknowledged: true };
        checks.Add(new ActivationCheckItem(
            "notes",
            "warn",
            !hasNotes || acked ? "pass" : "warn",
            "Lead's approval notes acknowledged",
            !hasNotes
                ? "No approval notes"
                : acked
                    ? $"Acknowledged by {notes!.AcknowledgedBy} on {notes.AcknowledgedAt:yyyy-MM-dd}"
                    : $"\"{notes!.NoteText}\" · {notes.ApprovedBy}, {notes.ApprovedAt:yyyy-MM-dd}",
            !hasNotes || acked ? null : "ack",
            null));

        checks.Add(new ActivationCheckItem(
            "links",
            "warn",
            "pass",
            "Every skill has an assessment and training linked",
            "Link coverage is not evaluated in this build; activation is still allowed.",
            null,
            null));

        ActivationDiff? diff = null;
        if (liveVariant is not null && liveVersionNumber is not null)
            diff = BuildDiff(detail, variant, liveVariant, liveVersionNumber.Value, levels);

        return new ActivationCheckBundle(checks, diff, impact);
    }

    public static bool IsBlocked(IReadOnlyList<ActivationCheckItem> checks) =>
        checks.Any(check => check.Status == "block");

    private static string? ShortTargets(IReadOnlyList<string> problems) =>
        problems.Count == 0 ? null : problems[0];

    private static DraftFamily ToDraft(RoleDetail detail, VariantView variant)
    {
        var draft = new DraftFamily
        {
            Code = detail.Code,
            Name = detail.Name,
            Summary = detail.Summary,
            Version = detail.Version,
        };
        foreach (var level in detail.Levels)
            draft.Levels.Add(new DraftLevel { Code = level.Level, Rank = level.Rank, Band = level.DesignationBand });
        foreach (var track in detail.Tracks)
            draft.Tracks.Add(track.Name);
        foreach (var skill in detail.RoleSkills)
        {
            var row = new DraftSkill
            {
                Code = skill.SkillId,
                Track = skill.Track,
                IsCore = skill.IsCore,
                ChoiceGroup = skill.ChoiceGroup,
            };
            foreach (var pair in skill.Targets)
                row.Targets[pair.Key] = pair.Value;
            draft.Skills.Add(row);
        }

        var slice = new DraftVariant { Competency = variant.Competency, Notes = variant.Notes };
        foreach (var track in variant.EnabledTracks)
            slice.EnabledTracks.Add(track);
        foreach (var excluded in variant.ExcludedSkills)
            slice.Excluded.Add(excluded);
        slice.Overrides.AddRange(variant.Overrides.Select(o => new DraftOverride { SkillId = o.SkillId, Level = o.Level, Target = o.Target }));
        foreach (var extra in variant.ExtraSkills)
        {
            var extraRow = new DraftExtra { SkillId = extra.SkillId, Track = extra.Track, IsCore = extra.IsCore };
            foreach (var pair in extra.Targets)
                extraRow.Targets[pair.Key] = pair.Value;
            slice.Extras.Add(extraRow);
        }

        draft.Variants.Add(slice);
        return draft;
    }

    private static List<ResolvedSkillRow> ResolveSkills(DraftFamily family, VariantView variant)
    {
        var draft = ToDraft(
            new RoleDetail(
                Guid.Empty,
                family.Code,
                family.Name,
                family.Summary,
                family.Version,
                "draft",
                "warn",
                family.Levels.Select(level => new LevelView(level.Code, level.Rank, level.Band)).ToList(),
                family.Tracks.Select(track => new TrackView(track)).ToList(),
                family.Skills.Select(skill => new SkillView(
                    skill.Code,
                    skill.Code,
                    skill.Track,
                    skill.IsCore,
                    skill.ChoiceGroup,
                    skill.Targets.ToDictionary(pair => pair.Key, pair => pair.Value))).ToList(),
                [],
                new RoleValidation([], [], [])),
            variant);
        var slice = draft.Variants[0];
        var rows = new List<ResolvedSkillRow>();
        foreach (var skill in draft.Skills)
        {
            if (slice.Excluded.Contains(skill.Code))
                continue;
            if (skill.Track is not null && !slice.EnabledTracks.Contains(skill.Track))
                continue;
            var copy = new ResolvedSkillRow(skill.Code, new Dictionary<string, int>(StringComparer.Ordinal));
            foreach (var level in draft.Levels)
                copy.Targets[level.Code] = skill.Targets.GetValueOrDefault(level.Code);
            foreach (var over in slice.Overrides.Where(item => item.SkillId == skill.Code))
                copy.Targets[over.Level] = over.Target;
            rows.Add(copy);
        }

        foreach (var extra in slice.Extras)
        {
            if (extra.Track is not null && !slice.EnabledTracks.Contains(extra.Track))
                continue;
            var copy = new ResolvedSkillRow(extra.SkillId, new Dictionary<string, int>(StringComparer.Ordinal));
            foreach (var pair in extra.Targets)
                copy.Targets[pair.Key] = pair.Value;
            rows.Add(copy);
        }

        return rows;
    }

    private static ActivationDiff BuildDiff(
        RoleDetail detail,
        VariantView proposed,
        VariantView live,
        int liveVersion,
        IReadOnlyList<LevelView> levels)
    {
        var draft = ToDraft(detail, proposed);
        var liveDraft = ToDraft(detail, live);
        var next = ResolveSkills(draft, proposed);
        var prev = ResolveSkills(liveDraft, live);
        var levelCodes = levels.Select(level => level.Level).ToList();
        var nextMap = next.ToDictionary(row => row.Code, StringComparer.Ordinal);
        var prevMap = prev.ToDictionary(row => row.Code, StringComparer.Ordinal);
        var added = nextMap.Keys.Where(code => !prevMap.ContainsKey(code))
            .Select(code => new ActivationDiffSkill(code, nextMap[code].Targets.ToDictionary(pair => pair.Key, pair => pair.Value)))
            .ToList();
        var removed = prevMap.Keys.Where(code => !nextMap.ContainsKey(code))
            .Select(code => new ActivationDiffSkill(code, new Dictionary<string, int>(StringComparer.Ordinal)))
            .ToList();
        var changes = new List<ActivationDiffTargetChange>();
        foreach (var code in nextMap.Keys.Intersect(prevMap.Keys, StringComparer.Ordinal))
        {
            foreach (var level in levelCodes)
            {
                var from = prevMap[code].Targets.GetValueOrDefault(level);
                var to = nextMap[code].Targets.GetValueOrDefault(level);
                if (from != to)
                    changes.Add(new ActivationDiffTargetChange(code, level, from, to));
            }
        }

        return new ActivationDiff(liveVersion, levelCodes, added, removed, changes);
    }

    private sealed class ResolvedSkillRow(string code, Dictionary<string, int> targets)
    {
        public string Code { get; } = code;

        public Dictionary<string, int> Targets { get; } = targets;
    }
}

public sealed record ApprovalNotesContext(
    bool HasNotes,
    string NoteText,
    string ApprovedBy,
    DateTimeOffset ApprovedAt,
    bool Acknowledged,
    string? AcknowledgedBy,
    DateTimeOffset? AcknowledgedAt);

public sealed record RoleImpactCounts(
    int EmployeesOnVariant,
    decimal? ReadinessNow,
    decimal? ReadinessAfter);