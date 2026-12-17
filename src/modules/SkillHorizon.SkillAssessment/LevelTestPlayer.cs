namespace SkillHorizon.SkillAssessment;

public interface ILevelTestPlayer
{
    Task<LevelTestScreenView> LoadAsync(
        long sessionId,
        string employeeId,
        CancellationToken cancellationToken);

    Task SaveAnswerAsync(
        long sessionId,
        long exposureId,
        string employeeId,
        SaveLevelTestAnswerBody body,
        CancellationToken cancellationToken);

    Task AbandonSessionAsync(
        long sessionId,
        string employeeId,
        CancellationToken cancellationToken);
}

public sealed record SaveLevelTestAnswerBody(
    IReadOnlyList<string>? SelectedOptionIds,
    string? JustificationText);

public sealed record LevelTestScreenView(
    long SessionId,
    string SkillCode,
    string SkillName,
    string SessionStatus,
    int MaxLevelsPerSitting,
    int? SessionVerifiedLevel,
    LevelTestActiveAttemptView? ActiveAttempt,
    LevelTestBetweenLevelsView? BetweenLevels);

public sealed record LevelTestActiveAttemptView(
    long AttemptId,
    int Level,
    int LevelNumberInSitting,
    int QuestionCount,
    int TimeLimitSeconds,
    int SecondsLeft,
    IReadOnlyList<LevelTestQuestionView> Questions);

public sealed record LevelTestQuestionView(
    long ExposureId,
    int SlotIndex,
    string QuestionId,
    string ResponseFormat,
    string Stem,
    string? CodeSnippet,
    IReadOnlyList<LevelTestOptionView> Options,
    IReadOnlyList<string> SelectedOptionIds,
    string? JustificationText,
    bool Answered);

public sealed record LevelTestOptionView(string OptionId, string Label, string Text);

public sealed record LevelTestBetweenLevelsView(
    int SubmittedLevel,
    int NextLevel,
    int NextQuestionCount,
    int NextMinutes,
    string SkillName,
    int LevelNumberInSitting);