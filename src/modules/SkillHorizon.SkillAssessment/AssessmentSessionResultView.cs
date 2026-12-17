namespace SkillHorizon.SkillAssessment;

public interface IAssessmentSessionResultView
{
    Task<AssessmentSessionResultScreen> LoadAsync(
        long sessionId,
        string employeeId,
        CancellationToken cancellationToken);
}

public sealed record AssessmentSessionResultScreen(
    long SessionId,
    string Kind,
    string SkillCode,
    string SkillName,
    string DisplayName,
    string? RoleTitle,
    int TargetLevel,
    int VerifiedLevel,
    int? PreviousVerifiedLevel,
    int Gap,
    string Status,
    bool RetakeFailedKeepsLevel,
    bool L5PendingGrading,
    bool ResultSaved,
    bool BenchmarkAchieved,
    bool BenchmarkJustAchieved,
    int? CoreAtTarget,
    int? CoreAssessable,
    DateTimeOffset? CooldownUntil,
    int PassMarkPercent,
    IReadOnlyList<AssessmentSessionLevelResultRow> Levels,
    IReadOnlyList<AssessmentSessionFocusArea> FocusAreas,
    int? LearningLevel,
    Guid? LearningPathStepId);

public sealed record AssessmentSessionLevelResultRow(
    int Level,
    int? CorrectCount,
    int QuestionCount,
    decimal? ScorePercent,
    bool? Passed,
    bool PendingGrading);

public sealed record AssessmentSessionFocusArea(string SubTopicId, string Name);