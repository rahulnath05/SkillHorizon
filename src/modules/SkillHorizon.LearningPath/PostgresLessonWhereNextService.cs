using System.Text.Json;
using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLessonWhereNextService(
    NpgsqlDataSource dataSource,
    PostgresLessonExtenderStepResolver stepResolver,
    ILessonExtenderAiCompletion extenderAi) : ILessonWhereNextService
{
    public async Task<LessonWhereNextResponse> GetAsync(
        string employeeId,
        Guid stepId,
        CancellationToken cancellationToken)
    {
        using var context = await stepResolver.ResolveAsync(employeeId, stepId, cancellationToken).ConfigureAwait(false);
        var cached = await TryLoadLiveAsync(context.LessonId, cancellationToken).ConfigureAwait(false);
        if (cached is not null)
            return new LessonWhereNextResponse(true, cached);

        var material = await stepResolver.LoadMaterialAsync(context.SkillCode, context.Level, cancellationToken).ConfigureAwait(false);

        JsonDocument? accepted = null;
        try
        {
            using var generated = await extenderAi.RunAsync(
                new LessonExtenderRequest(
                    "where_next",
                    material,
                    null,
                    null,
                    null,
                    null,
                    context.LessonContent.RootElement),
                null,
                cancellationToken).ConfigureAwait(false);
            LessonExtenderOutputValidators.EnsureWhereNext(generated.RootElement, context.SkillCode, context.Level);
            accepted = JsonDocument.Parse(generated.RootElement.GetRawText());
        }
        catch (Exception)
        {
            await SetWhereNextStatusAsync(context.LessonId, "failed", null, cancellationToken).ConfigureAwait(false);
            return new LessonWhereNextResponse(false, null);
        }

        await SetWhereNextStatusAsync(context.LessonId, "live", accepted, cancellationToken).ConfigureAwait(false);
        return new LessonWhereNextResponse(true, accepted);
    }

    private async Task<JsonDocument?> TryLoadLiveAsync(Guid lessonId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT where_next_json
            FROM skill_bank.lesson
            WHERE id = $1 AND where_next_status = 'live' AND where_next_json IS NOT NULL
            """,
            connection);
        command.Parameters.AddWithValue(lessonId);
        var json = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
        return json is null ? null : JsonDocument.Parse(json);
    }

    private async Task SetWhereNextStatusAsync(
        Guid lessonId,
        string status,
        JsonDocument? payload,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            UPDATE skill_bank.lesson
            SET where_next_status = $2,
                where_next_json = $3::jsonb
            WHERE id = $1
            """,
            connection);
        command.Parameters.AddWithValue(lessonId);
        command.Parameters.AddWithValue(status);
        command.Parameters.AddWithValue(payload is null ? DBNull.Value : payload.RootElement.GetRawText());
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}