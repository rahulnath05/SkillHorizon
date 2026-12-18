namespace SkillHorizon.LearningPath;

public interface IEmployeeHomeScreen
{
    Task<EmployeeHomeScreenView> LoadAsync(string employeeId, DateOnly asOf, CancellationToken cancellationToken);
}

public sealed record EmployeeHomeScreenView(
    string DisplayName,
    string State,
    string? RoleTitle,
    EmployeeHomePendingBanner? Pending,
    EmployeeHomeReadiness Readiness,
    EmployeeHomeAssessments Assessments,
    EmployeeHomeLearningPath LearningPath,
    EmployeeHomeStudyPace StudyPace,
    EmployeeHomeSkillsSummary Skills,
    IReadOnlyList<EmployeeHomeUpNextItem> UpNext);

public sealed record EmployeeHomePendingBanner(
    string ManagerDisplayName,
    string? ManagerComment,
    string AssignedRoleTitle);

public sealed record EmployeeHomeReadiness(int Met, int Total, int Gaps, int NotAssessed);

public sealed record EmployeeHomeAssessments(
    int ReadyNow,
    int ReadyForRetake,
    int OnCooldown,
    bool Locked);

public sealed record EmployeeHomeLearningPath(
    int StepsPassed,
    int StepsTotal,
    decimal HoursLeft,
    string? EstFinishDate);

public sealed record EmployeeHomeStudyPace(decimal HoursPerWeek, string? EstFinishDate);

public sealed record EmployeeHomeSkillsSummary(int AddedByYou, int FromRole);

public sealed record EmployeeHomeUpNextItem(
    string Kind,
    string Tag,
    string Title,
    string Meta,
    string Detail,
    string ActionLabel,
    bool Primary,
    string Navigate);