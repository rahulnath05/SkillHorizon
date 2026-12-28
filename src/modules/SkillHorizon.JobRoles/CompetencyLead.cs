using System.Text.Json;

namespace SkillHorizon.JobRoles;

public interface ICompetencyLead
{
    Task<LeadContext> GetContextAsync(string leadId, CancellationToken cancellationToken);

    Task<LeadHomeView> GetHomeAsync(string leadId, CancellationToken cancellationToken);

    Task<LeadApprovalQueueView> GetApprovalQueueAsync(string leadId, string? level, string? family, string? query, CancellationToken cancellationToken);

    Task<LeadNavCounts> GetNavCountsAsync(string leadId, CancellationToken cancellationToken);

    Task<LeadRequestsView> GetRequestsAsync(string leadId, string? kind, string? status, string? query, CancellationToken cancellationToken);

    Task<Guid> CreateCatalogRequestAsync(string leadId, LeadCatalogRequestWrite write, CancellationToken cancellationToken);

    Task UpdateCatalogRequestStatusAsync(string leadId, Guid requestId, string status, CancellationToken cancellationToken);

    Task<LeadRolesView> GetRolesAsync(string leadId, string? level, string? roleFilter, string? query, CancellationToken cancellationToken);

    Task<LeadPeopleView> GetPeopleAsync(
        string leadId,
        string? family,
        string? status,
        string? query,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<LeadReadinessView> GetReadinessAsync(string leadId, string? level, string? query, CancellationToken cancellationToken);

    Task<LeadReadinessRoleDetail> GetReadinessRoleDetailAsync(string leadId, Guid variantId, CancellationToken cancellationToken);

    Task<LeadTechnologyView> GetTechnologyAsync(string leadId, string? group, string? coverage, string? query, CancellationToken cancellationToken);

    Task<LeadPersonDetail> GetPersonAsync(string leadId, string employeeId, CancellationToken cancellationToken);

    Task<RoleFamilyDetail> GetRoleFamilyDetailAsync(string leadId, Guid familyId, string competencyName, CancellationToken cancellationToken);
}

public sealed record LeadContext(string CompetencyName, Guid CompetencyId, IReadOnlyList<string> PracticeCodes);

public sealed record LeadNavCounts(int ApprovalQueue, int Requests);

public sealed record LeadHomeView(
    LeadPendingApprovals PendingApprovals,
    LeadHomeGlance Glance,
    IReadOnlyList<LeadTechSnapshot> StrongestTechnologies,
    IReadOnlyList<LeadTechGap> BiggestGaps,
    int OpenLdRequests);

public sealed record LeadPendingApprovals(
    int Total,
    int NeedsJudgement,
    int Routine,
    IReadOnlyList<string> JudgementExamples,
    string SubmittedBy,
    int AffectedPeople,
    int OpenRequests,
    DateTimeOffset? LastUpdated);

public sealed record LeadHomeGlance(
    int ActiveRoles,
    int PeopleAssigned,
    int PeopleTotal,
    int Unmapped,
    decimal BenchmarkReadinessPercent,
    int OpenRequests);

public sealed record LeadTechSnapshot(string Name, int Verified, decimal PercentAtOrAboveTarget);

public sealed record LeadTechGap(string Name, string Detail);

public sealed record LeadApprovalQueueView(
    int Pending,
    IReadOnlyList<LeadApprovalFamily> Families);

public sealed record LeadApprovalFamily(
    Guid FamilyId,
    string Name,
    string Code,
    int RoleCount,
    int PeopleAssigned,
    IReadOnlyList<string> SkillTags,
    IReadOnlyList<LeadApprovalRole> Roles);

public sealed record LeadApprovalRole(
    Guid VariantId,
    Guid VersionId,
    string RoleTitle,
    string LevelCode,
    string? Track,
    int Assigned,
    bool NeedsJudgement,
    IReadOnlyList<LeadSkillBenchmark> Skills);

public sealed record LeadSkillBenchmark(string Name, int TargetLevel);

public sealed record LeadRequestsView(int Total, int Open, IReadOnlyList<LeadRequestRow> Items);

public sealed record LeadRequestRow(
    Guid Id,
    string Kind,
    string Title,
    string Source,
    string Category,
    string Status,
    DateTimeOffset UpdatedAt,
    string? LinkedRoleId,
    string? Brief = null,
    string? Note = null,
    string? Family = null,
    string? Level = null,
    string? Track = null,
    string? Group = null,
    string? Roles = null,
    IReadOnlyList<LeadSkillBenchmark>? Skills = null,
    JsonElement? RoleDefinition = null);

public sealed record LeadCatalogRequestWrite(
    string Flow,
    string Title,
    string? Family,
    string? Level,
    string? Track,
    string? Group,
    string? Brief,
    string? Note,
    string? Roles,
    IReadOnlyList<LeadSkillBenchmark>? Skills,
    bool Draft,
    Guid? RequestId = null,
    string? RoleDefinition = null);

public sealed record LeadRolesView(LeadRolesSummary Summary, IReadOnlyList<LeadRoleFamilyCard> Families);

public sealed record LeadRolesSummary(int ActiveRoles, int Families, int PeopleAssigned, int RolesWithPeople, int UnassignedRoles, decimal AvgReadinessPercent);

public sealed record LeadRoleFamilyCard(
    Guid FamilyId,
    string Name,
    int RoleCount,
    int PeopleAssigned,
    decimal SharePercent,
    decimal ReadinessPercent,
    bool ExpandedDefault,
    IReadOnlyList<LeadRoleRow> Roles);

public sealed record LeadRoleRow(
    Guid VariantId,
    string Title,
    string Subtitle,
    int PeopleAssigned,
    bool Unassigned,
    decimal? ReadinessPercent,
    int SkillCount);

public sealed record LeadPeopleView(LeadPeopleSummary Summary, IReadOnlyList<LeadPersonRow> People, int Total, int Page, int PageSize);

public sealed record LeadPeopleSummary(int Total, int AtBenchmark, int Close, int NeedsDevelopment, int NotAssessed);

public sealed record LeadPersonRow(
    string EmployeeId,
    string DisplayName,
    string ManagerLine,
    string RoleTitle,
    string RoleSubtitle,
    string Status,
    int SkillsMet,
    int SkillsTotal,
    string TopGap,
    DateTimeOffset? LastAssessed,
    string Initials);

public sealed record LeadPersonDetail(
    LeadPersonRow Summary,
    LeadPersonReadinessSnapshot? Readiness,
    IReadOnlyList<LeadPersonSkill> RoleSkills,
    IReadOnlyList<LeadPersonSkill> OtherSkills,
    IReadOnlyList<LeadAssignmentHistory> History);

public sealed record LeadPersonReadinessSnapshot(
    decimal ReadinessPercent,
    int SkillsMet,
    int SkillsTotal,
    int BelowBenchmark,
    int NotAssessed);

public sealed record LeadPersonSkill(string Code, string Name, int VerifiedLevel, int? TargetLevel, string Status);

public sealed record LeadAssignmentHistory(string Role, string Level, string? Track, DateOnly From, DateOnly? To, string Type);

public sealed record LeadReadinessView(LeadPeopleSummary Summary, IReadOnlyList<LeadReadinessFamily> Families);

public sealed record LeadReadinessFamily(
    Guid FamilyId,
    string Name,
    int RoleCount,
    int People,
    decimal BenchmarkPercent,
    IReadOnlyList<LeadReadinessRole> Roles);

public sealed record LeadReadinessRole(
    Guid VariantId,
    string Title,
    string Subtitle,
    int PeopleAssigned,
    int AtBenchmark,
    int Close,
    int NeedsDevelopment,
    int NotAssessed,
    decimal BenchmarkPercent,
    string TopGap);

public sealed record LeadReadinessRoleDetail(
    Guid VariantId,
    string CompetencyName,
    string FamilyName,
    string Title,
    string Subtitle,
    int AtBenchmark,
    int Close,
    int NeedsDevelopment,
    int NotAssessed,
    IReadOnlyList<LeadReadinessRoleSkillRow> Skills,
    IReadOnlyList<LeadReadinessRolePersonRow> People,
    int AssessedPeople,
    int PeopleShown);

public sealed record LeadReadinessRoleSkillRow(string Name, int TargetLevel, int AtTarget, int AssessedPeople);

public sealed record LeadReadinessRolePersonRow(string EmployeeId, string DisplayName, string Initials, string StatusLabel, bool AtBenchmark);

public sealed record LeadTechnologyView(LeadTechnologySummary Summary, IReadOnlyList<LeadTechnologyRow> Technologies);

public sealed record LeadTechnologySummary(int Tracked, int Groups, int Strong, int Growing, int Thin);

public sealed record LeadTechnologyRow(
    Guid SkillId,
    string Name,
    string Group,
    int VerifiedPeople,
    int Level12,
    int Level3,
    int Level45,
    decimal AvgLevel,
    int RolesUsing,
    string Coverage);

public sealed record RoleFamilyDetail(
    Guid FamilyId,
    string Name,
    string Competency,
    IReadOnlyList<LeadRoleDetailLevel> Levels,
    IReadOnlyList<LeadSkillBenchmark> CoreSkills);

public sealed record LeadRoleDetailLevel(string LevelCode, int Rank, IReadOnlyList<LeadSkillBenchmark> Skills);

public sealed record BulkDecideResult(int Approved, int Skipped, IReadOnlyList<string> Errors);