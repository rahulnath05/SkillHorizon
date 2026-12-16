using System.Text.Json;
using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLessonGenerator(
    NpgsqlDataSource dataSource,
    PostgresLessonMaterialLoader materialLoader,
    ILearningPathAiCompletion aiCompletion) : ILessonGenerator
{
    public async Task<LessonDraftRecord> GenerateDraftAsync(
        string skillCode,
        short level,
        IReadOnlyList<string>? emphasisSubTopicIds,
        CancellationToken cancellationToken)
    {
        var material = await materialLoader.LoadAsync(skillCode, level, emphasisSubTopicIds, cancellationToken)
            .ConfigureAwait(false);
        using var lessonJson = await aiCompletion.RunLessonWriterAsync(material, cancellationToken).ConfigureAwait(false);
        var expectedSubTopicIds = material.SubTopics.Select(t => t.Id).ToList();
        LessonWriterOutputValidator.EnsureComplete(lessonJson.RootElement, expectedSubTopicIds);

        var introText = LessonWriterOutputValidator.IntroPlainText(lessonJson.RootElement);
        var aiVersion = lessonJson.RootElement.TryGetProperty("ai_skill_version", out var versionProp)
            ? versionProp.GetString() ?? StructuredLessonDraftWriter.AiSkillVersion
            : StructuredLessonDraftWriter.AiSkillVersion;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var insert = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status, check_result,
                generation_attempts, ai_skill_version_id)
            VALUES ($1, $2, $3, $4, $5::jsonb, 'draft', 'pending', 1, $6)
            RETURNING id
            """,
            connection);
        insert.Parameters.AddWithValue(skillCode);
        insert.Parameters.AddWithValue(level);
        insert.Parameters.AddWithValue(material.TargetDescriptor.Id);
        insert.Parameters.AddWithValue(introText);
        insert.Parameters.AddWithValue(lessonJson.RootElement.GetRawText());
        insert.Parameters.AddWithValue(aiVersion);
        var lessonId = (Guid)(await insert.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;

        return new LessonDraftRecord(
            lessonId,
            skillCode,
            level,
            material.TargetDescriptor.Id,
            introText,
            JsonDocument.Parse(lessonJson.RootElement.GetRawText()),
            aiVersion);
    }
}