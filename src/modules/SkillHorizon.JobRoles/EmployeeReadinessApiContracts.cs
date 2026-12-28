namespace SkillHorizon.JobRoles;

public interface IEmployeeHomeTimeline
{
    Task<EmployeeHomeTimelineResponse> LoadHomeTimelineAsync(
        string employeeId,
        DateOnly asOf,
        DateTimeOffset? nowUtc,
        CancellationToken cancellationToken);
}

public interface IEmployeeRoleLearningPathList
{
    Task<EmployeeRoleLearningPathResponse> LoadRoleLearningPathAsync(
        string employeeId,
        DateOnly asOf,
        DateTimeOffset? nowUtc,
        CancellationToken cancellationToken);
}

public sealed record EmployeeHomeTimelineResponse(bool HasActiveRole, EmployeeHomeTimelinePayload? Timeline);

public sealed record EmployeeHomeTimelinePayload(
    EmployeeHomeTimelineRoleHeader Role,
    string StatusSummary,
    EmployeeHomeTimelineMetrics Metrics,
    IReadOnlyList<EmployeeHomeTimelineCheckpointItem> Checkpoints,
    string? SlippageReason,
    EmployeeHomeTimelineNextAction? NextAction,
    IReadOnlyList<EmployeeHomeTimelineUrgentSkill> UrgentSkills,
    EmployeeHomeTimelineWeeklyActivity WeeklyActivity,
    EmployeeHomeTimelineBufferForecast BufferForecast);

public sealed record EmployeeHomeTimelineRoleHeader(
    string RoleName,
    DateTimeOffset AssignedAt,
    DateTimeOffset DueAt,
    int WindowDays,
    int DayCount,
    int DaysLeft,
    decimal PctWindowUsed,
    bool IsOverdue,
    EmployeeHomeTimelineRetakePolicy RetakePolicy);

public sealed record EmployeeHomeTimelineRetakePolicy(int CooldownDays);

public sealed record EmployeeHomeTimelineMetrics(
    int ExpectedCleared,
    int ActualCleared,
    int ClearedGap,
    int ExpectedStarted,
    int ActualStarted,
    int StartedGap,
    int TakenCount,
    int RetakePendingCount,
    int TotalSkills);

public sealed record EmployeeHomeTimelineCheckpointItem(
    int CheckpointPercent,
    int CheckpointDay,
    int ExpectedCleared,
    int ExpectedStarted);

public sealed record EmployeeHomeTimelineNextAction(
    string SkillCode,
    string SkillName,
    int CurrentLevel,
    int TargetLevel,
    string ActionText,
    IReadOnlyList<string> MissedSubTopics,
    DateOnly? StartByDate,
    int? SoftRetakeStartDay,
    int? LatestStartDay);

public sealed record EmployeeHomeTimelineUrgentSkill(
    string SkillCode,
    string SkillName,
    int TargetLevel,
    string PendingTrack,
    IReadOnlyList<string> MissedSubTopics,
    DateOnly? SoftRetakeStartDate,
    DateOnly? LatestStartDate,
    int? LatestStartDay);

public sealed record EmployeeHomeTimelineWeeklyActivity(
    int ClearedThisWeek,
    int ClearedLastWeek,
    int AttemptsThisWeek,
    int AttemptsLastWeek,
    int StartedThisWeek,
    EmployeeHomeTimelineOpenTrackBreakdown OpenByTrack);

public sealed record EmployeeHomeTimelineOpenTrackBreakdown(
    int RetakePending,
    int BenchmarkLearning,
    int AssessmentPending,
    int NotStarted);

public sealed record EmployeeHomeTimelineBufferForecast(
    int? ProjectedFinishDay,
    DateOnly? ProjectedFinishDate,
    int? BufferDays,
    string MotivationSentence);

public sealed record EmployeeRoleLearningPathResponse(bool HasActiveRole, EmployeeRoleLearningPathPayload? LearningPath);

public sealed record EmployeeRoleLearningPathPayload(
    EmployeeHomeTimelineRoleHeader Role,
    IReadOnlyList<EmployeeRoleLearningPathSkill> Skills,
    EmployeeRoleLearningPathFilterCounts FilterCounts,
    IReadOnlyList<EmployeeRoleLearningPathAlert> Alerts);

public sealed record EmployeeRoleLearningPathSkill(
    string SkillCode,
    string SkillName,
    int CurrentLevel,
    int TargetLevel,
    string Status,
    string WorkType,
    string StatusLabel,
    IReadOnlyList<string> MissedSubTopics,
    DateOnly? LatestStartDate,
    DateOnly? SoftRetakeStartDate,
    int? LatestStartDay,
    bool IsSlipping,
    bool IsCore);

public sealed record EmployeeRoleLearningPathFilterCounts(
    int AllOpen,
    int RetakePending,
    int BenchmarkLearning,
    int AssessmentPending,
    int Cleared);

public sealed record EmployeeRoleLearningPathAlert(
    string SkillCode,
    string SkillName,
    string AlertKind,
    string Message);