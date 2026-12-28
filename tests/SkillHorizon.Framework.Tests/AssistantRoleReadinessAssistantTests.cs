extern alias LearningHost;

using LearningHost::SkillHorizon.Learning.Assistant;

namespace SkillHorizon.Framework.Tests;

public sealed class AssistantRoleReadinessAssistantTests
{
    private static FactRoleReadiness OnPace() => new(
        "Data Engineer",
        10,
        60,
        16.7m,
        false,
        "On pace",
        "About 18 days of buffer.",
        2,
        2,
        0,
        4,
        4,
        0,
        0,
        10,
        1,
        0,
        18,
        42,
        [],
        [],
        new FactNextSkill("Skill A", "Start benchmark learning.", []));

    [Fact]
    public void On_pace_dynamic_chips_include_buffer_and_home()
    {
        var facts = new FactSheet("e", new DateOnly(2026, 12, 28), [], null, null, null, null, OnPace());
        var chips = RoleReadinessAssistant.DynamicChips(facts);
        Assert.Contains(chips, c => c.Id == RoleReadinessAssistant.TimelineBuffer);
        Assert.Contains(chips, c => c.Target == "/workspace/home");
    }

    [Fact]
    public void Retake_pending_chips_name_review_path()
    {
        var timeline = OnPace() with
        {
            RetakePendingCount = 2,
            Retakes = [new FactRetakeSkill("Python", ["Joins", "Windows"], new DateOnly(2026, 12, 30), 22)]
        };
        var facts = new FactSheet("e", new DateOnly(2026, 12, 28), [], null, null, null, null, timeline);
        var chips = RoleReadinessAssistant.DynamicChips(facts);
        Assert.Contains(chips, c => c.Action == "open" && c.Target == "/workspace/learning-path");
        Assert.Contains(chips, c => c.Id == RoleReadinessAssistant.TimelineMissed);
    }

    [Fact]
    public void Unassigned_chips_open_role_and_skills()
    {
        var facts = new FactSheet("e", new DateOnly(2026, 12, 28), [], null, null, null, null, null);
        var chips = RoleReadinessAssistant.DynamicChips(facts);
        Assert.Equal(2, chips.Count);
        Assert.Contains(chips, c => c.Target == "/workspace/role");
    }

    [Fact]
    public void Timeline_snapshot_card_uses_home_link()
    {
        var card = RoleReadinessAssistant.TimelineSnapshotCard(OnPace());
        Assert.Equal("timeline_snapshot", card.Kind);
        Assert.Equal("/workspace/home", card.Link);
    }

    [Fact]
    public void Free_text_maps_to_timeline_stand_intent()
    {
        Assert.Equal(RoleReadinessAssistant.TimelineStand, RoleReadinessAssistant.MatchFreeTextIntent("Where do I stand in my 60 days?"));
        Assert.Equal(RoleReadinessAssistant.TimelineMissed, RoleReadinessAssistant.MatchFreeTextIntent("what did I miss on my last attempt?"));
    }

    [Fact]
    public void Retake_review_card_states_no_cooldown()
    {
        var card = RoleReadinessAssistant.RetakeReviewCard(new FactRetakeSkill("SQL", ["CTEs"], new DateOnly(2026, 12, 29), 20));
        Assert.Contains(card.Rows, r => r.Value.Contains("no cool-down", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("/workspace/learning-path", card.Link);
    }
}