namespace SkillHorizon.SkillAssessment;

public sealed record AssessmentQuestionGenerationContext(
    string SkillCode,
    string SkillName,
    string? SkillDefinition,
    int Level,
    DescriptorPromptContext TargetDescriptor,
    DescriptorPromptContext? PreviousLevelDescriptor,
    IReadOnlyList<SubTopicPromptContext> SubTopics);

public sealed record DescriptorPromptContext(
    int Level,
    string LevelName,
    string WhatTheyKnow,
    string WhatTheyCanDo,
    string Independence,
    string Scope,
    string OutOfScope,
    IReadOnlyList<string> CommonMistakes);

public sealed record SubTopicPromptContext(string Id, string Name, string Description, int SortOrder);

public sealed record GeneratedSkillLevelBank(IReadOnlyList<GeneratedAssessmentQuestion> Questions);

public sealed record GeneratedAssessmentQuestion(
    int QuestionNumber,
    string SubTopicId,
    string FamilyKey,
    string QuestionStyle,
    string ResponseFormat,
    string Stem,
    string? CodeSnippet,
    string? SnippetLanguage,
    string Explanation,
    decimal DifficultyEstimate,
    int EstimatedSeconds,
    bool NeedsFactRecheck,
    IReadOnlyList<GeneratedQuestionOption> Options,
    IReadOnlyList<GeneratedQuestionRubricCriterion> Rubrics);

public sealed record GeneratedQuestionOption(
    string Label,
    string OptionText,
    bool IsCorrect,
    short? CorrectRank,
    string Explanation);

public sealed record GeneratedQuestionRubricCriterion(
    short CriterionNo,
    string Criterion,
    short MaxPoints,
    string FullCredit,
    string PartialCredit,
    string NoCredit,
    string? ExampleStrong,
    string? ExampleWeak);