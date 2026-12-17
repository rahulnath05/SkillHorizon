using System.Text.Json;

namespace SkillHorizon.LearningPath;

public interface ILearningPathAiCompletion
{
    Task<JsonDocument> RunLessonWriterAsync(
        LessonWriterMaterial material,
        LessonRewriteContext? rewrite,
        CancellationToken cancellationToken);
}

public sealed record LessonRewriteContext(int Attempt, IReadOnlyList<string> FixInstructions);

public interface ILessonChecker
{
    Task<LessonCheckOutcome> CheckAsync(
        JsonElement lesson,
        LessonWriterMaterial material,
        int attempt,
        CancellationToken cancellationToken);

    Task<LessonCheckOutcome> CheckExtraAsync(
        JsonElement extra,
        LessonWriterMaterial material,
        string extraType,
        string sectionId,
        int attempt,
        CancellationToken cancellationToken);
}

public sealed record LessonCheckOutcome(
    string Result,
    string NextAction,
    double AverageScore,
    IReadOnlyList<string> FixInstructions,
    JsonDocument Raw) : IDisposable
{
    public void Dispose() => Raw.Dispose();
}

public interface ILessonGenerator
{
    Task<LessonGenerationResult> GenerateDraftAsync(
        string skillCode,
        short level,
        IReadOnlyList<string>? emphasisSubTopicIds,
        CancellationToken cancellationToken);
}

public sealed record LessonGenerationResult(
    Guid LessonId,
    string SkillCode,
    short Level,
    string DescriptorId,
    string Status,
    string CheckResult,
    int GenerationAttempts,
    bool UsedFallback,
    bool FromCache,
    JsonDocument Content,
    string AiSkillVersionId) : IDisposable
{
    public void Dispose() => Content.Dispose();
}

public sealed class LessonWriterInvocationCounter
{
    public int Count;
}

public sealed record LessonWriterMaterial(
    string SkillCode,
    string SkillName,
    string? TechnologyArea,
    string? SkillGroup,
    string? Definition,
    short TargetLevel,
    string LevelName,
    DescriptorSnapshot TargetDescriptor,
    DescriptorSnapshot? PreviousDescriptor,
    IReadOnlyList<SubTopicSnapshot> SubTopics,
    IReadOnlyList<string> EmphasisSubTopicIds);

public sealed record DescriptorSnapshot(
    string Id,
    string LevelName,
    string WhatTheyKnow,
    string WhatTheyCanDo,
    string Independence,
    string Scope,
    string OutOfScope,
    IReadOnlyList<string> CommonMistakes);

public sealed record SubTopicSnapshot(string Id, string Name, string Description, short SortOrder);