namespace SkillHorizon.JobRoles;

public static class TimelineService
{
    public const int DefaultWindowDays = 60;
    public const int StartedLeadDays = 10;
    public const int TargetAssessmentsPerWeek = 2;
    private static readonly int[] CheckpointPercents = [25, 50, 75];

    public static RoleReadinessTimelineSnapshot Build(
        RoleReadinessTimelineAssignment assignment,
        IReadOnlyList<RoleReadinessSkillProgressRow> skills,
        IReadOnlyList<RoleReadinessAssessmentEvent> assessmentEvents,
        DateTimeOffset? nowUtc = null)
    {
        var now = nowUtc ?? DateTimeOffset.UtcNow;
        var windowDays = assignment.WindowDays > 0 ? assignment.WindowDays : DefaultWindowDays;
        var dayCount = ElapsedWholeDays(assignment.AssignedAt, now);
        var daysLeft = Math.Max(0, windowDays - dayCount);
        var pctUsed = windowDays == 0 ? 0m : Math.Round((decimal)dayCount / windowDays * 100m, 2);
        var isOverdue = dayCount > windowDays;

        var total = skills.Count;
        var actualCleared = skills.Count(s => s.Status == RoleAssignmentSkillProgressStatus.Cleared);
        var actualStarted = skills.Count(s => s.Status != RoleAssignmentSkillProgressStatus.NotStarted);
        var retakePending = skills.Count(s => s.Status == RoleAssignmentSkillProgressStatus.RetakePending);
        var takenCount = skills.Count(s =>
            s.Status is RoleAssignmentSkillProgressStatus.AssessmentPending
                or RoleAssignmentSkillProgressStatus.RetakePending
                or RoleAssignmentSkillProgressStatus.Cleared);
        var failedCount = skills.Count(s =>
            s.LastFailedAt is not null && s.Status != RoleAssignmentSkillProgressStatus.Cleared);

        var expectedClearedToday = ExpectedCount(dayCount, windowDays, total);
        var expectedStartedToday = ExpectedCount(dayCount + StartedLeadDays, windowDays, total);
        var clearedGap = expectedClearedToday - actualCleared;
        var startedGap = expectedStartedToday - actualStarted;

        var checkpoints = CheckpointPercents
            .Select(percent =>
            {
                var checkpointDay = (int)Math.Ceiling(windowDays * (percent / 100.0));
                return new RoleReadinessTimelineCheckpoint(
                    percent,
                    checkpointDay,
                    ExpectedCount(checkpointDay, windowDays, total),
                    ExpectedCount(checkpointDay + StartedLeadDays, windowDays, total));
            })
            .ToList();

        var weekly = BuildWeeklyActivity(skills, assessmentEvents, now);
        var buffer = BuildBufferForecast(dayCount, windowDays, assignment.DueAt, total, actualCleared, now);
        var urgent = BuildUrgentOpenSkills(skills, assignment.AssignedAt);

        return new RoleReadinessTimelineSnapshot(
            dayCount,
            windowDays,
            daysLeft,
            pctUsed,
            isOverdue,
            total,
            actualCleared,
            actualStarted,
            takenCount,
            failedCount,
            retakePending,
            clearedGap,
            startedGap,
            expectedClearedToday,
            expectedStartedToday,
            checkpoints,
            weekly,
            buffer,
            urgent);
    }

    public static int ExpectedCount(int day, int windowDays, int totalSkills)
    {
        if (totalSkills <= 0 || windowDays <= 0)
            return 0;
        var scaled = Math.Ceiling(day / (double)windowDays * totalSkills);
        return (int)Math.Min(scaled, totalSkills);
    }

    public static int ElapsedWholeDays(DateTimeOffset assignedAt, DateTimeOffset now)
    {
        var span = now - assignedAt;
        return span.TotalDays < 0 ? 0 : (int)Math.Floor(span.TotalDays);
    }

    private static RoleReadinessWeeklyActivity BuildWeeklyActivity(
        IReadOnlyList<RoleReadinessSkillProgressRow> skills,
        IReadOnlyList<RoleReadinessAssessmentEvent> assessmentEvents,
        DateTimeOffset now)
    {
        var last7Start = now.AddDays(-7);
        var prior7Start = now.AddDays(-14);

        int InRange(DateTimeOffset t, DateTimeOffset start, DateTimeOffset end) =>
            t >= start && t < end ? 1 : 0;

        var clearedLast = assessmentEvents.Count(e => e.ClearedSkill && InRange(e.OccurredAt, last7Start, now) == 1);
        var clearedPrior = assessmentEvents.Count(e => e.ClearedSkill && InRange(e.OccurredAt, prior7Start, last7Start) == 1);
        var attemptsLast = assessmentEvents.Count(e => InRange(e.OccurredAt, last7Start, now) == 1);
        var attemptsPrior = assessmentEvents.Count(e => InRange(e.OccurredAt, prior7Start, last7Start) == 1);
        var startedLast = skills.Count(s =>
            s.StartedAt is DateTimeOffset started && InRange(started, last7Start, now) == 1);

        return new RoleReadinessWeeklyActivity(
            clearedLast,
            clearedPrior,
            attemptsLast,
            attemptsPrior,
            startedLast);
    }

    private static RoleReadinessBufferForecast BuildBufferForecast(
        int dayCount,
        int windowDays,
        DateTimeOffset dueAt,
        int totalSkills,
        int actualCleared,
        DateTimeOffset now)
    {
        var remaining = Math.Max(0, totalSkills - actualCleared);
        if (remaining == 0)
        {
            return new RoleReadinessBufferForecast(
                TargetAssessmentsPerWeek,
                dayCount,
                Math.Max(0, (int)Math.Floor((dueAt - now).TotalDays)));
        }

        var weeksNeeded = (int)Math.Ceiling(remaining / (double)TargetAssessmentsPerWeek);
        var projectedFinishDay = dayCount + weeksNeeded * 7;
        var bufferDays = windowDays - projectedFinishDay;
        return new RoleReadinessBufferForecast(TargetAssessmentsPerWeek, projectedFinishDay, bufferDays);
    }

    private static IReadOnlyList<RoleReadinessUrgentSkill> BuildUrgentOpenSkills(
        IReadOnlyList<RoleReadinessSkillProgressRow> skills,
        DateTimeOffset assignedAt)
    {
        static DateOnly? DayToDate(DateTimeOffset assigned, int? dayOffset)
        {
            if (dayOffset is null)
                return null;
            return DateOnly.FromDateTime(assigned.UtcDateTime.Date.AddDays(dayOffset.Value));
        }

        var open = skills
            .Where(s => s.Status != RoleAssignmentSkillProgressStatus.Cleared)
            .OrderBy(s => s.Status == RoleAssignmentSkillProgressStatus.RetakePending ? 0 : 1)
            .ThenBy(s => s.SoftRetakeStartDay ?? int.MaxValue)
            .ThenBy(s => s.LatestStartDay ?? int.MaxValue)
            .ThenBy(s => s.SortOrder)
            .Select(s => new RoleReadinessUrgentSkill(
                s.SkillCode,
                s.SkillName,
                s.Status,
                s.MissedSubTopics,
                s.SoftRetakeStartDay,
                DayToDate(assignedAt, s.SoftRetakeStartDay),
                s.LatestStartDay))
            .ToList();
        return open;
    }

    public static int ComputeLatestStartDay(int sortOrder, int totalSkills, int windowDays)
    {
        if (totalSkills <= 0)
            return 0;
        var slot = sortOrder + 1;
        return (int)Math.Ceiling(slot / (double)totalSkills * windowDays);
    }
}