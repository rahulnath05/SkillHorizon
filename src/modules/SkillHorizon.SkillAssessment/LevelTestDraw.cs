namespace SkillHorizon.SkillAssessment;

public interface ILevelTestDraw
{
    Task<LevelTestDrawResult> DrawAsync(
        long sessionId,
        string employeeId,
        int level,
        CancellationToken cancellationToken);
}

public sealed record LevelTestDrawResult(
    long AttemptId,
    long SessionId,
    string BlueprintId,
    int Level,
    bool LimitedPool,
    IReadOnlyList<DrawnQuestionSlot> Questions);

public sealed record DrawnQuestionSlot(
    int SlotNo,
    string QuestionId,
    string SubTopicId,
    string ResponseFormat);