using System.Text.Json;

namespace SkillHorizon.LearningPath;

public interface ILearningPathAiCompletion
{
    Task<JsonDocument> RunLessonWriterAsync(LessonWriterMaterial material, CancellationToken cancellationToken);
}

public interface ILessonGenerator
{
    Task<LessonDraftRecord> GenerateDraftAsync(
        string skillCode,
        short level,
        IReadOnlyList<string>? emphasisSubTopicIds,
        CancellationToken cancellationToken);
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

public sealed record LessonDraftRecord(
    Guid LessonId,
    string SkillCode,
    short Level,
    string DescriptorId,
    string IntroText,
    JsonDocument Content,
    string AiSkillVersionId);