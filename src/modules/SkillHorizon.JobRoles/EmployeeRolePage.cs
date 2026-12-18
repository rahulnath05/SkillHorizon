namespace SkillHorizon.JobRoles;

public interface IEmployeeRolePage
{
    Task<EmployeeRolePageView> LoadAsync(string employeeId, DateOnly asOf, CancellationToken cancellationToken);
}

public sealed record EmployeeRolePageView(
    string Lifecycle, // none, pending, pursuing, active
    RoleMappingPendingAssignment? Pending,
    EmployeeRoleBanner? Banner,
    EmployeeRoleHeader? Header,
    int CoreAtTarget,
    int CoreAssessable,
    bool BenchmarkAchieved,
    IReadOnlyList<EmployeeRoleSkillSection> Sections);

public sealed record EmployeeRoleBanner(string Title, string Detail);

public sealed record EmployeeRoleHeader(
    string RoleName,
    string LevelCode,
    string? TrackName,
    string Summary,
    IReadOnlyList<EmployeeRoleChip> Chips,
    bool ShowTracks);

public sealed record EmployeeRoleChip(string Label, string Value);

public sealed record EmployeeRoleSkillSection(
    string Title,
    string? Hint,
    IReadOnlyList<EmployeeRoleSkillRow> Skills);

public sealed record EmployeeRoleSkillRow(
    string SkillCode,
    string Name,
    int Benchmark,
    int? VerifiedLevel,
    string? Status,
    bool IsCore);