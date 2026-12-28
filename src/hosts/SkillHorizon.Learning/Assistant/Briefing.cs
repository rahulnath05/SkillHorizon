using System.Globalization;

namespace SkillHorizon.Learning.Assistant;

// A chip is a typed action: open a page in the web, or ask a fixed question (ADR-020).
public sealed record Chip(string Id, string Label, string Action, string? Target = null)
{
    public static Chip Open(string id, string label, string target) => new(id, label, "open", target);

    public static Chip Ask(string id, string label) => new(id, label, "ask");
}

public sealed record CardRow(string Label, string Value, string? Tone = null);

// A card the web draws as a small table with an optional link.
public sealed record Card(string Kind, string Title, IReadOnlyList<CardRow> Rows, string? Link = null, string? LinkLabel = null);

public sealed record BriefingMessage(string Kind, string Text, Card? Card, IReadOnlyList<Chip> Chips);

/// <summary>What a briefing needs besides the two fact sheets: the wording and the timing rules, both from tables.</summary>
public sealed record BriefingContext(AssistantTexts Texts, string Introduction, int DueSoonDays)
{
    public static BriefingContext Plain(string introduction) => new(AssistantTexts.Empty, introduction, 7);
}

// ADR-020. A pure function from (facts now, facts at the last visit) to what is said.
// No model, no store, no clock: everything comes from the two sheets and the context.
// Every word comes from progress.assistant_text (see AssistantTexts).
public static class Briefing
{
    public static IReadOnlyList<BriefingMessage> Build(FactSheet now, FactSheet? before, BriefingContext context)
    {
        var t = context.Texts;
        var messages = new List<BriefingMessage>();
        if (before is null)
        {
            messages.Add(new BriefingMessage("welcome", t.Say("welcome.greeting", ("introduction", context.Introduction)), null, []));
            messages.Add(Sources(now, t));
            if (StartingPoint(now, t) is { } start)
                messages.Add(start);
        }

        AddAssessment(messages, now, before, t);
        AddResult(messages, now, before, t);
        AddPath(messages, now, before, t);
        AddSteps(messages, now, before, t, context.DueSoonDays);
        RoleReadinessAssistant.AddBriefing(messages, now, before);

        if (messages.Count == 0)
            messages.Add(NothingChanged(now, t));
        return messages;
    }

    public static IReadOnlyList<Chip> StandingChips(FactSheet facts, AssistantTexts t)
    {
        var chips = new List<Chip>();
        if (facts.Sitting is not null)
            chips.Add(OpenSitting(t, "chip.continue-assessment"));
        else if (facts.Result is null)
            chips.Add(OpenSitting(t, "chip.start-assessment"));
        if (facts.Path is not null)
            chips.Add(OpenPath(t, "chip.show-path"));
        chips.Add(Chip.Ask(FixedAnswers.WhatNext, t.Say("question.what-next")));
        chips.Add(Chip.Ask(FixedAnswers.WhoSees, t.Say("question.who-sees")));
        return chips;
    }

    // Each source the facts came from, and what it held. A source with nothing for this person says so.
    public static BriefingMessage Sources(FactSheet now, AssistantTexts t)
    {
        var rows = new List<CardRow>();
        var hr = now.Record?.Hr;
        rows.Add(hr is null
            ? new CardRow(t.Say("source.hr"), t.Say("source.hr.none"), "muted")
            : new CardRow(t.Say("source.hr"), HrSummary(hr, t), "good"));

        var role = now.Record?.Role;
        rows.Add(role is null
            ? new CardRow(t.Say("source.role"), t.Say("source.role.none"), "muted")
            : new CardRow(t.Say("source.role"), t.Say("source.role.found", ("profile", role.ProfileName), ("skills", t.Count(role.Targets.Count, "skill"))), "good"));

        rows.Add(now.Result is { } result
            ? new CardRow(t.Say("source.results"), t.Say("source.results.found", ("date", t.Date(result.SealedAt)), ("measured", result.Skills.Count(skill => skill.Measured)), ("areas", t.Count(result.Skills.Count, "area"))), "good")
            : new CardRow(t.Say("source.results"), t.Say("source.results.none"), "muted"));

        rows.Add(now.Sitting is { } sitting
            ? new CardRow(t.Say("source.sitting"), sitting.AreaCount > 0 ? t.Say("source.sitting.found", ("done", sitting.AreasDone), ("areas", t.Count(sitting.AreaCount, "area"))) : t.Say("source.sitting.open"), "good")
            : new CardRow(t.Say("source.sitting"), t.Say("source.sitting.none"), "muted"));

        rows.Add(now.Path is { } path
            ? new CardRow(t.Say("source.path"), t.Say("source.path.found", ("steps", t.Count(path.Steps.Count, "step")), ("done", path.Steps.Count(step => step.Status != "assigned"))), "good")
            : new CardRow(t.Say("source.path"), t.Say("source.path.none"), "muted"));

        var confirmed = now.Path?.Steps.Count(step => step.Validated) ?? 0;
        rows.Add(confirmed > 0
            ? new CardRow(t.Say("source.confirmations"), t.Say("source.confirmations.found", ("steps", t.Count(confirmed, "step"))), "good")
            : new CardRow(t.Say("source.confirmations"), t.Say("source.confirmations.none"), "muted"));

        var found = rows.Count(row => row.Tone == "good");
        return new BriefingMessage(
            "sources",
            t.Say("sources.intro", ("checked", rows.Count), ("found", found)),
            new Card("sources", t.Say("sources.title"), rows),
            []);
    }

    // The current level for each skill against its target. Before a sealed result every skill is "not measured yet".
    public static BriefingMessage? StartingPoint(FactSheet now, AssistantTexts t)
    {
        if (now.Skills.Count == 0)
        {
            var areas = now.Sitting?.AreaCount ?? now.Result?.Skills.Count ?? 0;
            var text = areas > 0
                ? t.Say("start.no-targets.areas", ("areas", t.Count(areas, "area")))
                : t.Say("start.no-targets");
            return new BriefingMessage("start", text, null, StandingChips(now, t));
        }

        var sealedSkills = now.Result?.Skills.ToDictionary(skill => skill.SkillCode, StringComparer.Ordinal) ?? new Dictionary<string, FactSealedSkill>(StringComparer.Ordinal);
        var rows = now.Skills.Select(skill =>
        {
            var target = t.Level(skill.TargetRank, skill.TargetName);
            if (sealedSkills.TryGetValue(skill.SkillCode, out var measured) && measured.Measured)
                return LevelRow(skill.SkillName, measured.Rank, measured.LevelName, skill.TargetRank, skill.TargetName, t);
            return new CardRow(skill.SkillName, t.Say("row.not-measured-needs", ("target", target)), "muted");
        }).ToList();

        var atTarget = rows.Count(row => row.Tone == "good");
        var summary = now.Result is { } result
            ? t.Say("start.stand", ("date", t.Date(result.SealedAt)), ("at", atTarget), ("skills", t.Count(rows.Count, "skill")))
            : t.Say("start.start", ("skills", t.Count(rows.Count, "skill")));
        var chips = new List<Chip> { Chip.Ask(FixedAnswers.WhySkills, t.Say("question.why-skills")) };
        chips.InsertRange(0, StandingChips(now, t).Where(chip => chip.Action == "open").Take(1));
        return new BriefingMessage(
            "start",
            summary,
            new Card("start", t.Say(now.Result is null ? "start.title.start" : "start.title.stand"), rows, "/workspace/skills", t.Say("link.open-skills")),
            chips);
    }

    private static CardRow LevelRow(string skillName, int rank, string levelName, int targetRank, string targetName, AssistantTexts t) =>
        rank >= targetRank
            ? new CardRow(skillName, t.Say("row.at-target", ("level", t.Level(rank, levelName))), "good")
            : new CardRow(skillName, t.Say("row.gap", ("level", t.Level(rank, levelName)), ("target", t.Level(targetRank, targetName)), ("gap", t.Gap(targetRank - rank))), "gap");

    private static string HrSummary(FactHr hr, AssistantTexts t)
    {
        var parts = new List<string> { t.Say(hr.EmploymentStatus == "active" ? "hr.active" : "hr.closed") };
        if (Country(hr.CountryCode) is { } country)
            parts.Add(country);
        if (hr.JoinedAt is { } joined)
            parts.Add(t.Say("hr.joined", ("date", t.Date(joined))));
        if (hr.HasManager)
            parts.Add(t.Say("hr.manager"));
        return string.Join(" · ", parts);
    }

    private static string? Country(string code)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(code))
                return null;
            var name = new RegionInfo(code).EnglishName;
            // Without culture data the name comes back as the code; a bare code reads as noise.
            return string.Equals(name, code, StringComparison.OrdinalIgnoreCase) ? null : name;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static void AddAssessment(List<BriefingMessage> messages, FactSheet now, FactSheet? before, AssistantTexts t)
    {
        if (now.Sitting is { } sitting)
        {
            var ready = sitting.AreaCount > 0 && sitting.AreasDone >= sitting.AreaCount;
            var wasReady = before?.Sitting is { } old && old.SittingId == sitting.SittingId && old.AreaCount > 0 && old.AreasDone >= old.AreaCount;
            var same = before?.Sitting is { } prior && prior.SittingId == sitting.SittingId && prior.AreasDone == sitting.AreasDone;
            if (ready && !wasReady)
            {
                messages.Add(new BriefingMessage("sitting-ready", t.Say("sitting.ready"), null, [OpenSitting(t, "chip.seal-assessment")]));
            }
            // On a first visit the sources and starting-point cards already say the assessment is open.
            else if (!ready && !same && before is not null)
            {
                messages.Add(new BriefingMessage(
                    "sitting-open",
                    sitting.AreaCount > 0
                        ? t.Say("sitting.open.progress", ("done", sitting.AreasDone), ("areas", t.Count(sitting.AreaCount, "area")))
                        : t.Say("sitting.open"),
                    null,
                    [OpenSitting(t, "chip.continue-assessment")]));
            }
            return;
        }

        if (now.Result is null && before is not null && before.Skills.Count == 0 && now.Skills.Count > 0)
        {
            messages.Add(new BriefingMessage(
                "sitting-next",
                t.Say("sitting.next", ("skills", t.Count(now.Skills.Count, "skill"))),
                new Card("handoff", t.Say("sitting.next.title"), [new CardRow(t.Say("sitting.next.areas"), now.Skills.Count.ToString(CultureInfo.InvariantCulture))], "/workspace/assessment", t.Say("link.open-assessment")),
                [OpenSitting(t, "chip.start-assessment"), Chip.Ask(FixedAnswers.WhatMoves, t.Say("question.what-moves"))]));
        }
    }

    private static void AddResult(List<BriefingMessage> messages, FactSheet now, FactSheet? before, AssistantTexts t)
    {
        if (now.Result is not { } result || before?.Result?.ResultId == result.ResultId)
            return;

        var measured = result.Skills.Count(skill => skill.Measured);
        var targets = now.Skills.ToDictionary(skill => skill.SkillCode, StringComparer.Ordinal);
        var atTarget = result.Skills.Count(skill => skill.Measured && targets.TryGetValue(skill.SkillCode, out var target) && skill.Rank >= target.TargetRank);
        var rows = result.Skills.Select(skill =>
        {
            if (!skill.Measured)
                return new CardRow(skill.SkillName, t.Say("row.not-measured-few"), "muted");
            if (!targets.TryGetValue(skill.SkillCode, out var target))
                return new CardRow(skill.SkillName, t.Level(skill.Rank, skill.LevelName));
            return LevelRow(skill.SkillName, skill.Rank, skill.LevelName, target.TargetRank, target.TargetName, t);
        }).ToList();

        // On a first visit the starting-point card already shows this result.
        if (before is not null)
        {
            messages.Add(new BriefingMessage(
                "result-sealed",
                t.Say("result.sealed", ("date", t.Date(result.SealedAt)), ("measured", measured), ("areas", t.Count(result.Skills.Count, "area")), ("at", atTarget)),
                new Card("result", t.Say("result.title"), rows, "/workspace/skills", t.Say("link.open-skills")),
                now.Path is null
                    ? [OpenPath(t, "chip.build-path"), Chip.Ask(FixedAnswers.WhoSees, t.Say("question.who-sees"))]
                    : [OpenPath(t, "chip.show-path")]));
        }

        foreach (var skill in result.Skills.Where(skill => !skill.Measured))
        {
            messages.Add(new BriefingMessage(
                "not-measured",
                t.Say("result.not-measured", ("skill", skill.SkillName), ("questions", t.Count(skill.QuestionsUsed, "question"))),
                null,
                [Chip.Ask(FixedAnswers.WhyNotMeasured, t.Say("question.why-not-measured.short"))]));
        }
    }

    private static void AddPath(List<BriefingMessage> messages, FactSheet now, FactSheet? before, AssistantTexts t)
    {
        if (now.Path is not { } path || before?.Path?.PathId == path.PathId)
            return;
        var open = path.Steps.Where(step => step.Status == "assigned").ToList();
        var first = open.Where(step => step.DueOn is not null).OrderBy(step => step.DueOn).FirstOrDefault();
        var text = open.Count == 0
            ? t.Say("path.built.empty")
            : first is null
                ? t.Say("path.built", ("open", t.Count(open.Count, "open-step")))
                : t.Say("path.built.first", ("open", t.Count(open.Count, "open-step")), ("title", first.Title), ("date", t.Date(first.DueOn!.Value)));
        messages.Add(new BriefingMessage("path-built", text, PathCard(path, now.Today, t), [OpenPath(t, "chip.show-path")]));
    }

    private static void AddSteps(List<BriefingMessage> messages, FactSheet now, FactSheet? before, AssistantTexts t, int dueSoonDays)
    {
        if (now.Path is not { } path)
            return;
        var previous = before?.Path?.Steps.ToDictionary(step => step.StepId) ?? new Dictionary<Guid, FactStep>();
        var previousToday = before?.Today ?? DateOnly.MinValue;

        foreach (var step in path.Steps)
        {
            previous.TryGetValue(step.StepId, out var old);
            var task = Chip.Open("open-task", t.Say("chip.open-step"), "/workspace/tasks/" + step.StepId);

            if (step.Validated && old is { Validated: false })
            {
                messages.Add(new BriefingMessage("step-validated", t.Say("step.validated", ("title", step.Title)), null, [OpenPath(t, "chip.show-path")]));
                continue;
            }

            if (step.Status != "assigned")
            {
                if (step.EvidenceAdded && !step.Validated && (old is null || !old.EvidenceAdded))
                    messages.Add(new BriefingMessage("evidence-waiting", t.Say("step.evidence-waiting", ("title", step.Title)), null, [task]));
                continue;
            }

            if (step.DueOn is not { } due)
                continue;
            var late = due < now.Today;
            var wasLate = old?.DueOn is { } oldDue && oldDue < previousToday && old.Status == "assigned";
            var soon = !late && due.DayNumber - now.Today.DayNumber <= dueSoonDays;
            var wasSoon = old?.DueOn is { } priorDue && old.Status == "assigned" && priorDue >= previousToday && priorDue.DayNumber - previousToday.DayNumber <= dueSoonDays;

            if (late && !wasLate)
                messages.Add(new BriefingMessage("step-late", t.Say("step.late", ("title", step.Title), ("date", t.Date(due))), null, [task]));
            else if (soon && !wasSoon && !late)
                messages.Add(new BriefingMessage("step-due", t.Say("step.due", ("title", step.Title), ("date", t.Date(due))), null, [task]));
        }
    }

    private static BriefingMessage NothingChanged(FactSheet now, AssistantTexts t)
    {
        var open = now.Path?.Steps.Where(step => step.Status == "assigned").ToList() ?? [];
        var next = open.Where(step => step.DueOn is not null).OrderBy(step => step.DueOn).FirstOrDefault();
        var text = next is not null
            ? t.Say("no-change.next", ("open", t.Count(open.Count, "step")), ("title", next.Title), ("date", t.Date(next.DueOn!.Value)))
            : now.Sitting is not null
                ? t.Say("no-change.sitting")
                : t.Say("no-change");
        return new BriefingMessage("no-change", text, null, StandingChips(now, t));
    }

    public static Card SkillsCard(FactSheet facts, AssistantTexts t) => new(
        "skills",
        t.Say("skills.title"),
        facts.Skills.Select(skill => new CardRow(skill.SkillName, t.Say("row.needs", ("target", t.Level(skill.TargetRank, skill.TargetName))))).ToList(),
        "/workspace/skills",
        t.Say("link.open-skills"));

    public static Card PathCard(FactPath path, DateOnly today, AssistantTexts t) => new(
        "path",
        t.Say("path.title"),
        path.Steps.Select(step => new CardRow(
            step.Title,
            StepStatus(step, today, t),
            step.Status != "assigned" ? "good" : step.DueOn is { } late && late < today ? "gap" : null)).ToList(),
        "/workspace/path",
        t.Say("link.open-path"));

    private static string StepStatus(FactStep step, DateOnly today, AssistantTexts t)
    {
        if (step.Status != "assigned")
            return t.Say(step.Validated ? "status.done-confirmed" : step.EvidenceAdded ? "status.done-waiting" : "status.done");
        if (step.DueOn is not { } due)
            return t.Say("status.open");
        return due < today ? t.Say("status.late", ("date", t.Date(due))) : t.Say("status.todo", ("date", t.Date(due)));
    }

    public static Chip OpenSitting(AssistantTexts t, string labelKey) => Chip.Open("open-sitting", t.Say(labelKey), "/workspace/assessment");

    public static Chip OpenPath(AssistantTexts t, string labelKey) => Chip.Open("open-path", t.Say(labelKey), "/workspace/path");

    // The plain date for the model prompt and the reply check: the same form the texts use by default.
    public static string Date(DateOnly date) => date.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);

    public static string Date(DateTimeOffset time) => Date(DateOnly.FromDateTime(time.UtcDateTime));
}
