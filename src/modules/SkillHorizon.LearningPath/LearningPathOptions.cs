namespace SkillHorizon.LearningPath;

public sealed class LearningPathOptions
{
    public const string SectionName = "LearningPath";

    /// <summary>Folder containing learning-path-lesson-writer.md and related skill pack files (relative to repo root or absolute).</summary>
    public string SkillPackDirectory { get; set; } = "docs/plans/learning-path";

    public int MaxLessonGenerationAttempts { get; set; } = 3;

    public int MaxLessonExtraGenerationAttempts { get; set; } = 3;

    public int MaxLessonQuestionsPerDay { get; set; } = 20;
}

/// <summary>Mutable test hook (always zero in production requests).</summary>
public sealed class LessonCheckTestOverrides
{
    public int ForcedFailuresRemaining { get; set; }
}