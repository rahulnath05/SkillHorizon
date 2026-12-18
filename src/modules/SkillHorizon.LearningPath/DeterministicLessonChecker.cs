using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SkillHorizon.LearningPath;

public sealed class DeterministicLessonChecker(
    IOptions<LearningPathOptions> options,
    LessonCheckTestOverrides testOverrides,
    ILogger<DeterministicLessonChecker> logger) : ILessonChecker
{
    public const string CheckerAiSkillVersion = "lesson-checker@1.0.0";
    private const string CheckerFileName = LearningPathSkillPack.CheckerFileName;

    public Task<LessonCheckOutcome> CheckAsync(
        JsonElement lesson,
        LessonWriterMaterial material,
        int attempt,
        CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        EnsureCheckerSkillPresent();

        if (testOverrides.ForcedFailuresRemaining > 0)
        {
            testOverrides.ForcedFailuresRemaining--;
            var next = attempt < options.Value.MaxLessonGenerationAttempts ? "rewrite" : "fallback";
            logger.LogWarning(
                "Lesson check forced fail for {Skill} L{Level} attempt {Attempt} next {NextAction}",
                material.SkillCode,
                material.TargetLevel,
                attempt,
                next);
            return Task.FromResult(BuildOutcome(
                material,
                attempt,
                result: "fail",
                nextAction: next,
                average: 2.0,
                fixInstructions: ["Forced failure for test: broaden exercise model answers."]));
        }

        try
        {
            var expected = material.SubTopics.Select(t => t.Id).ToList();
            LessonWriterOutputValidator.EnsureComplete(lesson, expected);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Lesson check failed for {Skill} L{Level} attempt {Attempt}",
                material.SkillCode,
                material.TargetLevel,
                attempt);
            var next = attempt < options.Value.MaxLessonGenerationAttempts ? "rewrite" : "fallback";
            return Task.FromResult(BuildOutcome(
                material,
                attempt,
                result: "fail",
                nextAction: next,
                average: 1.0,
                fixInstructions: [ex.Message]));
        }

        logger.LogInformation(
            "Lesson check passed for {Skill} L{Level} attempt {Attempt}",
            material.SkillCode,
            material.TargetLevel,
            attempt);
        return Task.FromResult(BuildOutcome(
            material,
            attempt,
            result: "pass",
            nextAction: "accept",
            average: 4.6,
            fixInstructions: []));
    }

    public Task<LessonCheckOutcome> CheckExtraAsync(
        JsonElement extra,
        LessonWriterMaterial material,
        string extraType,
        string sectionId,
        int attempt,
        CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        EnsureCheckerSkillPresent();

        if (testOverrides.ForcedFailuresRemaining > 0)
        {
            testOverrides.ForcedFailuresRemaining--;
            var max = options.Value.MaxLessonExtraGenerationAttempts;
            var next = attempt < max ? "rewrite" : "fallback";
            return Task.FromResult(BuildOutcome(
                material,
                attempt,
                result: "fail",
                nextAction: next,
                average: 2.0,
                fixInstructions: ["Forced failure for test: tighten extra examples."]));
        }

        try
        {
            LessonExtenderOutputValidators.EnsureExtra(extra, material.SkillCode, material.TargetLevel, sectionId, extraType);
        }
        catch (Exception ex)
        {
            var max = options.Value.MaxLessonExtraGenerationAttempts;
            var next = attempt < max ? "rewrite" : "fallback";
            return Task.FromResult(BuildOutcome(
                material,
                attempt,
                result: "fail",
                nextAction: next,
                average: 1.0,
                fixInstructions: [ex.Message]));
        }

        return Task.FromResult(BuildOutcome(
            material,
            attempt,
            result: "pass",
            nextAction: "accept",
            average: 4.6,
            fixInstructions: []));
    }

    private void EnsureCheckerSkillPresent()
    {
        var packRoot = SkillPackPathResolver.Resolve(options.Value.SkillPackDirectory);
        var checkerPath = Path.Combine(packRoot, CheckerFileName);
        if (!File.Exists(checkerPath))
        {
            throw new InvalidOperationException(
                $"Lesson checker skill file was not found at '{checkerPath}'. Set {LearningPathOptions.SectionName}:SkillPackDirectory.");
        }
    }

    private static LessonCheckOutcome BuildOutcome(
        LessonWriterMaterial material,
        int attempt,
        string result,
        string nextAction,
        double average,
        IReadOnlyList<string> fixInstructions)
    {
        var payload = new
        {
            schema_version = "lesson-check-1.0",
            skill_id = material.SkillCode,
            level = material.TargetLevel,
            attempt,
            result,
            average_score = average,
            checks = Array.Empty<object>(),
            issues = Array.Empty<object>(),
            fix_instructions = fixInstructions,
            next_action = nextAction,
            ai_skill_version = CheckerAiSkillVersion,
        };
        return new LessonCheckOutcome(
            result,
            nextAction,
            average,
            fixInstructions,
            JsonDocument.Parse(JsonSerializer.Serialize(payload)));
    }
}