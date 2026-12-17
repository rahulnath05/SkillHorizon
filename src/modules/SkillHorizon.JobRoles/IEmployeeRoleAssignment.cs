namespace SkillHorizon.JobRoles;

public interface IEmployeeRoleAssignment
{
    Task<EmployeeRoleAssignmentPending?> GetPendingAsync(string employeeId, CancellationToken cancellationToken);

    Task ApproveAsync(string employeeId, Guid assignmentId, CancellationToken cancellationToken);

    Task RejectAsync(string employeeId, Guid assignmentId, string rejectionReason, CancellationToken cancellationToken);
}

public sealed record EmployeeRoleAssignmentPending(
    Guid AssignmentId,
    string RoleName,
    string Level,
    string? Track,
    string ManagerComment,
    DateTimeOffset ProposedAt,
    bool IsReassignment);