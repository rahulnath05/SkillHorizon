namespace SkillHorizon.JobRoles;

public interface IManagerTeam
{
    Task<ManagerOverview> OverviewAsync(string managerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ManagerPerson>> TeamAsync(string managerId, bool mapped, CancellationToken cancellationToken);

    Task<ManagerPersonDetail> DetailAsync(string managerId, string employeeId, CancellationToken cancellationToken);

    Task<ReadinessResult> PreviewAsync(string managerId, string employeeId, ManagerAssignment choice, CancellationToken cancellationToken);

    Task<IReadOnlyList<ManagerRoleCard>> RolesAsync(string managerId, CancellationToken cancellationToken);

    Task<ManagerRoleDetail> RoleAsync(string managerId, Guid variantId, CancellationToken cancellationToken);

    Task<ManagerRoleChange> ChangeAsync(string managerId, Guid variantId, CancellationToken cancellationToken);

    Task<ManagerGaps> GapsAsync(string managerId, Guid? variantId, CancellationToken cancellationToken);

    Task<AssignmentResult> AssignAsync(string managerId, string employeeId, ManagerAssignment choice, string? managerComment, CancellationToken cancellationToken);

    Task<AssignmentResult> ChangeAssignmentAsync(string managerId, string employeeId, ManagerAssignment choice, string? reason, string? managerComment, CancellationToken cancellationToken);

    Task RemoveAssignmentAsync(string managerId, string employeeId, CancellationToken cancellationToken);

    Task RemindAsync(string managerId, string employeeId, CancellationToken cancellationToken);

    Task ConfirmSkillAsync(string managerId, string employeeId, Guid skillId, CancellationToken cancellationToken);

    Task AdjustSkillAsync(string managerId, string employeeId, Guid skillId, int level, string reason, CancellationToken cancellationToken);

    Task<Guid> FlagMissingRoleAsync(string managerId, string? employeeId, string note, CancellationToken cancellationToken);

    Task<IReadOnlyList<ManagerNotice>> NoticesAsync(string managerId, CancellationToken cancellationToken);

    Task MarkNoticeReadAsync(string managerId, Guid noticeId, CancellationToken cancellationToken);

    Task MarkVersionSeenAsync(string managerId, Guid variantId, CancellationToken cancellationToken);
}

public sealed record ManagerAssignment(
    Guid VariantId,
    string? Level,
    string? Track,
    Guid? GrowthVariantId,
    string? GrowthLevel,
    string? GrowthTrack);

public sealed record ManagerOverview(
    ManagerAttention Attention,
    IReadOnlyList<ManagerRoleNotice> NewRoles,
    ManagerSummary Summary,
    IReadOnlyList<ManagerFeedItem> Recent,
    string CompetencyName);

public sealed record ManagerAttention(int YetToBeMapped, int ProfilesPending, int Overdue, int RolesChanged, int Unread);

public sealed record ManagerRoleNotice(Guid NoticeId, Guid? VariantId, string Role, int Version, string Note, string Message, DateTimeOffset At);

public sealed record ManagerSummary(int TeamSize, int Mapped, int YetToBeMapped, int ProfilesPending, decimal AverageReadiness);

public sealed record ManagerFeedItem(string Kind, string Summary, DateTimeOffset At);

public sealed record ManagerPerson(
    string EmployeeId,
    string Name,
    string Designation,
    DateOnly AddedOn,
    int DaysOnTeam,
    string ProfileStatus,
    bool ProfilePending,
    bool RoleRetired,
    bool Overdue,
    bool Provisional,
    string? SuggestedLevel,
    string? Role,
    Guid? VariantId,
    string? Level,
    string? Track,
    decimal? Readiness,
    bool Changed,
    string? VersionLabel,
    IReadOnlyList<string> Gaps)
{
    /// <summary>Open primary assignment is employee-approved (counts as mapped).</summary>
    public bool Official => VariantId is not null && !Provisional;

    /// <summary>Open primary assignment waits for employee approval (<c>pending_employee</c>).</summary>
    public bool PendingEmployeeApproval => Provisional;
}

public sealed record ManagerPersonDetail(
    ManagerPerson Person,
    bool Tagged,
    bool ProfileDone,
    bool RoleAssigned,
    string? LastRejectionReason,
    DateTimeOffset? LastRejectedAt,
    IReadOnlyList<ManagerProfileSkill> ProfileSkills,
    ReadinessResult? RoleFit,
    IReadOnlyList<ManagerAssignmentHistory> History);

public sealed record ManagerProfileSkill(
    Guid SkillId,
    string Code,
    string Name,
    int SelfLevel,
    int? ManagerLevel,
    string Status,
    string? Reason);

public sealed record ManagerAssignmentHistory(
    string Role,
    string Level,
    string? Track,
    string Type,
    DateOnly From,
    DateOnly? To,
    bool Provisional,
    string? EndReason,
    string? Reason);

public sealed record ManagerRoleCard(
    Guid VariantId,
    string Name,
    string Code,
    int Version,
    DateOnly? LiveOn,
    IReadOnlyList<string> Levels,
    IReadOnlyList<string> Tracks,
    int Holders);

public sealed record ManagerRoleDetail(
    Guid VariantId,
    string Name,
    string Summary,
    int Version,
    DateOnly? LiveOn,
    IReadOnlyList<string> Levels,
    IReadOnlyList<string> Tracks,
    IReadOnlyList<ManagerRoleSkill> Skills,
    int Holders);

public sealed record ManagerRoleSkill(
    string Code,
    string Name,
    string? Track,
    bool Core,
    string? ChoiceGroup,
    IReadOnlyDictionary<string, int> Targets);

public sealed record ManagerRoleChange(
    Guid VariantId,
    string Role,
    int Version,
    IReadOnlyList<string> Changes,
    IReadOnlyList<ManagerChangePerson> People);

public sealed record ManagerChangePerson(string EmployeeId, string Name, decimal? ReadinessBefore, decimal ReadinessAfter);

public sealed record ManagerGaps(int Unconfirmed, IReadOnlyList<ManagerGapSkill> Skills);

public sealed record ManagerGapSkill(string Code, string Name, int Below, int InRole, IReadOnlyList<ManagerGapPerson> People);

public sealed record ManagerGapPerson(string EmployeeId, string Name, int Current, int Target);

public sealed record ManagerNotice(Guid Id, string Type, string Message, DateTimeOffset At, bool Unread);
