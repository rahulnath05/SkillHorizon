namespace SkillHorizon.JobRoles;

public interface IJobRoles
{
    Task<RoleList> ListAsync(string? status, string? competency, string? query, CancellationToken cancellationToken);

    Task<RoleDetail> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<RoleSaveResult> CreateAsync(RoleWrite write, string actor, CancellationToken cancellationToken);

    Task<RoleSaveResult> UpdateAsync(Guid id, RoleWrite write, string actor, CancellationToken cancellationToken);

    Task<SubmitResult> SubmitAsync(Guid id, IReadOnlyList<Guid> variantIds, string? comment, string actor, CancellationToken cancellationToken);

    Task<VariantStatusResult> DecideAsync(Guid variantId, string decision, string? comment, string actor, CancellationToken cancellationToken);

    Task<ActivateResult> ActivateAsync(Guid variantId, DateOnly effectiveFrom, string actor, CancellationToken cancellationToken);

    Task<AssignmentResult> AssignAsync(AssignmentWrite write, string actor, bool learningAndDevelopment, CancellationToken cancellationToken);

    Task<ReadinessResult> ReadinessAsync(string employeeId, DateOnly asOf, string type, string viewer, string workspace, CancellationToken cancellationToken);

    Task<int> SeedAsync(CancellationToken cancellationToken);
}

public sealed class JobRoleException : Exception
{
    public JobRoleException(int status, string code, string message)
        : base(message)
    {
        Status = status;
        Code = code;
    }

    public int Status { get; }

    public string Code { get; }
}

public sealed record RoleList(IReadOnlyList<RoleListItem> Items);

public sealed record RoleListItem(
    Guid Id,
    string Code,
    string Name,
    string Summary,
    int Version,
    string Status,
    IReadOnlyList<string> Levels,
    IReadOnlyList<string> Tracks,
    int SkillCount,
    string? PickLabel,
    IReadOnlyList<VariantSummary> Variants);

public sealed record VariantSummary(Guid Id, string Competency, string Status, int Version, IReadOnlyList<string> EnabledTracks);

public sealed record RoleDetail(
    Guid Id,
    string Code,
    string Name,
    string Summary,
    int Version,
    string Status,
    string FairnessMode,
    IReadOnlyList<LevelView> Levels,
    IReadOnlyList<TrackView> Tracks,
    IReadOnlyList<SkillView> RoleSkills,
    IReadOnlyList<VariantView> Variants,
    RoleValidation Validation);

public sealed record LevelView(string Level, int Rank, string DesignationBand);

public sealed record TrackView(string Name);

public sealed record SkillView(string SkillId, string Name, string? Track, bool IsCore, string? ChoiceGroup, IReadOnlyDictionary<string, int> Targets);

public sealed record VariantView(
    Guid Id,
    string Competency,
    int Version,
    string Status,
    IReadOnlyList<string> EnabledTracks,
    IReadOnlyList<string> DisabledTracks,
    IReadOnlyList<OverrideView> Overrides,
    IReadOnlyList<string> ExcludedSkills,
    IReadOnlyList<ExtraSkillView> ExtraSkills,
    string Notes);

public sealed record OverrideView(string SkillId, string Level, int Target);

public sealed record ExtraSkillView(string SkillId, string Name, string? Track, bool IsCore, IReadOnlyDictionary<string, int> Targets);

public sealed record RoleValidation(IReadOnlyList<string> Progression, IReadOnlyList<string> Fairness, IReadOnlyList<string> Warnings);

public sealed record RoleSaveResult(Guid Id, int Version, string Status, RoleValidation Validation);

public sealed record SubmitResult(IReadOnlyList<VariantStatusResult> Variants);

public sealed record VariantStatusResult(Guid Id, string Status);

public sealed record ActivateResult(Guid Id, string Status, DateOnly EffectiveFrom, int MigratedAssignments);

public sealed record AssignmentResult(Guid Id, string EmployeeId, string AssignmentType, DateOnly EffectiveFrom);

public sealed record ReadinessResult(
    string PersonId,
    DateOnly AsOf,
    string Role,
    string Competency,
    string Level,
    string? Track,
    decimal ReadinessPct,
    int AchievedPoints,
    int TargetPoints,
    IReadOnlyList<ReadinessSkill> Skills,
    IReadOnlyList<ReadinessGap> Gaps);

public sealed record ReadinessSkill(
    string SkillId,
    string Name,
    bool IsCore,
    string? ChoiceGroup,
    int Target,
    int Current,
    int Gap,
    bool CountsForReadiness);

public sealed record ReadinessGap(string SkillId, string Name, int Target, int Current, int Gap);

public sealed record RoleWrite(
    string? Code,
    string? Name,
    string? Summary,
    int? Version,
    IReadOnlyList<LevelWrite>? Levels,
    IReadOnlyList<TrackWrite>? Tracks,
    IReadOnlyList<SkillWrite>? RoleSkills,
    IReadOnlyList<VariantWrite>? Variants);

public sealed record LevelWrite(string? Level, string? DesignationBand);

public sealed record TrackWrite(string? Name);

public sealed record SkillWrite(string? SkillId, string? Track, bool IsCore, string? ChoiceGroup, Dictionary<string, int>? Targets);

public sealed record VariantWrite(
    Guid? Id,
    string? Competency,
    IReadOnlyList<string>? EnabledTracks,
    IReadOnlyList<string>? DisabledTracks,
    IReadOnlyList<OverrideWrite>? Overrides,
    IReadOnlyList<string>? ExcludedSkills,
    IReadOnlyList<ExtraSkillWrite>? ExtraSkills,
    string? Notes);

public sealed record OverrideWrite(string? SkillId, string? Level, int Target);

public sealed record ExtraSkillWrite(string? SkillId, string? Track, bool IsCore, Dictionary<string, int>? Targets);

public sealed record AssignmentWrite(
    string? PersonId,
    Guid VariantId,
    string? Level,
    string? Track,
    string? SecondaryTrack,
    string? AssignmentType,
    DateOnly? EffectiveFrom);
