namespace SkillHorizon.Learning.Assistant;

// ADR-020. Fixed questions are answered from the text table and the fact sheet, with no model.
public static class FixedAnswers
{
    public const string WhySkills = "why-skills";
    public const string WhoSees = "who-sees";
    public const string WhatMoves = "what-moves";
    public const string WhatNext = "what-next";
    public const string WhyNotMeasured = "why-not-measured";

    public static readonly IReadOnlyList<string> All = [WhatNext, WhySkills, WhatMoves, WhoSees, WhyNotMeasured];

    public static bool IsKnown(string id) => All.Contains(id) || RoleReadinessAssistant.IsKnownChip(id);

    public static string Question(string id, AssistantTexts t)
    {
        if (RoleReadinessAssistant.IsKnownChip(id))
            return RoleReadinessAssistant.QuestionLabel(id);
        return IsKnown(id) ? t.Say("question." + id) : id;
    }

    public static BriefingMessage Answer(string id, FactSheet facts, AssistantTexts t, int minAnswers)
    {
        if (RoleReadinessAssistant.TryAnswer(id, facts, minAnswers) is { } timeline)
            return timeline;
        return id switch
        {
            WhySkills => facts.Skills.Count == 0
                ? new("answer", t.Say("answer.why-skills.none"), null, [])
                : new("answer", t.Say("answer.why-skills", ("skills", t.Count(facts.Skills.Count, "skill"))), Briefing.SkillsCard(facts, t), []),
            WhoSees => new("answer", t.Say("answer.who-sees"), null, []),
            WhatMoves => new("answer", t.Say("answer.what-moves", ("min", minAnswers)), null, []),
            WhatNext => RoleReadinessAssistant.AnswerWhatNext(facts, t, minAnswers),
            WhyNotMeasured => NotMeasured(facts, t, minAnswers),
            _ => new("answer", t.Say("answer.unknown"), null, [])
        };
    }

    internal static BriefingMessage LegacyWhatNext(FactSheet facts, AssistantTexts t, int minAnswers) => Next(facts, t);

    private static BriefingMessage Next(FactSheet facts, AssistantTexts t)
    {
        if (facts.Sitting is not null)
        {
            return new(
                "answer",
                facts.Sitting.AreaCount > 0
                    ? t.Say("answer.next.finish.progress", ("done", facts.Sitting.AreasDone), ("areas", t.Count(facts.Sitting.AreaCount, "area")))
                    : t.Say("answer.next.finish"),
                null,
                [Briefing.OpenSitting(t, "chip.continue-assessment")]);
        }

        if (facts.Result is null)
        {
            return facts.Skills.Count == 0
                ? new("answer", t.Say("answer.next.nothing"), null, [])
                : new("answer", t.Say("answer.next.take"), null, [Briefing.OpenSitting(t, "chip.start-assessment")]);
        }

        if (facts.Path is null)
            return new("answer", t.Say("answer.next.build-path"), null, [Briefing.OpenPath(t, "chip.build-path")]);
        var next = facts.Path.Steps.Where(step => step.Status == "assigned").OrderBy(step => step.DueOn ?? DateOnly.MaxValue).FirstOrDefault();
        if (next is null)
            return new("answer", t.Say("answer.next.all-done"), null, [Briefing.OpenPath(t, "chip.show-path")]);
        var text = next.DueOn is { } date
            ? t.Say("answer.next.step.due", ("title", next.Title), ("date", t.Date(date)))
            : t.Say("answer.next.step", ("title", next.Title));
        return new("answer", text, null, [Chip.Open("open-task", t.Say("chip.open-step"), "/workspace/tasks/" + next.StepId)]);
    }

    private static BriefingMessage NotMeasured(FactSheet facts, AssistantTexts t, int minAnswers)
    {
        var missing = facts.Result?.Skills.Where(skill => !skill.Measured).ToList() ?? [];
        if (missing.Count == 0)
            return new("answer", t.Say(facts.Result is null ? "answer.not-measured.no-result" : "answer.not-measured.none"), null, []);
        var rows = missing.Select(skill => new CardRow(skill.SkillName, t.Count(skill.QuestionsUsed, "answer"), "muted")).ToList();
        return new("answer", t.Say("answer.not-measured", ("min", minAnswers)), new Card("result", t.Say("answer.not-measured.title"), rows), []);
    }
}
