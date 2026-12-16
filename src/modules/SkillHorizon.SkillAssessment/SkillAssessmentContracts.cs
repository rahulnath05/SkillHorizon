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