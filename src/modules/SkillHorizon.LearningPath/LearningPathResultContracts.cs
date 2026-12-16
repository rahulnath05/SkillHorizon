namespace SkillHorizon.LearningPath;

public interface IAssessmentResultNoticeApplier
{
    Task<IReadOnlyList<LearningPathStepResultApplication>> ApplyPendingForEmployeeAsync(
        string employeeId,
        CancellationToken cancellationToken);
}

public sealed record LearningPathStepResultApplication(
    long NoticeId,
    Guid LearningPathStepId,
    bool Passed,
    string StepStatus,
    IReadOnlyList<string> FocusSubTopicIds);