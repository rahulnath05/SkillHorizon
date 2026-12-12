namespace SkillHorizon.Workforce;

public sealed record SkillRequestView(
    Guid RequestId,
    string ManagerEmployeeId,
    string ManagerDisplayName,
    string ManagerNote,
    DateTimeOffset RequestedAt,
    string Status,
    string? EmployeeNote,
    DateTimeOffset? CompletedAt);

public sealed record CompletedSkillRequestReview(
    Guid RequestId,
    string EmployeeId,
    string DisplayName,
    string EmployeeNote,
    DateTimeOffset CompletedAt,
    int DeclaredSkillCount);

public sealed record JobProfileOption(
    Guid ProfileId,
    string Code,
    string DisplayName,
    string Band,
    bool TypicalForDesignation,
    IReadOnlyList<JobProfileTarget> Targets);

public sealed record JobProfileTarget(string SkillCode, string SkillName, int TargetRank, string TargetName);

public sealed record ProfileAssignmentView(
    Guid AssignmentId,
    Guid JobProfileId,
    string ProfileName,
    string ProfileBand,
    string Status,
    DateTimeOffset ProposedAt,
    DateTimeOffset ExpiresAt,
    string ManagerDisplayName,
    string? EmployeeNote);

public sealed record ChangeRequestReview(
    Guid RequestId,
    string EmployeeId,
    string DisplayName,
    string RecommendedProfileName,
    string Rationale,
    DateTimeOffset FiledAt);

public sealed record ProfileActivationNotice(
    Guid ActivationId,
    Guid ProfileId,
    string ProfileName,
    string Band,
    DateTimeOffset ActivatedAt);

public sealed record TeamProfileGroup(
    Guid? ProfileId,
    string ProfileName,
    IReadOnlyList<string> MemberNames);

public sealed record PracticeProfilePopulation(
    Guid ProfileId,
    string ProfileName,
    int AssignedCount,
    int PendingCount);

public interface IManagerProfileWorkflow
{
    Task<IReadOnlyList<DeclaredSkill>> ReadReportDeclaredSkillsAsync(
        string managerEmployeeId,
        string reportEmployeeId,
        CancellationToken cancellationToken);

    Task CreateSkillRequestAsync(
        string managerEmployeeId,
        string reportEmployeeId,
        string note,
        CancellationToken cancellationToken);

    Task WithdrawSkillRequestAsync(
        string managerEmployeeId,
        Guid requestId,
        CancellationToken cancellationToken);

    Task<SkillRequestView?> ReadOpenSkillRequestAsync(string employeeId, CancellationToken cancellationToken);

    Task CompleteSkillRequestAsync(
        string employeeId,
        Guid requestId,
        string? note,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<CompletedSkillRequestReview>> ReadCompletedSkillRequestsAsync(
        string managerEmployeeId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<JobProfileOption>> ListAssignableProfilesAsync(
        string managerEmployeeId,
        string reportEmployeeId,
        string zoneId,
        CancellationToken cancellationToken);

    Task<Guid> ProposeJobProfileAsync(
        string managerEmployeeId,
        string reportEmployeeId,
        Guid jobProfileId,
        string zoneId,
        CancellationToken cancellationToken);

    Task<ProfileAssignmentView?> ReadEmployeeAssignmentAsync(string employeeId, CancellationToken cancellationToken);

    Task AcceptAssignmentAsync(
        string employeeId,
        Guid assignmentId,
        string? note,
        string zoneId,
        string actorId,
        string correlationId,
        CancellationToken cancellationToken);

    Task RejectAssignmentAsync(
        string employeeId,
        Guid assignmentId,
        string? note,
        CancellationToken cancellationToken);

    Task CreateChangeRequestAsync(
        string employeeId,
        Guid assignmentId,
        Guid recommendedProfileId,
        string rationale,
        CancellationToken cancellationToken);

    Task DecideChangeRequestAsync(
        string managerEmployeeId,
        Guid requestId,
        string decision,
        Guid? profileId,
        string? note,
        string zoneId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ChangeRequestReview>> ReadOpenChangeRequestsAsync(
        string managerEmployeeId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ProfileActivationNotice>> ReadActivationNoticesAsync(
        string managerEmployeeId,
        CancellationToken cancellationToken);

    Task DismissActivationNoticeAsync(
        string managerEmployeeId,
        Guid activationId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<TeamProfileGroup>> ReadTeamProfileGroupsAsync(
        string managerEmployeeId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PracticeProfilePopulation>> ReadPracticeProfilePopulationAsync(
        string practiceCode,
        CancellationToken cancellationToken);

    Task ExpirePendingAssignmentsAsync(
        string zoneId,
        string actorId,
        CancellationToken cancellationToken);
}