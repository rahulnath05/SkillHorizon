namespace SkillHorizon.JobRoles;

public interface IRoleMappingFlow
{
    Task<IReadOnlyList<RoleMappingReportee>> ListReporteesAsync(string managerId, CancellationToken cancellationToken);

    Task<RoleMappingAssignmentResult> AssignAsync(
        string managerId,
        string employeeId,
        ManagerAssignment choice,
        string? managerComment,
        CancellationToken cancellationToken);

    Task<RoleMappingAssignmentResult> ReassignAsync(
        string managerId,
        string employeeId,
        ManagerAssignment choice,
        string? managerComment,
        Guid replacesAssignmentId,
        CancellationToken cancellationToken);

    Task NudgeProfileAsync(string managerId, string employeeId, CancellationToken cancellationToken);

    Task<RoleMappingPendingAssignment?> PendingAssignmentForEmployeeAsync(string employeeId, CancellationToken cancellationToken);

    Task ApproveAssignmentAsync(string employeeId, Guid assignmentId, CancellationToken cancellationToken);

    Task RejectAssignmentAsync(string employeeId, Guid assignmentId, string rejectionReason, CancellationToken cancellationToken);

    Task<IReadOnlyList<InAppNotification>> ListNotificationsAsync(string recipientId, CancellationToken cancellationToken);

    Task MarkNotificationReadAsync(string recipientId, Guid notificationId, CancellationToken cancellationToken);
}

public sealed record RoleMappingReportee(
    string EmployeeId,
    string Name,
    string ProfileStatus,
    bool HasCompleteProfile,
    DateTimeOffset? LastRemindedAt,
    RoleMappingAssignmentSummary? LatestAssignment);

public sealed record RoleMappingAssignmentSummary(
    Guid AssignmentId,
    string DecisionStatus,
    string? RoleName,
    string? Level,
    string? Track,
    string? ManagerComment,
    string? RejectionReason,
    DateTimeOffset ProposedAt,
    DateTimeOffset? DecidedAt,
    Guid? ReplacesAssignmentId);

public sealed record RoleMappingAssignmentResult(Guid AssignmentId, string EmployeeId, string DecisionStatus, DateOnly EffectiveFrom);

public sealed record RoleMappingPendingAssignment(
    Guid AssignmentId,
    string RoleName,
    string Level,
    string? Track,
    string? ManagerComment,
    DateTimeOffset ProposedAt,
    string ManagerDisplayName);

public sealed record InAppNotification(Guid Id, string Type, string Message, DateTimeOffset CreatedAt, bool Unread);