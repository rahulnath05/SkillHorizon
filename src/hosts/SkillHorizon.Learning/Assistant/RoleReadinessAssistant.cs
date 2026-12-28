using System.Globalization;
using System.Text.RegularExpressions;

namespace SkillHorizon.Learning.Assistant;

/// <summary>Role-readiness timeline briefing, cards, chips, and fixed Q&A — competency-free, aligned with home-timeline.</summary>
public static class RoleReadinessAssistant
{
    public const string TimelineStand = "timeline-stand";
    public const string TimelineNext = "timeline-next";
    public const string TimelineWhyBehind = "timeline-why-behind";
    public const string TimelineMissed = "timeline-missed";
    public const string TimelineOnTrack = "timeline-on-track";
    public const string TimelineBuffer = "timeline-buffer";
    public const string TimelineCloseRemaining = "timeline-close-remaining";
    public const string TimelineReviewTopRetake = "timeline-review-top-retake";

    private static readonly string[] ChipIds =
    [
        TimelineStand, TimelineNext, TimelineWhyBehind, TimelineMissed, TimelineOnTrack, TimelineBuffer, TimelineCloseRemaining, TimelineReviewTopRetake
    ];

    public static bool IsKnownChip(string id) => ChipIds.Contains(id);

    public static string QuestionLabel(string id) => id switch
    {
        TimelineStand => "Where do I stand in my 60 days?",
        TimelineNext => "What should I do next?",
        TimelineWhyBehind => "Why am I behind?",
        TimelineMissed => "What did I miss on my last attempt?",
        TimelineOnTrack => "Am I on track to finish in 60 days?",
        TimelineBuffer => "How much buffer do I have left?",
        TimelineCloseRemaining => "How do I close my remaining skills?",
        TimelineReviewTopRetake => "Review missed topics",
        _ => id
    };

    public static void AddBriefing(List<BriefingMessage> messages, FactSheet now, FactSheet? before)
    {
        var timeline = now.RoleReadiness;
        if (timeline is null)
            return;

        messages.Add(StatusMessage(timeline));
        if (before?.RoleReadiness is { } prior)
            AddMilestones(messages, timeline, prior);
        if (timeline.RetakePendingCount > 0)
            messages.AddRange(RetakeCoaching(timeline));
    }

    public static IReadOnlyList<Chip> DynamicChips(FactSheet facts)
    {
        var timeline = facts.RoleReadiness;
        if (timeline is null)
        {
            return
            [
                Chip.Open("open-role", "View my role", "/workspace/role"),
                Chip.Open("open-skills", "Explore my skills", "/workspace/skills"),
            ];
        }

        if (timeline.IsOverdue)
        {
            return
            [
                Chip.Ask(TimelineCloseRemaining, "How do I close my remaining skills?"),
                Chip.Open("open-learning-path", "Open full learning plan", "/workspace/learning-path"),
                Chip.Open("open-home", "Open Home timeline", "/workspace/home"),
            ];
        }

        if (timeline.RetakePendingCount > 0)
        {
            var topName = timeline.Retakes.FirstOrDefault()?.SkillName ?? timeline.UrgentSkills.FirstOrDefault()?.SkillName;
            var label = string.IsNullOrWhiteSpace(topName)
                ? "Review missed topics"
                : $"Review missed topics for {topName}";
            return
            [
                Chip.Open(TimelineReviewTopRetake, label, "/workspace/learning-path"),
                Chip.Ask(TimelineMissed, "What did I miss?"),
                Chip.Ask(TimelineBuffer, "How much buffer do I have left?"),
                Chip.Open("open-learning-path", "Open full learning plan", "/workspace/learning-path"),
            ];
        }

        if (timeline.ClearedGap > 0 || timeline.StartedGap > 0)
        {
            return
            [
                Chip.Ask(TimelineNext, "What should I do next?"),
                Chip.Ask(TimelineWhyBehind, "Why am I behind?"),
                Chip.Open("open-home", "Open Home timeline", "/workspace/home"),
            ];
        }

        return
        [
            Chip.Ask(TimelineBuffer, "Check my 60-day buffer"),
            Chip.Open("open-home", "Open Home timeline", "/workspace/home"),
            Chip.Open("open-learning-path", "Open full learning plan", "/workspace/learning-path"),
        ];
    }

    public static string? MatchFreeTextIntent(string text)
    {
        var normalized = text.Trim().ToLowerInvariant();
        if (normalized.Length < 4)
            return null;
        if (ContainsAny(normalized, "where do i stand", "60 day", "60-day", "readiness window", "day count"))
            return TimelineStand;
        if (ContainsAny(normalized, "what should i do next", "what do i do next", "recommended action"))
            return TimelineNext;
        if (ContainsAny(normalized, "why am i behind", "why behind", "falling behind", "slipping"))
            return TimelineWhyBehind;
        if (ContainsAny(normalized, "what did i miss", "missed on my last", "last attempt", "failed attempt", "retake"))
            return TimelineMissed;
        if (ContainsAny(normalized, "on track to finish", "finish in 60", "finish in time", "weekly momentum", "momentum"))
            return TimelineOnTrack;
        if (ContainsAny(normalized, "buffer", "how much time left", "days left in my window"))
            return TimelineBuffer;
        if (ContainsAny(normalized, "close my remaining", "remaining skills", "overdue"))
            return TimelineCloseRemaining;
        return null;
    }

    public static BriefingMessage? TryAnswer(string chipId, FactSheet facts, int minAnswers)
    {
        if (!IsKnownChip(chipId))
            return null;
        var timeline = facts.RoleReadiness;
        return chipId switch
        {
            TimelineStand => timeline is null
                ? Unassigned()
                : new BriefingMessage("answer", StandText(timeline), TimelineSnapshotCard(timeline), [Chip.Open("open-home", "Open Home", "/workspace/home")]),
            TimelineNext => timeline is null ? Unassigned() : AnswerNext(timeline),
            TimelineWhyBehind => timeline is null ? Unassigned() : AnswerWhyBehind(timeline),
            TimelineMissed => timeline is null ? Unassigned() : AnswerMissed(timeline),
            TimelineOnTrack => timeline is null ? Unassigned() : AnswerOnTrack(timeline),
            TimelineBuffer => timeline is null ? Unassigned() : AnswerBuffer(timeline),
            TimelineCloseRemaining => timeline is null ? Unassigned() : AnswerCloseRemaining(timeline),
            TimelineReviewTopRetake => timeline is null ? Unassigned() : AnswerMissed(timeline),
            _ => null
        };
    }

    public static BriefingMessage AnswerWhatNext(FactSheet facts, AssistantTexts t, int minAnswers)
    {
        if (facts.RoleReadiness is { } timeline)
            return AnswerNext(timeline);
        return FixedAnswers.LegacyWhatNext(facts, t, minAnswers);
    }

    private static BriefingMessage Unassigned() =>
        new("answer", "You do not have an active role assignment yet, so there is no readiness window to measure. Open your role workspace when you are ready.", null,
            [Chip.Open("open-role", "View my role", "/workspace/role")]);

    private static BriefingMessage StatusMessage(FactRoleReadiness timeline)
    {
        var pct = timeline.PctWindowUsed.ToString("0.#", CultureInfo.InvariantCulture);
        var text = timeline.IsOverdue
            ? $"Your role readiness window for {timeline.RoleName} is past day {timeline.WindowDays}. You are on day {timeline.DayCount} ({pct}% of the window used). {timeline.StatusLabel}"
            : $"For {timeline.RoleName}: day {timeline.DayCount} of {timeline.WindowDays} ({pct}% of your readiness window). Cleared {timeline.ActualCleared} of {timeline.TotalSkills} skills (expected {timeline.ExpectedCleared} by today). {timeline.BufferSummary}";
        return new BriefingMessage("role-readiness", text, TimelineSnapshotCard(timeline),
            [Chip.Open("open-home", "Open Home", "/workspace/home"), Chip.Open("open-learning-path", "My learning path", "/workspace/learning-path")]);
    }

    private static void AddMilestones(List<BriefingMessage> messages, FactRoleReadiness now, FactRoleReadiness before)
    {
        var lines = new List<string>();
        var clearedDelta = now.ActualCleared - before.ActualCleared;
        if (clearedDelta > 0)
            lines.Add($"{clearedDelta} skill{(clearedDelta == 1 ? "" : "s")} newly cleared since your last visit.");
        var retakeDelta = now.RetakePendingCount - before.RetakePendingCount;
        if (retakeDelta > 0)
            lines.Add($"{retakeDelta} skill{(retakeDelta == 1 ? "" : "s")} now need a retake after a failed attempt.");
        foreach (var checkpoint in new[] { 25, 50, 75, 100 })
        {
            if (before.PctWindowUsed < checkpoint && now.PctWindowUsed >= checkpoint)
                lines.Add($"You crossed the {checkpoint}% mark of your readiness window.");
        }

        if (lines.Count == 0)
            return;
        messages.Add(new BriefingMessage(
            "role-readiness-change",
            "Since your last visit: " + string.Join(" ", lines),
            null,
            [Chip.Ask(TimelineStand, "Where do I stand in my 60 days?")]));
    }

    private static IEnumerable<BriefingMessage> RetakeCoaching(FactRoleReadiness timeline)
    {
        foreach (var retake in timeline.Retakes.Take(2))
        {
            var topics = retake.MissedSubTopics.Count == 0
                ? "the topics your last attempt flagged"
                : string.Join(", ", retake.MissedSubTopics);
            var startBy = retake.SoftRetakeStartDate is { } date
                ? $"Aim to retake by {Briefing.Date(date)} to protect your window."
                : "Plan your retake soon to stay inside your readiness window.";
            var text =
                $"{retake.SkillName} needs another attempt. Review {topics}. Ready now — no cool-down holds you back. {startBy}";
            yield return new BriefingMessage(
                "role-retake-coach",
                text,
                RetakeReviewCard(retake),
                [Chip.Open("open-learning-path", "Review in learning path", "/workspace/learning-path")]);
        }
    }

    public static Card TimelineSnapshotCard(FactRoleReadiness timeline)
    {
        var rows = new List<CardRow>
        {
            new("Window", $"Day {timeline.DayCount} of {timeline.WindowDays} ({timeline.PctWindowUsed:0.#}%)",
                timeline.IsOverdue ? "gap" : null),
            new("Cleared", $"{timeline.ActualCleared} / expected {timeline.ExpectedCleared}", timeline.ClearedGap > 0 ? "gap" : "good"),
            new("Started", $"{timeline.ActualStarted} / expected {timeline.ExpectedStarted}", timeline.StartedGap > 0 ? "gap" : null),
            new("This week vs last", $"{timeline.ClearedThisWeek} cleared · {timeline.ClearedLastWeek} prior week", null),
            new("Buffer", timeline.BufferSummary, timeline.IsOverdue ? "gap" : null),
        };
        return new Card("timeline_snapshot", "Role readiness snapshot", rows, "/workspace/home", "Open Home");
    }

    public static Card RetakeReviewCard(FactRetakeSkill retake)
    {
        var topics = retake.MissedSubTopics.Count == 0 ? "—" : string.Join(" · ", retake.MissedSubTopics);
        var rows = new List<CardRow>
        {
            new("Skill", retake.SkillName, null),
            new("Review", topics, "gap"),
            new("Retake policy", "Ready now — no cool-down", "good"),
        };
        if (retake.SoftRetakeStartDate is { } date)
            rows.Add(new CardRow("Start retake by", Briefing.Date(date), "muted"));
        return new Card("retake_review", "Retake review", rows, "/workspace/learning-path", "Review in learning path");
    }

    public static Card UrgentSkillsCard(FactRoleReadiness timeline)
    {
        var rows = timeline.UrgentSkills.Take(3).Select(skill =>
        {
            var due = skill.SoftRetakeStartDate is { } d
                ? Briefing.Date(d)
                : skill.LatestStartDate is { } l
                    ? $"Start by {Briefing.Date(l)}"
                    : skill.PendingTrack;
            return new CardRow(skill.SkillName, $"Level {skill.TargetLevel} · {due}", "gap");
        }).ToList();
        return new Card("urgent_skills", "Urgent open skills", rows, "/workspace/learning-path", "Open learning path");
    }

    private static string StandText(FactRoleReadiness timeline)
    {
        var pace = timeline.ClearedGap <= 0 && timeline.StartedGap <= 0
            ? "You are on pace against today's expected cleared and started counts."
            : $"Pace gap: {Math.Max(0, timeline.ClearedGap)} behind on cleared and {Math.Max(0, timeline.StartedGap)} behind on started versus today's plan.";
        return $"Day {timeline.DayCount} of {timeline.WindowDays} for {timeline.RoleName} ({timeline.PctWindowUsed:0.#}% of the window). {pace} {timeline.BufferSummary}";
    }

    private static BriefingMessage AnswerNext(FactRoleReadiness timeline)
    {
        var next = timeline.Next;
        if (next is null)
        {
            return new BriefingMessage(
                "answer",
                timeline.ActualCleared >= timeline.TotalSkills
                    ? "You have cleared every skill in your role plan."
                    : "Open your learning path to see the next open skill in order.",
                UrgentSkillsCard(timeline),
                [Chip.Open("open-learning-path", "Open learning path", "/workspace/learning-path")]);
        }

        var topics = next.MissedSubTopics.Count > 0
            ? $" Review: {string.Join(", ", next.MissedSubTopics)}."
            : "";
        return new BriefingMessage(
            "answer",
            $"Next: {next.SkillName}. {next.ActionText}.{topics}",
            UrgentSkillsCard(timeline),
            [Chip.Open("open-learning-path", $"Open {next.SkillName}", "/workspace/learning-path")]);
    }

    private static BriefingMessage AnswerWhyBehind(FactRoleReadiness timeline)
    {
        var parts = new List<string>();
        if (timeline.ClearedGap > 0)
            parts.Add($"{timeline.ClearedGap} fewer skills cleared than expected by day {timeline.DayCount}");
        if (timeline.StartedGap > 0)
            parts.Add($"{timeline.StartedGap} fewer skills started than expected");
        if (timeline.RetakePendingCount > 0)
            parts.Add($"{timeline.RetakePendingCount} retake-pending after failed attempts");
        var reason = parts.Count == 0 ? "You are not behind on cleared or started counts today." : string.Join("; ", parts) + ".";
        return new BriefingMessage("answer", reason, TimelineSnapshotCard(timeline), [Chip.Open("open-home", "Open Home", "/workspace/home")]);
    }

    private static BriefingMessage AnswerMissed(FactRoleReadiness timeline)
    {
        if (timeline.Retakes.Count == 0 && timeline.RetakePendingCount == 0)
            return new BriefingMessage("answer", "No failed attempts are waiting for a retake right now.", null, []);
        var first = timeline.Retakes.FirstOrDefault();
        var cards = timeline.Retakes.Take(2).Select(RetakeReviewCard).ToList();
        var text = first is null
            ? "Open your learning path to see missed topics from recent attempts."
            : $"On {first.SkillName}, review {(first.MissedSubTopics.Count == 0 ? "the flagged topics" : string.Join(", ", first.MissedSubTopics))}. Ready now — no cool-down.";
        return new BriefingMessage(
            "answer",
            text,
            cards.Count == 1 ? cards[0] : null,
            [Chip.Open("open-learning-path", "Review in learning path", "/workspace/learning-path")]);
    }

    private static BriefingMessage AnswerOnTrack(FactRoleReadiness timeline)
    {
        var week = timeline.ClearedThisWeek >= timeline.ClearedLastWeek
            ? $"You cleared {timeline.ClearedThisWeek} skills this week ({timeline.ClearedLastWeek} the week before) — momentum is holding."
            : $"You cleared {timeline.ClearedThisWeek} skills this week vs {timeline.ClearedLastWeek} last week — pick up the pace to finish on time.";
        var finish = timeline.ProjectedFinishDay is int day
            ? $" At this pace you are projected around day {day} of {timeline.WindowDays}."
            : "";
        return new BriefingMessage(
            "answer",
            week + finish + " " + timeline.BufferSummary,
            TimelineSnapshotCard(timeline),
            [Chip.Ask(TimelineBuffer, "How much buffer is left?")]);
    }

    private static BriefingMessage AnswerBuffer(FactRoleReadiness timeline)
    {
        var buffer = timeline.BufferDays is int days
            ? $"About {days} days of buffer before your due date at the current pace."
            : timeline.BufferSummary;
        return new BriefingMessage("answer", buffer, TimelineSnapshotCard(timeline), [Chip.Open("open-home", "Open Home", "/workspace/home")]);
    }

    private static BriefingMessage AnswerCloseRemaining(FactRoleReadiness timeline)
    {
        var open = timeline.TotalSkills - timeline.ActualCleared;
        return new BriefingMessage(
            "answer",
            timeline.IsOverdue
                ? $"You are past day {timeline.WindowDays} with {open} skill{(open == 1 ? "" : "s")} still open. Focus on the urgent list in your learning path — there is no cool-down on retakes."
                : $"{open} skill{(open == 1 ? "" : "s")} remain. Follow the ordered list in your learning path and use Home to track pace.",
            UrgentSkillsCard(timeline),
            [Chip.Open("open-learning-path", "Open full learning plan", "/workspace/learning-path")]);
    }

    private static bool ContainsAny(string haystack, params string[] needles) =>
        needles.Any(n => haystack.Contains(n, StringComparison.Ordinal));

    /// <summary>Ensure employee JSON responses never expose competency fields.</summary>
    public static void AssertNoCompetencyLeak(string json)
    {
        if (Regex.IsMatch(json, "\"competency", RegexOptions.IgnoreCase))
            throw new InvalidOperationException("Competency field leaked in assistant payload.");
    }
}