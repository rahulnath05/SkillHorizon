using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLearningPathPracticeReader(NpgsqlDataSource dataSource) : ILearningPathPracticeReader
{
    public async Task<IReadOnlyList<PracticeItemSnapshot>> ListForLessonAsync(
        Guid lessonId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var items = new NpgsqlCommand(
            """
            SELECT id, sort_order, prompt
            FROM skill_bank.practice_item
            WHERE lesson_id = $1
            ORDER BY sort_order
            """,
            connection);
        items.Parameters.AddWithValue(lessonId);
        var rows = new List<(Guid Id, short SortOrder, string Prompt)>();
        await using (var reader = await items.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                rows.Add((reader.GetGuid(0), reader.GetInt16(1), reader.GetString(2)));
            }
        }

        var list = new List<PracticeItemSnapshot>(rows.Count);
        foreach (var row in rows)
        {
            var options = await LoadOptionsAsync(connection, row.Id, cancellationToken).ConfigureAwait(false);
            list.Add(new PracticeItemSnapshot(row.Id, row.SortOrder, row.Prompt, options));
        }

        return list;
    }

    private static async Task<IReadOnlyList<PracticeItemOptionSnapshot>> LoadOptionsAsync(
        NpgsqlConnection connection,
        Guid practiceItemId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT id, label, option_text, is_correct
            FROM skill_bank.practice_item_option
            WHERE practice_item_id = $1
            ORDER BY label
            """,
            connection);
        command.Parameters.AddWithValue(practiceItemId);
        var options = new List<PracticeItemOptionSnapshot>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            options.Add(new PracticeItemOptionSnapshot(
                reader.GetGuid(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetBoolean(3)));
        }

        return options;
    }
}

public sealed class PostgresWeeklyPlanReader(NpgsqlDataSource dataSource) : IWeeklyPlanReader
{
    public async Task<WeeklyPlanSnapshot?> GetForWeekAsync(
        string employeeId,
        Guid learningPathId,
        DateOnly weekStart,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT id, learning_path_id, employee_id, hours_per_week, week_start,
                   planned_step_ids, expected_finish_date, updated_at
            FROM skill_bank.weekly_plan
            WHERE employee_id = $1 AND learning_path_id = $2 AND week_start = $3
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(learningPathId);
        command.Parameters.AddWithValue(weekStart);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new WeeklyPlanSnapshot(
            reader.GetGuid(0),
            reader.GetGuid(1),
            reader.GetString(2),
            reader.GetDecimal(3),
            reader.GetFieldValue<DateOnly>(4),
            reader.GetFieldValue<Guid[]>(5),
            reader.IsDBNull(6) ? null : reader.GetFieldValue<DateOnly>(6),
            reader.GetFieldValue<DateTimeOffset>(7));
    }
}