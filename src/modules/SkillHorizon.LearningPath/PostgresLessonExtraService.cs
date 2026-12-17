using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLessonExtraService(
    NpgsqlDataSource dataSource,
    PostgresLessonExtenderStepResolver stepResolver,
    ILessonExtenderAiCompletion extenderAi,
    ILessonChecker lessonChecker,
    IOptions<LearningPathOptions> options,
    ILogger<PostgresLessonExtraService> logger) : ILessonExtraService
{
    public async Task<LessonExtraResponse> GetOrGenerateAsync(
        string employeeId,
        Guid stepId,
        string sectionId,
        string extraType,
        CancellationToken cancellationToken)
    {
        if (!LessonExtenderConstants.ExtraTypes.Contains(extraType))
            throw new InvalidOperationException("That extra type is not supported.");

        using var context = await stepResolver.ResolveAsync(employeeId, stepId, cancellationToken).ConfigureAwait(false);
        var material = await stepResolver.LoadMaterialAsync(context.SkillCode, context.Level, cancellationToken).ConfigureAwait(false);
        _ = LessonSectionContent.ResolveSection(context.LessonContent.RootElement, sectionId);
        var sectionPayload = LessonSectionContent.ExtractSectionPayload(context.LessonContent.RootElement, sectionId);
        var sectionMeta = LessonSectionContent.ResolveSection(context.LessonContent.RootElement, sectionId);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await AcquireExtraLockAsync(connection, transaction, context.SkillCode, context.Level, sectionId, extraType, cancellationToken)
            .ConfigureAwait(false);

        var live = await TryLoadLiveExtraAsync(
            connection,
            transaction,
            context.SkillCode,
            context.Level,
            sectionId,
            extraType,
            cancellationToken).ConfigureAwait(false);
        if (live is not null)
        {
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return new LessonExtraResponse(true, live, null);
        }

        await DeleteFailedExtraAsync(
            connection,
            transaction,
            context.SkillCode,
            context.Level,
            sectionId,
            extraType,
            cancellationToken).ConfigureAwait(false);

        var placeholderId = await InsertGeneratingExtraAsync(
            connection,
            transaction,
            context.SkillCode,
            context.Level,
            sectionId,
            extraType,
            cancellationToken).ConfigureAwait(false);

        var maxAttempts = options.Value.MaxLessonExtraGenerationAttempts;
        IReadOnlyList<string> fixInstructions = [];
        JsonDocument? accepted = null;
        var attemptsUsed = 0;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            attemptsUsed = attempt;
            LessonExtenderRewriteContext? rewrite = attempt > 1
                ? new LessonExtenderRewriteContext(attempt, fixInstructions)
                : null;
            using var generated = await extenderAi.RunAsync(
                new LessonExtenderRequest(
                    "extra",
                    material,
                    extraType,
                    sectionMeta,
                    sectionPayload,
                    null,
                    context.LessonContent.RootElement),
                rewrite,
                cancellationToken).ConfigureAwait(false);

            LessonExtenderOutputValidators.EnsureExtra(
                generated.RootElement,
                context.SkillCode,
                context.Level,
                sectionId,
                extraType);

            using var check = await lessonChecker.CheckExtraAsync(
                generated.RootElement,
                material,
                extraType,
                sectionId,
                attempt,
                cancellationToken).ConfigureAwait(false);

            if (string.Equals(check.Result, "pass", StringComparison.Ordinal)
                || string.Equals(check.NextAction, "accept", StringComparison.Ordinal))
            {
                accepted = JsonDocument.Parse(generated.RootElement.GetRawText());
                break;
            }

            if (string.Equals(check.NextAction, "rewrite", StringComparison.Ordinal) && attempt < maxAttempts)
            {
                fixInstructions = check.FixInstructions;
                continue;
            }

            break;
        }

        if (accepted is null)
        {
            await MarkExtraFailedAsync(connection, transaction, placeholderId, attemptsUsed, cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            logger.LogWarning(
                "Extra generation failed for {Skill} L{Level} {Section} {Type} after {Attempts} attempts",
                context.SkillCode,
                context.Level,
                sectionId,
                extraType,
                attemptsUsed);
            return new LessonExtraResponse(false, null, LessonExtenderConstants.ExtraUnavailableMessage);
        }

        await PromoteExtraLiveAsync(
            connection,
            transaction,
            placeholderId,
            accepted,
            attemptsUsed,
            cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new LessonExtraResponse(true, accepted, null);
    }

    private static async Task AcquireExtraLockAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string skillCode,
        short level,
        string sectionId,
        string extraType,
        CancellationToken cancellationToken)
    {
        var hash = HashCode.Combine(skillCode, level, sectionId, extraType);
        await using var command = new NpgsqlCommand("SELECT pg_advisory_xact_lock($1)", connection, transaction);
        command.Parameters.AddWithValue((long)hash);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<JsonDocument?> TryLoadLiveExtraAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string skillCode,
        short level,
        string sectionId,
        string extraType,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT content_json
            FROM skill_bank.lesson_extra
            WHERE skill_id = $1 AND level = $2 AND section_id = $3 AND extra_type = $4
              AND status = 'live'
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(skillCode);
        command.Parameters.AddWithValue(level);
        command.Parameters.AddWithValue(sectionId);
        command.Parameters.AddWithValue(extraType);
        var json = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
        return json is null ? null : JsonDocument.Parse(json);
    }

    private static async Task DeleteFailedExtraAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string skillCode,
        short level,
        string sectionId,
        string extraType,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            DELETE FROM skill_bank.lesson_extra
            WHERE skill_id = $1 AND level = $2 AND section_id = $3 AND extra_type = $4
              AND status IN ('failed', 'generating')
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(skillCode);
        command.Parameters.AddWithValue(level);
        command.Parameters.AddWithValue(sectionId);
        command.Parameters.AddWithValue(extraType);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<Guid> InsertGeneratingExtraAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string skillCode,
        short level,
        string sectionId,
        string extraType,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.lesson_extra (
                skill_id, level, section_id, extra_type, content_json, status, check_result)
            VALUES ($1, $2, $3, $4, '{}'::jsonb, 'generating', 'pending')
            RETURNING id
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(skillCode);
        command.Parameters.AddWithValue(level);
        command.Parameters.AddWithValue(sectionId);
        command.Parameters.AddWithValue(extraType);
        return (Guid)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
    }

    private static async Task MarkExtraFailedAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid id,
        int attempts,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            UPDATE skill_bank.lesson_extra
            SET status = 'failed', check_result = 'failed', generation_attempts = $2
            WHERE id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue((short)attempts);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task PromoteExtraLiveAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid id,
        JsonDocument content,
        int attempts,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            UPDATE skill_bank.lesson_extra
            SET content_json = $2::jsonb,
                status = 'live',
                check_result = 'passed',
                generation_attempts = $3,
                extender_ai_skill_version_id = $4
            WHERE id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue(content.RootElement.GetRawText());
        command.Parameters.AddWithValue((short)attempts);
        command.Parameters.AddWithValue(LessonExtenderConstants.ExtenderAiSkillVersion);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}