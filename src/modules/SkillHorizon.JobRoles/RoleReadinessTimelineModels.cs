namespace SkillHorizon.JobRoles;

public sealed record RoleReadinessTimelineAssignment(
    DateTimeOffset AssignedAt,
    DateTimeOffset DueAt,
    int WindowDays);

public sealed record RoleReadinessSkillProgressRow(
    string SkillCode,
    string SkillName,
    string Status,
    DateTimeOffset? StartedAt,
    DateTimeOffset? ClearedAt,
    DateTimeOffset? LastFailedAt,
    int? LatestStartDay,
    int? SoftRetakeStartDay,
    IReadOnlyList<string> MissedSubTopics,
    int SortOrder);

public sealed record RoleReadinessAssessmentEvent(
    string SkillCode,
    DateTimeOffset OccurredAt,
    bool ClearedSkill);

public sealed record RoleReadinessTimelineCheckpoint(
    int CheckpointPercent,
    int CheckpointDay,
    int ExpectedCleared,
    int ExpectedStarted);

public sealed record RoleReadinessWeeklyActivity(
    int ClearedLast7Days,
    int ClearedPrior7Days,
    int AttemptsLast7Days,
    int AttemptsPrior7Days,
    int SkillsStartedLast7Days);

public sealed record RoleReadinessBufferForecast(
    int TargetAssessmentsPerWeek,
    int? ProjectedFinishDay,
    int? BufferDaysBeforeDue);

public sealed record RoleReadinessUrgentSkill(
    string SkillCode,
    string SkillName,
    string Status,
    IReadOnlyList<string> MissedSubTopics,
    int? SoftRetakeStartDay,
    DateOnly? SoftRetakeStartBy,
    int? LatestStartDay);

public sealed record RoleReadinessTimelineSnapshot(
    int DayCount,
    int WindowDays,
    int DaysLeft,
    decimal PctWindowUsed,
    bool IsOverdue,
    int TotalSkills,
    int ActualCleared,
    int ActualStarted,
    int TakenCount,
    int FailedCount,
    int RetakePendingCount,
    int ClearedGap,
    int StartedGap,
    int ExpectedClearedToday,
    int ExpectedStartedToday,
    IReadOnlyList<RoleReadinessTimelineCheckpoint> Checkpoints,
    RoleReadinessWeeklyActivity WeeklyActivity,
    RoleReadinessBufferForecast BufferForecast,
    IReadOnlyList<RoleReadinessUrgentSkill> UrgentOpenSkills);