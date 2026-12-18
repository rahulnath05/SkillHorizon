using System.Text.Json;
using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLessonQuestionService(
    NpgsqlDataSource dataSource,
    PostgresLessonExtenderStepResolver stepResolver,
    ILessonExtenderAiCompletion extenderAi,
    Microsoft.Extensions.Options.IOptions<LearningPathOptions> options) : ILessonQuestionService
{
    public async Task<LessonQuestionResponse> AskAsync(
        string employeeId,
        Guid stepId,
        string sectionId,
        string questionText,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(questionText))
            throw new InvalidOperationException("A question is required.");

        var limit = options.Value.MaxLessonQuestionsPerDay;
        var todayCount = await CountQuestionsTodayAsync(employeeId, cancellationToken).ConfigureAwait(false);
        if (todayCount >= limit)
            return new LessonQuestionResponse(false, null, LessonExtenderConstants.DailyQuestionLimitMessage, true);

        using var context = await stepResolver.ResolveAsync(employeeId, stepId, cancellationToken).ConfigureAwait(false);
        var material = await stepResolver.LoadMaterialAsync(context.SkillCode, context.Level, cancellationToken).ConfigureAwait(false);
        var sectionMeta = LessonSectionContent.ResolveSection(context.LessonContent.RootElement, sectionId);
        var sectionPayload = LessonSectionContent.ExtractSectionPayload(context.LessonContent.RootElement, sectionId);

        JsonDocument answer;
        try
        {
            using var generated = await extenderAi.RunAsync(
                new LessonExtenderRequest(
                    "question",
                    material,
                    null,
                    sectionMeta,
                    sectionPayload,
                    questionText.Trim(),
                    context.LessonContent.RootElement),
                null,
                cancellationToken).ConfigureAwait(false);
            LessonExtenderOutputValidators.EnsureQuestion(
                generated.RootElement,
                context.SkillCode,
                context.Level,
                sectionId);
            answer = JsonDocument.Parse(generated.RootElement.GetRawText());
        }
        catch (Exception)
        {
            return new LessonQuestionResponse(false, null, LessonExtenderConstants.QuestionUnavailableMessage, false);
        }

        await InsertQuestionAsync(
            employeeId,
            context.SkillCode,
            context.Level,
            sectionId,
            questionText.Trim(),
            answer,
            cancellationToken).ConfigureAwait(false);

        return new LessonQuestionResponse(true, answer, null, false);
    }

    private async Task<int> CountQuestionsTodayAsync(string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT COUNT(*)::int
            FROM skill_bank.lesson_question
            WHERE employee_id = $1
              AND created_at >= date_trunc('day', (now() AT TIME ZONE 'UTC'))
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        return (int)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
    }

    private async Task InsertQuestionAsync(
        string employeeId,
        string skillCode,
        short level,
        string sectionId,
        string question,
        JsonDocument answer,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.lesson_question (
                employee_id, skill_id, level, section_id, question, answer_json)
            VALUES ($1, $2, $3, $4, $5, $6::jsonb)
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(skillCode);
        command.Parameters.AddWithValue(level);
        command.Parameters.AddWithValue(sectionId);
        command.Parameters.AddWithValue(question);
        command.Parameters.AddWithValue(answer.RootElement.GetRawText());
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}