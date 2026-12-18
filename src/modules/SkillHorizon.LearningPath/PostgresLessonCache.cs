using System.Text.Json;
using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLessonCache(NpgsqlDataSource dataSource)
{
    public async Task<LessonGenerationResult?> TryLoadReusableAsync(
        string skillCode,
        short level,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT id, descriptor_id, intro_text, content, status, check_result, generation_attempts, ai_skill_version_id
            FROM skill_bank.lesson
            WHERE skill_id = $1 AND level = $2
              AND status IN ('live', 'fallback')
            ORDER BY CASE status WHEN 'live' THEN 0 ELSE 1 END, created_at DESC
            LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue(skillCode);
        command.Parameters.AddWithValue(level);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;

        var lessonId = reader.GetGuid(0);
        var descriptorId = reader.GetString(1);
        var contentJson = reader.GetString(3);
        var status = reader.GetString(4);
        var checkResult = reader.GetString(5);
        var attempts = reader.GetInt16(6);
        var writerVersion = reader.IsDBNull(7) ? StructuredLessonDraftWriter.AiSkillVersion : reader.GetString(7);
        var content = JsonDocument.Parse(contentJson);
        return new LessonGenerationResult(
            lessonId,
            skillCode,
            level,
            descriptorId,
            status,
            checkResult,
            attempts,
            string.Equals(status, "fallback", StringComparison.Ordinal),
            FromCache: true,
            content,
            writerVersion);
    }
}