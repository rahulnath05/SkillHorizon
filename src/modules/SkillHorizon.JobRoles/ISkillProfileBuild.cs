namespace SkillHorizon.JobRoles;

public interface ISkillProfileBuild
{
    /// <summary>
    /// Whether the employee has finished the manager skill profile builder:
    /// <c>skill_profile.status = done</c> and at least one <c>employee_skill</c> row.
    /// </summary>
    Task<SkillProfileBuildSnapshot> GetAsync(string employeeId, CancellationToken cancellationToken);
}

public sealed record SkillProfileBuildSnapshot(
    string EmployeeId,
    bool HasProfileRow,
    string Status,
    int DeclaredSkillCount,
    bool IsBuilt);