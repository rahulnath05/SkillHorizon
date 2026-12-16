extern alias LearningHost;

using System.Text.RegularExpressions;
using LearningHost::SkillHorizon.Learning.Assistant;
using Xunit;

namespace SkillHorizon.Framework.Tests;

/// <summary>
/// ADR-019 and ADR-020. The briefing and the reply check are pure, so they are
/// proved without a database or a model.
/// </summary>
public sealed class AssistantBriefingTests
{
    private static readonly DateOnly Today = new(2026, 12, 3);

    // The wording is the seed in the progress migration, so these tests check what a new zone says.
    private static readonly AssistantTexts Texts = SeedTexts();
    private static readonly BriefingContext Context = new(Texts, "Mira", 7);
    private static readonly IReadOnlyList<string> LevelWords = Texts.List("check.level-words");

    private static AssistantTexts SeedTexts()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(System.IO.Path.Combine(directory.FullName, "SkillHorizon.slnx")))
            directory = directory.Parent;
        var sql = File.ReadAllText(System.IO.Path.Combine(directory!.FullName, "src", "building-blocks", "SkillHorizon.Database", "Scripts", "Progress", "0005_assistant_tables.sql"));
        var rows = Regex.Matches(sql, @"\('([a-z.\-]+)', \$t\$(.*?)\$t\$", RegexOptions.Singleline)
            .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value);
        return new AssistantTexts(rows);
    }

    private static readonly FactSkill[] Skills =
    [
        new("e-01", "Analytics engineering", 2, "Working", 3, "Practitioner"),
        new("e-02", "Python", 1, "Aware", 3, "Practitioner")
    ];

    private static FactSheet Facts(FactSitting? sitting = null, FactResult? result = null, FactPath? path = null, DateOnly? today = null) =>
        new("person-1", today ?? Today, Skills, sitting, result, path);

    private static FactResult Sealed(bool pythonMeasured = false) => new(
        Guid.Parse("11111111-1111-1111-1111-111111111111"),
        new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero),
        [
            new("e-01", "Analytics engineering", true, 3, "Practitioner", 3),
            new("e-02", "Python", pythonMeasured, pythonMeasured ? 2 : 0, pythonMeasured ? "Working" : "", 1)
        ]);

    private static FactPath Path(DateOnly due, string status = "assigned", bool evidence = false, bool validated = false) => new(
        Guid.Parse("22222222-2222-2222-2222-222222222222"),
        new DateTimeOffset(2026, 12, 2, 11, 0, 0, TimeSpan.Zero),
        [new(Guid.Parse("33333333-3333-3333-3333-333333333333"), "Python for analysts", "e-02", status, due, evidence, validated)]);

    [Fact]
    public void First_visit_greets_and_hands_off_to_the_assessment()
    {
        var messages = Briefing.Build(Facts(), null, Context);
        Assert.Equal(["welcome", "sources", "start"], messages.Select(message => message.Kind));
        Assert.Contains("2 skills", messages[2].Text);
        Assert.Contains(messages[2].Chips, chip => chip.Target == "/workspace/assessment");
    }

    [Fact]
    public void Nothing_changed_says_so()
    {
        var facts = Facts();
        var messages = Briefing.Build(facts, facts, Context);
        Assert.Equal("no-change", Assert.Single(messages).Kind);
    }

    [Fact]
    public void Open_sitting_is_reported_once_until_it_moves()
    {
        var open = new FactSitting(Guid.NewGuid(), "open", 1, 2, DateTimeOffset.UtcNow);
        var first = Briefing.Build(Facts(open), Facts(), Context);
        Assert.Equal("sitting-open", Assert.Single(first).Kind);
        Assert.Contains("1 of 2 areas", first[0].Text);
        var again = Briefing.Build(Facts(open), Facts(open), Context);
        Assert.Equal("no-change", Assert.Single(again).Kind);
    }

    [Fact]
    public void Ready_sitting_asks_to_seal()
    {
        var ready = new FactSitting(Guid.NewGuid(), "open", 2, 2, DateTimeOffset.UtcNow);
        Assert.Equal("sitting-ready", Assert.Single(Briefing.Build(Facts(ready), Facts(), Context)).Kind);
    }

    [Fact]
    public void Sealed_result_reads_back_and_names_each_area_not_measured()
    {
        var messages = Briefing.Build(Facts(result: Sealed()), Facts(), Context);
        Assert.Equal(["result-sealed", "not-measured"], messages.Select(message => message.Kind));
        Assert.Contains("1 of 2 areas measured; 1 at or above target", messages[0].Text);
        Assert.Contains("Python is not measured", messages[1].Text);
        Assert.Contains(messages[0].Chips, chip => chip.Id == "open-path");
    }

    [Fact]
    public void A_sealed_result_is_not_repeated()
    {
        var facts = Facts(result: Sealed());
        Assert.Equal("no-change", Assert.Single(Briefing.Build(facts, facts, Context)).Kind);
    }

    [Fact]
    public void Path_built_names_the_first_due_step()
    {
        var before = Facts(result: Sealed());
        var now = Facts(result: Sealed(), path: Path(Today.AddDays(20)));
        var message = Assert.Single(Briefing.Build(now, before, Context));
        Assert.Equal("path-built", message.Kind);
        Assert.Contains("Python for analysts, is due 23 December 2026", message.Text);
    }

    [Fact]
    public void Step_due_soon_then_late_each_reported_once()
    {
        var path = Path(Today.AddDays(3));
        var before = Facts(result: Sealed(), path: path, today: Today.AddDays(-10));
        var soon = Briefing.Build(Facts(result: Sealed(), path: path), before, Context);
        Assert.Equal("step-due", Assert.Single(soon).Kind);

        var later = Today.AddDays(5);
        var late = Briefing.Build(Facts(result: Sealed(), path: path, today: later), Facts(result: Sealed(), path: path), Context);
        Assert.Equal("step-late", Assert.Single(late).Kind);

        var still = Briefing.Build(Facts(result: Sealed(), path: path, today: later.AddDays(1)), Facts(result: Sealed(), path: path, today: later), Context);
        Assert.Equal("no-change", Assert.Single(still).Kind);
    }

    [Fact]
    public void Evidence_waiting_then_validated()
    {
        var due = Today.AddDays(20);
        var open = Facts(result: Sealed(), path: Path(due));
        var waiting = Facts(result: Sealed(), path: Path(due, "completed", evidence: true));
        Assert.Equal("evidence-waiting", Assert.Single(Briefing.Build(waiting, open, Context)).Kind);
        var confirmed = Facts(result: Sealed(), path: Path(due, "completed", evidence: true, validated: true));
        Assert.Equal("step-validated", Assert.Single(Briefing.Build(confirmed, waiting, Context)).Kind);
    }

    [Fact]
    public void Reply_check_accepts_numbers_and_dates_from_the_record()
    {
        var facts = Facts(result: Sealed(), path: Path(Today.AddDays(20)));
        var outcome = ReplyCheck.Check("Your result was sealed on 2 December 2026. Analytics engineering is at Practitioner, and Python for analysts is due 23 December 2026.", facts, "how am I doing?", LevelWords);
        Assert.True(outcome.Passed, string.Join(",", outcome.Unknown));
    }

    [Fact]
    public void Reply_check_rejects_an_invented_number_or_level()
    {
        var facts = Facts(result: Sealed());
        Assert.False(ReplyCheck.Check("You scored 87 percent on Python.", facts, "how did I do?", LevelWords).Passed);
        Assert.False(ReplyCheck.Check("You are Advanced in Python.", facts, "how did I do?", LevelWords).Passed);
    }

    [Fact]
    public void Reply_check_ignores_digits_inside_ids()
    {
        var facts = Facts(result: Sealed());
        Assert.False(ReplyCheck.Check("You have 1111 points.", facts, "points?", LevelWords).Passed);
    }

    [Fact]
    public void Fixed_answer_why_not_measured_lists_the_areas()
    {
        var answer = FixedAnswers.Answer(FixedAnswers.WhyNotMeasured, Facts(result: Sealed()), Texts, 3);
        Assert.Contains("at least 3 answers", answer.Text);
        Assert.Equal("Python", Assert.Single(answer.Card!.Rows).Label);
    }
}
