namespace SkillHorizon.LearningPath;

public interface ILearningPathStepActions
{
    Task<LearningPathStepDoneResult> MarkDoneByEmployeeAsync(
        string employeeId,
        Guid learningPathStepId,
        CancellationToken cancellationToken);
}

/// <summary>
/// Outcome of the employee marking a path step done. <see cref="Warning"/> is set when study is incomplete; it never blocks the action.
/// </summary>
public sealed record LearningPathStepDoneResult(
    Guid LearningPathStepId,
    string Status,
    string? Warning);