namespace SkillHorizon.JobRoles;

public static class EmployeeReadinessTimelineCopy
{
    public static string StatusSummary(RoleReadinessTimelineSnapshot snapshot)
    {
        if (snapshot.IsOverdue)
        {
            return snapshot.RetakePendingCount > 0
                ? $"Your {snapshot.WindowDays}-day window has ended; clear {snapshot.RetakePendingCount} retake-pending skill(s) and finish open assessments."
                : $"Your {snapshot.WindowDays}-day window has ended; finish the remaining open assessments to close out this role.";
        }

        if (snapshot.ClearedGap <= 0 && snapshot.StartedGap <= 0)
            return $"On pace — {snapshot.ActualCleared} of {snapshot.TotalSkills} skills cleared with {snapshot.DaysLeft} days left in your window.";

        if (snapshot.ClearedGap > 0 && snapshot.RetakePendingCount > 0)
            return $"Behind by {snapshot.ClearedGap} cleared skill(s); {snapshot.RetakePendingCount} assessment(s) need a retake after review.";

        if (snapshot.ClearedGap > 0)
            return $"Behind by {snapshot.ClearedGap} cleared skill(s); aim for {TimelineService.TargetAssessmentsPerWeek} assessments per week with {snapshot.DaysLeft} days left.";

        return $"You've started well but {snapshot.StartedGap} skill(s) still need to be underway; {snapshot.DaysLeft} days remain.";
    }

    public static string? SlippageReason(RoleReadinessTimelineSnapshot snapshot, int slippingCount)
    {
        if (snapshot.RetakePendingCount >= 2)
            return $"{snapshot.RetakePendingCount} skills are in a retake loop — review missed topics before the next attempt.";

        if (slippingCount > 0 && snapshot.ClearedGap > 0)
            return $"{slippingCount} skill(s) passed their latest start day without clearing.";

        if (snapshot.ClearedGap > 0)
            return $"Expected {snapshot.ExpectedClearedToday} cleared by now; you have {snapshot.ActualCleared}.";

        return null;
    }

    public static string Motivation(RoleReadinessTimelineSnapshot snapshot, DateTimeOffset assignedAt)
    {
        var buffer = snapshot.BufferForecast.BufferDaysBeforeDue;
        if (snapshot.ActualCleared >= snapshot.TotalSkills)
            return "All role skills are cleared — keep evidence current if assessments change.";

        if (buffer is >= 7)
            return $"At {TimelineService.TargetAssessmentsPerWeek} assessments per week you still have about {buffer} days of buffer before the due date.";

        if (buffer is > 0)
            return $"Buffer is tight ({buffer} day(s)); prioritize retakes and the next open assessment.";

        if (snapshot.BufferForecast.ProjectedFinishDay is int finishDay && finishDay > snapshot.WindowDays)
            return "Current pace projects finishing after your due date — pick up retakes and new assessments this week.";

        return $"Keep to {TimelineService.TargetAssessmentsPerWeek} assessments per week to stay inside your readiness window.";
    }

    public static string StatusLabel(string status) =>
        status switch
        {
            RoleAssignmentSkillProgressStatus.Cleared => "Cleared",
            RoleAssignmentSkillProgressStatus.RetakePending => "Retake pending",
            RoleAssignmentSkillProgressStatus.AssessmentPending => "Assessment ready",
            RoleAssignmentSkillProgressStatus.BenchmarkLearning => "Benchmark learning",
            _ => "Not started"
        };

    public static string WorkType(string status) =>
        status switch
        {
            RoleAssignmentSkillProgressStatus.BenchmarkLearning => "benchmark_learning",
            RoleAssignmentSkillProgressStatus.Cleared => "assessment",
            _ => "assessment"
        };

    public static string PendingTrack(string status) =>
        status switch
        {
            RoleAssignmentSkillProgressStatus.RetakePending => "retake_pending",
            RoleAssignmentSkillProgressStatus.BenchmarkLearning => "benchmark_learning",
            RoleAssignmentSkillProgressStatus.AssessmentPending => "assessment_pending",
            RoleAssignmentSkillProgressStatus.NotStarted => "benchmark_learning",
            _ => "assessment_pending"
        };
}