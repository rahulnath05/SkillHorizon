namespace SkillHorizon.LearningPath;

public interface ILearningPathGapReader
{
    Task<LearningPathGapSnapshot> ReadForEmployeeAsync(string employeeId, CancellationToken cancellationToken);
}

/// <summary>
/// Gaps that become learning path steps (status <c>gap</c> only) plus prompts for skills not yet assessed.
/// </summary>
public sealed record LearningPathGapSnapshot(
    IReadOnlyList<LearningPathGapRow> Gaps,
    IReadOnlyList<LearningPathAssessmentPrompt> AssessmentPrompts);

public sealed record LearningPathGapRow(
    string SkillCode,
    string Name,
    int TargetLevel,
    int VerifiedLevel,
    int Gap,
    bool IsCore,
    string? ChoiceGroupLabel,
    IReadOnlyList<string> MissedSubTopicIds,
    DateTimeOffset? CooldownUntil,
    long? LastSessionId,
    DateTimeOffset UpdatedAt);

/// <summary>
/// Role skill with status <c>not_tested</c> — suggest taking the assessment; not a path step.
/// </summary>
public sealed record LearningPathAssessmentPrompt(
    string SkillCode,
    string Name,
    int TargetLevel,
    bool IsCore,
    string Message);

public interface ISkillPrerequisites
{
    Task<IReadOnlyList<SkillPrerequisite>> ListAllAsync(CancellationToken cancellationToken);
}

public sealed record SkillPrerequisite(string SkillCode, string PrerequisiteSkillCode, string Note);

public interface ILearningPathGenerator
{
    Task<LearningPathGenerationResult> GenerateRolePathAsync(string employeeId, CancellationToken cancellationToken);

    /// <summary>
    /// Ensures the active role path exists and has open steps for current gaps without removing existing steps.
    /// </summary>
    Task<LearningPathGenerationResult> SyncRolePathFromGapsAsync(string employeeId, CancellationToken cancellationToken);
}

public sealed record LearningPathGenerationResult(
    Guid LearningPathId,
    string Kind,
    IReadOnlyList<GeneratedLearningPathStep> Steps);

public sealed record GeneratedLearningPathStep(
    Guid Id,
    string SkillCode,
    int FromLevel,
    int ToLevel,
    int StepOrder,
    string Status,
    IReadOnlyList<string> FocusSubTopicIds);