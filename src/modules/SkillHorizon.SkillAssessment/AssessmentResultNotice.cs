namespace SkillHorizon.SkillAssessment;

public sealed record AssessmentResultNotice(
    long NoticeId,
    string EmployeeId,
    string SkillCode,
    long SessionId,
    Guid? LearningPathStepId,
    int VerifiedLevel,
    bool? Passed,
    IReadOnlyList<string> MissedSubTopicIds,
    DateTimeOffset CreatedAt);