namespace SkillHorizon.JobRoles;

public interface IJobRoles
{
    Task<RoleList> ListAsync(string? status, string? competency, string? query, CancellationToken cancellationToken);

    Task<RoleDetail> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<RoleSaveResult> CreateAsync(RoleWrite write, string actor, CancellationToken cancellationToken);

    Task<RoleSaveResult> UpdateAsync(Guid id, RoleWrite write, string actor, CancellationToken cancellationToken);

    Task<SubmitResult> SubmitAsync(Guid id, IReadOnlyList<Guid> variantIds, string? comment, string actor, CancellationToken cancellationToken);

    Task<VariantStatusResult> DecideAsync(Guid variantId, string decision, string? comment, string actor, CancellationToken cancellationToken);

    Task<BulkDecideResult> DecideBulkAsync(IReadOnlyList<Guid> variantIds, string decision, string? comment, string actor, CancellationToken cancellationToken);

    Task<ActivateResult> ActivateAsync(Guid variantId, DateOnly effectiveFrom, string actor, CancellationToken cancellationToken);

    Task<AssignmentResult> AssignAsync(AssignmentWrite write, string actor, bool learningAndDevelopment, CancellationToken cancellationToken);

    Task<ReadinessResult> ReadinessAsync(string employeeId, DateOnly asOf, string type, string viewer, string workspace, CancellationToken cancellationToken);

    Task<int> SeedAsync(CancellationToken cancellationToken);

    Task<RoleListSummary> ListSummaryAsync(string? competency, CancellationToken cancellationToken);

    Task<SubmitResult> SubmitVersionsAsync(IReadOnlyList<Guid> variantVersionIds, string? comment, string actor, CancellationToken cancellationToken);

    Task<VariantStatusResult> DecideReviewAsync(Guid variantId, string decision, string? comment, string actor, CancellationToken cancellationToken);

    Task<ActivationQueue> GetActivationQueueAsync(CancellationToken cancellationToken);

    Task<ActivateResult> ActivateVersionAsync(Guid variantVersionId, DateOnly effectiveFrom, string actor, CancellationToken cancellationToken);

    Task<BulkActivateResult> ActivateVersionsAsync(IReadOnlyList<Guid> variantVersionIds, DateOnly effectiveFrom, string actor, CancellationToken cancellationToken);

    Task CancelScheduledAsync(Guid variantVersionId, string actor, CancellationToken cancellationToken);

    Task<Guid> ReviseVariantAsync(Guid variantId, string actor, CancellationToken cancellationToken);

    Task<BenchmarkCycleResult> StartBenchmarkCycleAsync(string name, DateOnly startDate, IReadOnlyList<string> competencies, string actor, CancellationToken cancellationToken);

    Task<BenchmarkCycleList> ListBenchmarkCyclesAsync(CancellationToken cancellationToken);

    Task<BenchmarkCycleDetail> GetBenchmarkCycleAsync(Guid cycleId, CancellationToken cancellationToken);

    Task<VariantVersionProfile> GetVariantVersionAsync(Guid variantVersionId, CancellationToken cancellationToken);

    Task<StatusHistoryList> GetStatusHistoryAsync(Guid variantId, CancellationToken cancellationToken);

    Task<ReviewCommentList> GetOpenCommentsAsync(Guid variantVersionId, CancellationToken cancellationToken);

    Task AcceptCommentAsync(Guid commentId, string actor, CancellationToken cancellationToken);

    Task ResolveCommentAsync(Guid commentId, string actor, CancellationToken cancellationToken);

    Task EnsureLifecycleBackfillAsync(CancellationToken cancellationToken);

    Task<LdHomeOverview> GetHomeOverviewAsync(CancellationToken cancellationToken);

    Task<ActivationCentreView> GetActivationCentreAsync(CancellationToken cancellationToken);

    Task<ActivationCheckBundle> GetActivationChecksAsync(Guid variantVersionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ActivationAudienceRow>> GetActivationAudienceAsync(CancellationToken cancellationToken);

    Task AcknowledgeApprovalNotesAsync(Guid variantVersionId, string actor, CancellationToken cancellationToken);

    Task<ActivationCommitResult> CommitActivationsAsync(ActivationCommitRequest request, string actor, CancellationToken cancellationToken);

    Task RescheduleActivationAsync(Guid activationId, DateTimeOffset goLiveAt, string actor, CancellationToken cancellationToken);

    Task CancelActivationAsync(Guid activationId, string actor, CancellationToken cancellationToken);

    Task CancelScheduledActivationForVersionAsync(Guid variantVersionId, string actor, CancellationToken cancellationToken);

    Task RetireVariantVersionAsync(Guid variantVersionId, string actor, CancellationToken cancellationToken);

    Task<int> ProcessDueScheduledActivationsAsync(string actor, CancellationToken cancellationToken);

    Task<int> SetVariantReadinessWindowAsync(Guid variantId, int readinessWindowDays, string actor, CancellationToken cancellationToken);
}

public sealed record LdHomeAttention(
    int ChangesRequested,
    int ReadyToActivateReady,
    int ReadyToActivateBlocked,
    int ScheduledThisWeek,
    int ReviewsOver7,
    IReadOnlyList<LdHomeScheduledItem> ScheduledThisWeekItems);

public sealed record LdHomeScheduledItem(string RoleName, string Competency, DateOnly GoLiveDate);

public sealed record LdHomeCompetency(
    string Name,
    string? Lead,
    int RolesLinked,
    int ActiveRoles,
    int InReview,
    int Drafts,
    int OpenRequests);

public sealed record LdHomeCycleProgress(
    string Name,
    int Confirmed,
    int Revised,
    int Pending);

public sealed record LdHomeCycle(
    Guid CycleId,
    string Name,
    DateOnly? Deadline,
    int DaysLeft,
    int Done,
    int Total,
    IReadOnlyList<LdHomeCycleProgress> Competencies);

public sealed record LdHomeActivity(
    DateTimeOffset At,
    string Kind,
    string Text);

public sealed record LdHomeOverview(
    LdHomeAttention Attention,
    IReadOnlyList<LdHomeCompetency> Competencies,
    LdHomeCycle? Cycle,
    IReadOnlyList<LdHomeActivity> Activity);

public sealed class JobRoleException : Exception
{
    public JobRoleException(int status, string code, string message)
        : base(message)
    {
        Status = status;
        Code = code;
    }

    public int Status { get; }

    public string Code { get; }
}

public sealed record RoleList(IReadOnlyList<RoleListItem> Items);

public sealed record RoleListItem(
    Guid Id,
    string Code,
    string Name,
    string Summary,
    int Version,
    string Status,
    IReadOnlyList<string> Levels,
    IReadOnlyList<string> Tracks,
    int SkillCount,
    string? PickLabel,
    IReadOnlyList<VariantSummary> Variants);

public sealed record VariantVersionSummary(
    Guid VariantVersionId,
    int Version,
    string Status,
    int Round,
    DateOnly? ScheduledFor,
    DateOnly? EffectiveFrom);

public sealed record VariantSummary(
    Guid Id,
    string Competency,
    string Status,
    int Version,
    IReadOnlyList<string> EnabledTracks,
    IReadOnlyList<VariantVersionSummary> Versions);

public sealed record RoleDetail(
    Guid Id,
    string Code,
    string Name,
    string Summary,
    int Version,
    string Status,
    string FairnessMode,
    IReadOnlyList<LevelView> Levels,
    IReadOnlyList<TrackView> Tracks,
    IReadOnlyList<SkillView> RoleSkills,
    IReadOnlyList<VariantView> Variants,
    RoleValidation Validation);

public sealed record LevelView(string Level, int Rank, string DesignationBand);

public sealed record TrackView(string Name);

public sealed record SkillView(string SkillId, string Name, string? Track, bool IsCore, string? ChoiceGroup, IReadOnlyDictionary<string, int> Targets);

public sealed record VariantView(
    Guid Id,
    string Competency,
    int Version,
    string Status,
    IReadOnlyList<string> EnabledTracks,
    IReadOnlyList<string> DisabledTracks,
    IReadOnlyList<OverrideView> Overrides,
    IReadOnlyList<string> ExcludedSkills,
    IReadOnlyList<ExtraSkillView> ExtraSkills,
    string Notes);

public sealed record OverrideView(string SkillId, string Level, int Target);

public sealed record ExtraSkillView(string SkillId, string Name, string? Track, bool IsCore, IReadOnlyDictionary<string, int> Targets);

public sealed record RoleValidation(IReadOnlyList<string> Progression, IReadOnlyList<string> Fairness, IReadOnlyList<string> Warnings);

public sealed record RoleSaveResult(Guid Id, int Version, string Status, RoleValidation Validation);

public sealed record SubmitResult(IReadOnlyList<VariantStatusResult> Variants);

public sealed record VariantStatusResult(Guid Id, string Status);

public sealed record ActivateResult(Guid Id, string Status, DateOnly EffectiveFrom, int MigratedAssignments);

public sealed record BulkActivateResult(int Activated, int Scheduled, IReadOnlyList<ActivationSkip> Skipped);

public sealed record ActivationSkip(Guid VariantVersionId, string Reason);

public sealed record ActivationCheckItem(
    string Key,
    string Severity,
    string Status,
    string Label,
    string Detail,
    string? Action,
    string? Short);

public sealed record ActivationDiffSkill(string SkillId, IReadOnlyDictionary<string, int> Targets);

public sealed record ActivationDiffTargetChange(string SkillId, string Level, int From, int To);

public sealed record ActivationDiff(
    int AgainstVersion,
    IReadOnlyList<string> Levels,
    IReadOnlyList<ActivationDiffSkill> Added,
    IReadOnlyList<ActivationDiffSkill> Removed,
    IReadOnlyList<ActivationDiffTargetChange> TargetChanges);

public sealed record ActivationCheckBundle(
    IReadOnlyList<ActivationCheckItem> Checks,
    ActivationDiff? Diff,
    RoleImpactCounts? Impact);

public sealed record ActivationReplacesInfo(int Version, DateOnly? EffectiveFrom);

public sealed record ActivationPendingRow(
    Guid VariantVersionId,
    Guid VariantId,
    string RoleName,
    string RoleCode,
    string Competency,
    int Version,
    bool IsRevision,
    string? ApprovedBy,
    DateTimeOffset? ApprovedAt,
    bool ApprovedWithComments,
    string? ApprovalNotes,
    bool NotesAcknowledged,
    ActivationReplacesInfo? Replaces,
    int ManagersToNotify,
    int? EmployeesOnOlderVersion,
    decimal? ReadinessNow,
    decimal? ReadinessAfter,
    bool Blocked,
    string? BlockReason,
    IReadOnlyList<ActivationCheckItem> Checks,
    int ReadinessWindowDays);

public sealed record ActivationScheduledRow(
    Guid ActivationId,
    Guid VariantVersionId,
    Guid VariantId,
    string RoleName,
    string RoleCode,
    string Competency,
    int Version,
    DateTimeOffset GoLiveAt,
    string NotifyScope);

public sealed record ActivationRecentRow(
    Guid VariantVersionId,
    Guid? ActivationId,
    string RoleName,
    string RoleCode,
    string Competency,
    int Version,
    DateTimeOffset GoLiveAt,
    string? ActivatedBy,
    int ManagersNotified,
    string Status);

public sealed record ActivationCentreSummary(
    int ReadyCount,
    int BlockedCount,
    int ScheduledCount,
    int RecentCount);

public sealed record ActivationCentreView(
    ActivationCentreSummary Summary,
    IReadOnlyList<ActivationPendingRow> Pending,
    IReadOnlyList<ActivationScheduledRow> Scheduled,
    IReadOnlyList<ActivationRecentRow> Recent);

public sealed record ActivationAudienceRow(string Competency, int Managers, int Employees);

public sealed record ActivationCommitRequest(
    IReadOnlyList<Guid> VariantVersionIds,
    string Mode,
    DateTimeOffset? GoLiveAt,
    string NotifyScope,
    string? Note,
    int? ReadinessWindowDays = null);

public sealed record ActivationCommitResult(
    int Activated,
    int Scheduled,
    IReadOnlyList<ActivationSkip> Skipped,
    Guid? BatchId);

public sealed record RoleListSummary(
    string? Competency,
    int FullyBenchmarked,
    int TotalRoles,
    IReadOnlyDictionary<string, int> StatusCounts);

public sealed record ActivationQueueRow(
    Guid VariantVersionId,
    Guid VariantId,
    string RoleName,
    string RoleCode,
    string Competency,
    int Version,
    string? ApprovedBy,
    DateTimeOffset? ApprovedAt,
    string? ReplacesLabel,
    DateOnly? ScheduledFor);

public sealed record ActivationQueue(
    IReadOnlyList<ActivationQueueRow> Ready,
    IReadOnlyList<ActivationQueueRow> Scheduled,
    IReadOnlyList<ActivationQueueRow> Recent,
    int ReadyCount,
    int ScheduledCount,
    int RecentCount);

public sealed record BenchmarkCycleResult(Guid CycleId, string Name, int DraftsCreated, int Skipped);

public sealed record BenchmarkCycleList(IReadOnlyList<BenchmarkCycleListItem> Items);

public sealed record BenchmarkCycleListItem(
    Guid Id,
    string Name,
    DateOnly StartDate,
    DateOnly? EndDate,
    string Status,
    DateTimeOffset CreatedAt,
    int VariantCount,
    IReadOnlyDictionary<string, int> StatusCounts);

public sealed record BenchmarkCycleDetail(
    Guid Id,
    string Name,
    DateOnly StartDate,
    DateOnly? EndDate,
    string Status,
    DateTimeOffset CreatedAt,
    string CreatedBy,
    IReadOnlyList<BenchmarkCycleVariantRow> Variants);

public sealed record BenchmarkCycleVariantRow(
    Guid VariantVersionId,
    Guid RoleFamilyId,
    string RoleName,
    string RoleCode,
    Guid VariantId,
    string Competency,
    int Version,
    string Status,
    int Round,
    DateOnly? ScheduledFor,
    DateOnly? EffectiveFrom);

public sealed record VariantVersionProfile(
    Guid VariantVersionId,
    Guid RoleFamilyId,
    string RoleName,
    string RoleCode,
    Guid VariantId,
    string Competency,
    int VersionNumber,
    string Status,
    int Round,
    DateOnly? ScheduledFor,
    DateOnly? EffectiveFrom,
    Guid? CycleId,
    string? CycleName,
    DateOnly? CycleStartDate,
    string? CycleStatus,
    RoleDetail Detail);

public sealed record StatusHistoryEntry(
    Guid Id,
    DateTimeOffset ChangedAt,
    string? OldStatus,
    string NewStatus,
    string ChangedBy,
    string Note);

public sealed record StatusHistoryList(IReadOnlyList<StatusHistoryEntry> Items);

public sealed record ReviewComment(
    Guid Id,
    string Type,
    string? SkillCode,
    string? SkillName,
    string? Level,
    int? CurrentTarget,
    int? SuggestedTarget,
    string Text,
    string Status,
    string AuthorId,
    DateTimeOffset CreatedAt);

public sealed record ReviewCommentList(IReadOnlyList<ReviewComment> Items);

public sealed record AssignmentResult(Guid Id, string EmployeeId, string AssignmentType, DateOnly EffectiveFrom);

public sealed record ReadinessResult(
    string PersonId,
    DateOnly AsOf,
    string Role,
    string Competency,
    string Level,
    string? Track,
    decimal ReadinessPct,
    int AchievedPoints,
    int TargetPoints,
    IReadOnlyList<ReadinessSkill> Skills,
    IReadOnlyList<ReadinessGap> Gaps);

public sealed record ReadinessSkill(
    string SkillId,
    string Name,
    bool IsCore,
    string? ChoiceGroup,
    int Target,
    int Current,
    int Gap,
    bool CountsForReadiness);

public sealed record ReadinessGap(string SkillId, string Name, int Target, int Current, int Gap);

public sealed record RoleWrite(
    string? Code,
    string? Name,
    string? Summary,
    int? Version,
    IReadOnlyList<LevelWrite>? Levels,
    IReadOnlyList<TrackWrite>? Tracks,
    IReadOnlyList<SkillWrite>? RoleSkills,
    IReadOnlyList<VariantWrite>? Variants);

public sealed record LevelWrite(string? Level, string? DesignationBand);

public sealed record TrackWrite(string? Name);

public sealed record SkillWrite(string? SkillId, string? Track, bool IsCore, string? ChoiceGroup, Dictionary<string, int>? Targets);

public sealed record VariantWrite(
    Guid? Id,
    string? Competency,
    IReadOnlyList<string>? EnabledTracks,
    IReadOnlyList<string>? DisabledTracks,
    IReadOnlyList<OverrideWrite>? Overrides,
    IReadOnlyList<string>? ExcludedSkills,
    IReadOnlyList<ExtraSkillWrite>? ExtraSkills,
    string? Notes);

public sealed record OverrideWrite(string? SkillId, string? Level, int Target);

public sealed record ExtraSkillWrite(string? SkillId, string? Track, bool IsCore, Dictionary<string, int>? Targets);

public sealed record AssignmentWrite(
    string? PersonId,
    Guid VariantId,
    string? Level,
    string? Track,
    string? SecondaryTrack,
    string? AssignmentType,
    DateOnly? EffectiveFrom);
