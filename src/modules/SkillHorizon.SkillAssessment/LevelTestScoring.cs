namespace SkillHorizon.SkillAssessment;

public interface ILevelTestScoring
{
    Task<LevelTestSubmitResult> SubmitAsync(
        long sessionId,
        long attemptId,
        string employeeId,
        IReadOnlyList<LevelTestAnswer>? answers,
        CancellationToken cancellationToken);
}

public sealed record LevelTestAnswer(
    long ExposureId,
    IReadOnlyList<string> SelectedOptionIds,
    string? JustificationText);

public sealed record LevelTestSubmitResult(
    long AttemptId,
    long SessionId,
    int Level,
    decimal ScorePercent,
    int PassMarkPercent,
    bool Passed,
    string Outcome,
    IReadOnlyList<ScoredExposureRow> Exposures);

public sealed record ScoredExposureRow(
    long ExposureId,
    string QuestionId,
    decimal Score,
    string GradingStatus);