using System.Text.Json;
using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLessonExtenderStepResolver(
    NpgsqlDataSource dataSource,
    PostgresLessonMaterialLoader materialLoader) : ILessonExtenderStepResolver
{
    public async Task<LessonExtenderStepContext> ResolveAsync(
        string employeeId,
        Guid stepId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT s.skill_id, s.to_level, s.lesson_id
            FROM skill_bank.learning_path_step s
            INNER JOIN skill_bank.learning_path p ON p.id = s.learning_path_id
            WHERE s.id = $1 AND p.employee_id = $2
            """,
            connection);
        command.Parameters.AddWithValue(stepId);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("Learning path step was not found.");
        var skill = reader.GetString(0);
        var level = reader.GetInt16(1);
        if (reader.IsDBNull(2))
            throw new InvalidOperationException("Path step has no lesson assigned yet.");
        var lessonId = reader.GetGuid(2);
        await reader.CloseAsync().ConfigureAwait(false);

        await using var lessonCmd = new NpgsqlCommand("SELECT content FROM skill_bank.lesson WHERE id = $1", connection);
        lessonCmd.Parameters.AddWithValue(lessonId);
        var contentText = (string)(await lessonCmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
        var content = JsonDocument.Parse(contentText);
        return new LessonExtenderStepContext(stepId, skill, level, lessonId, content);
    }

    public async Task<LessonWriterMaterial> LoadMaterialAsync(
        string skillCode,
        short level,
        CancellationToken cancellationToken) =>
        await materialLoader.LoadAsync(skillCode, level, null, cancellationToken).ConfigureAwait(false);
}