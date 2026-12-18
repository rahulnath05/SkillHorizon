namespace SkillHorizon.SkillAssessment;

public interface IRoleSkillTargets
{
    Task<EmployeeRoleSkillTargets> ListForEmployeeAsync(
        string employeeId,
        DateOnly asOf,
        string assignmentType,
        CancellationToken cancellationToken);
}

public sealed record EmployeeRoleSkillTargets(
    Guid AssignmentId,
    string EmployeeId,
    string RoleName,
    string Competency,
    string LevelCode,
    string? PrimaryTrack,
    string? SecondaryTrack,
    IReadOnlyList<RoleSkillTarget> Skills);

public sealed record RoleSkillTarget(
    string SkillCode,
    string Name,
    int TargetLevel,
    bool IsCore,
    string? ChoiceGroupLabel,
    bool IsSecondaryTrack);

public interface IEmployeeSkillProgress
{
    Task<IReadOnlyList<EmployeeSkillProgressRow>> SyncFromCurrentRoleAsync(
        string employeeId,
        DateOnly asOf,
        string assignmentType,
        CancellationToken cancellationToken);
}

public sealed record EmployeeSkillProgressRow(
    string SkillCode,
    string Name,
    int TargetLevel,
    int VerifiedLevel,
    int Gap,
    bool IsCore,
    string? ChoiceGroupLabel,
    string Status,
    DateTimeOffset? CooldownUntil,
    DateTimeOffset? LastAssessedAt,
    long? LastSessionId);

public interface IAssessmentSitting
{
    Task<StartedSession> StartInitialAsync(
        string employeeId,
        string skillCode,
        DateOnly asOf,
        string assignmentType,
        CancellationToken cancellationToken);

    Task<StartedSession> StartRetakeAsync(
        string employeeId,
        string skillCode,
        Guid learningPathStepId,
        int levelToTest,
        DateOnly asOf,
        string assignmentType,
        CancellationToken cancellationToken);
}

public sealed record StartedSession(
    long SessionId,
    string EmployeeId,
    string SkillCode,
    int StartLevel,
    string Kind,
    DateTimeOffset StartedAt,
    string Status,
    bool Resumed = false);