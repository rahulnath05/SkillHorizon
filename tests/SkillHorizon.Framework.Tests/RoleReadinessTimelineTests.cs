using SkillHorizon.JobRoles;

namespace SkillHorizon.Framework.Tests;

public sealed class RoleReadinessTimelineTests
{
    private static readonly DateTimeOffset AssignmentStart = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Day_10_is_on_pace_for_default_60_day_window()
    {
        var skills = BuildUniformSkills(10);
        var now = AssignmentStart.AddDays(10);
        var snapshot = BuildSnapshot(skills, [], now, windowDays: 60);

        Assert.Equal(10, snapshot.DayCount);
        Assert.Equal(60, snapshot.WindowDays);
        Assert.Equal(50, snapshot.DaysLeft);
        Assert.False(snapshot.IsOverdue);
        Assert.Equal(2, snapshot.ExpectedClearedToday);
        Assert.Equal(4, snapshot.ExpectedStartedToday);
        Assert.Equal(0, snapshot.ActualCleared);
        Assert.Equal(2, snapshot.ClearedGap);
    }

    [Fact]
    public void Day_19_agentic_ten_skill_two_failed_retakes()
    {
        var skillCodes = new[]
        {
            "PRG-014", "AIM-145", "AIM-148", "AIM-146", "AIM-152",
            "AIM-150", "AIM-153", "AIM-158", "AIM-149", "AIM-159",
        };
        var skills = skillCodes
            .Select((code, index) => new RoleReadinessSkillProgressRow(
                code,
                $"Skill {code}",
                index < 2 ? RoleAssignmentSkillProgressStatus.RetakePending : RoleAssignmentSkillProgressStatus.NotStarted,
                index < 2 ? AssignmentStart.AddDays(15) : null,
                null,
                index < 2 ? AssignmentStart.AddDays(19) : null,
                TimelineService.ComputeLatestStartDay(index, 10, 60),
                index < 2 ? RoleReadinessSoftRetake.ComputeSoftStartDay(19, 60, 8) : null,
                index switch
                {
                    0 => new[] { "AIM-145-L1-ST1", "AIM-145-L1-ST2" },
                    1 => new[] { "AIM-148-L2-ST3" },
                    _ => Array.Empty<string>(),
                },
                index))
            .ToList();

        var events = new[]
        {
            new RoleReadinessAssessmentEvent(skillCodes[0], AssignmentStart.AddDays(18), false),
            new RoleReadinessAssessmentEvent(skillCodes[1], AssignmentStart.AddDays(19), false),
        };

        var now = AssignmentStart.AddDays(19);
        var snapshot = BuildSnapshot(skills, events, now, windowDays: 60);

        Assert.Equal(19, snapshot.DayCount);
        Assert.Equal(0, snapshot.ActualCleared);
        Assert.Equal(2, snapshot.RetakePendingCount);
        Assert.Equal(2, snapshot.TakenCount);
        Assert.Equal(2, snapshot.FailedCount);
        Assert.Equal(2, snapshot.UrgentOpenSkills.Count(skill => skill.Status == RoleAssignmentSkillProgressStatus.RetakePending));
        Assert.All(
            snapshot.UrgentOpenSkills.Where(skill => skill.Status == RoleAssignmentSkillProgressStatus.RetakePending),
            skill => Assert.NotEmpty(skill.MissedSubTopics));
        Assert.Equal(22, snapshot.UrgentOpenSkills[0].SoftRetakeStartDay);
    }

    [Fact]
    public void Day_30_and_45_checkpoints()
    {
        var skills = BuildUniformSkills(10);
        var day30 = BuildSnapshot(skills, [], AssignmentStart.AddDays(30));
        Assert.Equal(5, day30.ExpectedClearedToday);
        Assert.Equal(7, day30.ExpectedStartedToday);
        var checkpoint30 = day30.Checkpoints.Single(c => c.CheckpointPercent == 50);
        Assert.Equal(30, checkpoint30.CheckpointDay);
        Assert.Equal(5, checkpoint30.ExpectedCleared);
        Assert.Equal(7, checkpoint30.ExpectedStarted);

        var day45 = BuildSnapshot(skills, [], AssignmentStart.AddDays(45));
        Assert.Equal(8, day45.ExpectedClearedToday);
        Assert.Equal(10, day45.ExpectedStartedToday);
        var checkpoint75 = day45.Checkpoints.Single(c => c.CheckpointPercent == 75);
        Assert.Equal(45, checkpoint75.CheckpointDay);
    }

    [Fact]
    public void Day_62_marks_overdue()
    {
        var snapshot = BuildSnapshot(BuildUniformSkills(10), [], AssignmentStart.AddDays(62));
        Assert.True(snapshot.IsOverdue);
        Assert.Equal(62, snapshot.DayCount);
        Assert.Equal(0, snapshot.DaysLeft);
    }

    [Fact]
    public void Custom_90_day_window_scales_expectations()
    {
        var skills = BuildUniformSkills(10);
        var snapshot = BuildSnapshot(skills, [], AssignmentStart.AddDays(30), windowDays: 90);
        Assert.Equal(90, snapshot.WindowDays);
        Assert.Equal(4, snapshot.ExpectedClearedToday);
        Assert.Equal(5, snapshot.ExpectedStartedToday);
        var checkpoint50 = snapshot.Checkpoints.Single(c => c.CheckpointPercent == 50);
        Assert.Equal(45, checkpoint50.CheckpointDay);
    }

    private static RoleReadinessTimelineSnapshot BuildSnapshot(
        IReadOnlyList<RoleReadinessSkillProgressRow> skills,
        IReadOnlyList<RoleReadinessAssessmentEvent> events,
        DateTimeOffset now,
        int windowDays = 60)
    {
        var assignment = new RoleReadinessTimelineAssignment(
            AssignmentStart,
            AssignmentStart.AddDays(windowDays),
            windowDays);
        return TimelineService.Build(assignment, skills, events, now);
    }

    private static List<RoleReadinessSkillProgressRow> BuildUniformSkills(int count)
    {
        return Enumerable.Range(0, count)
            .Select(index => new RoleReadinessSkillProgressRow(
                $"SKILL-{index + 1:D2}",
                $"Skill {index + 1}",
                RoleAssignmentSkillProgressStatus.NotStarted,
                null,
                null,
                null,
                TimelineService.ComputeLatestStartDay(index, count, 60),
                null,
                [],
                index))
            .ToList();
    }
}