namespace SkillHorizon.JobRoles;

public static class RoleAssignmentWorkflowStatus
{
    public const string PendingEmployee = "pending_employee";
    public const string Approved = "approved";
    public const string Rejected = "rejected";
    public const string Superseded = "superseded";
}

public static class JobRoleNotificationTypes
{
    public const string Nudge = "nudge";
    public const string RoleAssigned = "role_assigned";
    public const string RoleRejected = "role_rejected";
    public const string RoleReassigned = "role_reassigned";

    /// <summary>Legacy type written before <see cref="Nudge"/>; treat like a nudge when reading.</summary>
    public const string ProfileReminderLegacy = "profile_reminder";
}