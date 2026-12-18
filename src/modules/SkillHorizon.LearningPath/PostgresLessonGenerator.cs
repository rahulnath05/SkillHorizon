using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLessonGenerator(
    NpgsqlDataSource dataSource,
    PostgresLessonMaterialLoader materialLoader,
    PostgresLessonCache lessonCache,
    ILearningPathAiCompletion aiCompletion,
    ILessonChecker lessonChecker,
    ILearningPathEventLog eventLog,
    IOptions<LearningPathOptions> options,
    ILogger<PostgresLessonGenerator> logger) : ILessonGenerator
{
    public async Task<LessonGenerationResult> GenerateDraftAsync(
        string skillCode,
        short level,
        IReadOnlyList<string>? emphasisSubTopicIds,
        CancellationToken cancellationToken)
    {
        var cached = await lessonCache.TryLoadReusableAsync(skillCode, level, cancellationToken).ConfigureAwait(false);
        if (cached is not null)
        {
            logger.LogInformation("Reusing cached lesson {LessonId} for {Skill} L{Level}", cached.LessonId, skillCode, level);
            return cached;
        }

        var material = await materialLoader.LoadAsync(skillCode, level, emphasisSubTopicIds, cancellationToken)
            .ConfigureAwait(false);
        var maxAttempts = options.Value.MaxLessonGenerationAttempts;
        IReadOnlyList<string> fixInstructions = [];
        var attemptsUsed = 0;
        string writerVersion = StructuredLessonDraftWriter.AiSkillVersion;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            attemptsUsed = attempt;
            LessonRewriteContext? rewrite = attempt > 1
                ? new LessonRewriteContext(attempt, fixInstructions)
                : null;
            JsonDocument lessonJson;
            try
            {
                lessonJson = await aiCompletion.RunLessonWriterAsync(material, rewrite, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (HttpRequestException ex)
            {
                logger.LogWarning(
                    ex,
                    "Lesson writer request failed for {Skill} L{Level} on attempt {Attempt}; using structured fallback",
                    skillCode,
                    level,
                    attempt);
                break;
            }

            using (lessonJson)
            {
            writerVersion = lessonJson.RootElement.TryGetProperty("ai_skill_version", out var versionProp)
                ? versionProp.GetString() ?? StructuredLessonDraftWriter.AiSkillVersion
                : StructuredLessonDraftWriter.AiSkillVersion;

            var expectedSubTopicIds = material.SubTopics.Select(t => t.Id).ToList();
            LessonWriterOutputValidator.EnsureComplete(lessonJson.RootElement, expectedSubTopicIds);

            using var check = await lessonChecker
                .CheckAsync(lessonJson.RootElement, material, attempt, cancellationToken)
                .ConfigureAwait(false);

            if (string.Equals(check.Result, "pass", StringComparison.Ordinal)
                || string.Equals(check.NextAction, "accept", StringComparison.Ordinal))
            {
                var accepted = JsonDocument.Parse(lessonJson.RootElement.GetRawText());
                var lessonId = await SaveLessonAsync(
                    skillCode,
                    level,
                    material,
                    accepted,
                    status: "live",
                    checkResult: "passed",
                    attemptsUsed,
                    writerVersion,
                    DeterministicLessonChecker.CheckerAiSkillVersion,
                    cancellationToken).ConfigureAwait(false);
                await eventLog.AppendAsync(
                    new LearningPathEventWrite(
                        null,
                        null,
                        null,
                        LearningPathEventTypes.LessonGenerated,
                        new Dictionary<string, object?>
                        {
                            ["skillCode"] = skillCode,
                            ["level"] = level,
                            ["lessonId"] = lessonId,
                            ["attempts"] = attemptsUsed,
                        }),
                    cancellationToken).ConfigureAwait(false);
                return new LessonGenerationResult(
                    lessonId,
                    skillCode,
                    level,
                    material.TargetDescriptor.Id,
                    "live",
                    "passed",
                    attemptsUsed,
                    false,
                    FromCache: false,
                    accepted,
                    writerVersion);
            }

            if (string.Equals(check.NextAction, "rewrite", StringComparison.Ordinal) && attempt < maxAttempts)
            {
                fixInstructions = check.FixInstructions;
                logger.LogWarning(
                    "Lesson check failed for {Skill} L{Level} attempt {Attempt}; scheduling rewrite",
                    skillCode,
                    level,
                    attempt);
                await eventLog.AppendAsync(
                    new LearningPathEventWrite(
                        null,
                        null,
                        null,
                        LearningPathEventTypes.LessonCheckFailed,
                        new Dictionary<string, object?>
                        {
                            ["skillCode"] = skillCode,
                            ["level"] = level,
                            ["attempt"] = attempt,
                        }),
                    cancellationToken).ConfigureAwait(false);
                continue;
            }

            logger.LogWarning(
                "Lesson check failed for {Skill} L{Level} attempt {Attempt}; using fallback",
                skillCode,
                level,
                attempt);
            await eventLog.AppendAsync(
                new LearningPathEventWrite(
                    null,
                    null,
                    null,
                    LearningPathEventTypes.LessonCheckFailed,
                    new Dictionary<string, object?>
                    {
                        ["skillCode"] = skillCode,
                        ["level"] = level,
                        ["attempt"] = attempt,
                    }),
                cancellationToken).ConfigureAwait(false);
            break;
            }
        }

        using var fallback = StructuredLessonDraftWriter.Write(material);
        var fallbackId = await SaveLessonAsync(
            skillCode,
            level,
            material,
            fallback,
            status: "fallback",
            checkResult: "failed",
            attemptsUsed,
            StructuredLessonDraftWriter.AiSkillVersion,
            DeterministicLessonChecker.CheckerAiSkillVersion,
            cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Lesson fallback stored for {Skill} L{Level} after {Attempts} attempts", skillCode, level, attemptsUsed);
        await eventLog.AppendAsync(
            new LearningPathEventWrite(
                null,
                null,
                null,
                LearningPathEventTypes.FallbackUsed,
                new Dictionary<string, object?>
                {
                    ["skillCode"] = skillCode,
                    ["level"] = level,
                    ["lessonId"] = fallbackId,
                    ["attempts"] = attemptsUsed,
                }),
            cancellationToken).ConfigureAwait(false);
        var fallbackStored = JsonDocument.Parse(fallback.RootElement.GetRawText());
        return new LessonGenerationResult(
            fallbackId,
            skillCode,
            level,
            material.TargetDescriptor.Id,
            "fallback",
            "failed",
            attemptsUsed,
            true,
            FromCache: false,
            fallbackStored,
            StructuredLessonDraftWriter.AiSkillVersion);
    }

    private async Task<Guid> SaveLessonAsync(
        string skillCode,
        short level,
        LessonWriterMaterial material,
        JsonDocument lessonJson,
        string status,
        string checkResult,
        int attempts,
        string writerVersion,
        string checkerVersion,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var insert = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status, check_result,
                generation_attempts, ai_skill_version_id, checker_ai_skill_version_id)
            VALUES ($1, $2, $3, $4, $5::jsonb, $6, $7, $8, $9, $10)
            RETURNING id
            """,
            connection);
        insert.Parameters.AddWithValue(skillCode);
        insert.Parameters.AddWithValue(level);
        insert.Parameters.AddWithValue(material.TargetDescriptor.Id);
        insert.Parameters.AddWithValue(LessonWriterOutputValidator.IntroPlainText(lessonJson.RootElement));
        insert.Parameters.AddWithValue(lessonJson.RootElement.GetRawText());
        insert.Parameters.AddWithValue(status);
        insert.Parameters.AddWithValue(checkResult);
        insert.Parameters.AddWithValue((short)attempts);
        insert.Parameters.AddWithValue(writerVersion);
        insert.Parameters.AddWithValue(checkerVersion);
        return (Guid)(await insert.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
    }
}