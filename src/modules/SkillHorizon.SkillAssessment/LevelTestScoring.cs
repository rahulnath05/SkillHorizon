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
    IReadOnlyList<ScoredExposureRow> Exposures,
    string SessionStatus,
    int LevelTestsCount,
    int? NextLevel,
    string? StopReason,
    int SessionVerifiedLevel,
    AssessmentResultNotice? ResultNotice,
    LevelTestNextLevelPreview? NextLevelPreview = null);

public sealed record LevelTestNextLevelPreview(int Level, int QuestionCount, int Minutes);

public sealed record ScoredExposureRow(
    long ExposureId,
    string QuestionId,
    decimal Score,
    string GradingStatus);