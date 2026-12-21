namespace SkillHorizon.SkillAssessment;

public static class SkillBankBlueprintDefaults
{
    public const string QuestionWriterAiVersionId = "question-writer@1.0.0";

    /// <summary>Bank size generated per skill level (matches assessment_data generator).</summary>
    public const int QuestionsPerLevel = 10;

    public const int L5JustificationSlotCount = 2;

    public static readonly IReadOnlyDictionary<int, BlueprintDefaults> ByLevel =
        new Dictionary<int, BlueprintDefaults>
        {
            [1] = new(8, 600, 70),
            [2] = new(8, 720, 70),
            [3] = new(7, 840, 70),
            [4] = new(6, 900, 70),
            [5] = new(4, 1200, 70),
        };

    public static BlueprintDefaults ForLevel(int level) =>
        ByLevel.TryGetValue(level, out var spec)
            ? spec
            : throw new ArgumentOutOfRangeException(nameof(level), level, "Level must be 1–5.");

    public static int MinutesForLevel(int level) =>
        (int)Math.Ceiling(ForLevel(level).TimeLimitSeconds / 60.0);

    public sealed record BlueprintDefaults(int QuestionCount, int TimeLimitSeconds, int PassMarkPercent);
}