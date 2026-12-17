using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresWeeklyPlanWriter(NpgsqlDataSource dataSource) : IWeeklyPlanWriter
{
    public async Task<WeeklyPlanSnapshot?> SaveAsync(
        string employeeId,
        Guid learningPathId,
        decimal? hoursPerWeek,
        int totalRemainingMinutes,
        CancellationToken cancellationToken)
    {
        var weekStart = StartOfWeekUtc(DateOnly.FromDateTime(DateTime.UtcNow));
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);

        if (hoursPerWeek is null || hoursPerWeek <= 0)
        {
            await using var delete = new NpgsqlCommand(
                """
                DELETE FROM skill_bank.weekly_plan
                WHERE employee_id = $1 AND learning_path_id = $2 AND week_start = $3
                """,
                connection);
            delete.Parameters.AddWithValue(employeeId);
            delete.Parameters.AddWithValue(learningPathId);
            delete.Parameters.AddWithValue(weekStart);
            await delete.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            return null;
        }

        var hours = hoursPerWeek.Value;
        var expected = ComputeExpectedFinish(DateOnly.FromDateTime(DateTime.UtcNow), totalRemainingMinutes, hours);

        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.weekly_plan (
                learning_path_id, employee_id, hours_per_week, week_start, expected_finish_date)
            VALUES ($1, $2, $3, $4, $5)
            ON CONFLICT (learning_path_id, week_start) DO UPDATE
            SET hours_per_week = EXCLUDED.hours_per_week,
                expected_finish_date = EXCLUDED.expected_finish_date,
                updated_at = now()
            RETURNING id, learning_path_id, employee_id, hours_per_week, week_start,
                      planned_step_ids, expected_finish_date, updated_at
            """,
            connection);
        command.Parameters.AddWithValue(learningPathId);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(hours);
        command.Parameters.AddWithValue(weekStart);
        command.Parameters.AddWithValue(expected);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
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

    private static DateOnly ComputeExpectedFinish(DateOnly today, int remainingMinutes, decimal hoursPerWeek)
    {
        if (remainingMinutes <= 0)
            return today;
        var weeklyMinutes = (double)(hoursPerWeek * 60m);
        if (weeklyMinutes <= 0)
            return today;
        var days = (int)Math.Ceiling(remainingMinutes / weeklyMinutes * 7);
        return today.AddDays(Math.Max(days, 1));
    }

    private static DateOnly StartOfWeekUtc(DateOnly today)
    {
        var day = today.DayOfWeek switch
        {
            DayOfWeek.Sunday => 0,
            DayOfWeek.Monday => 1,
            DayOfWeek.Tuesday => 2,
            DayOfWeek.Wednesday => 3,
            DayOfWeek.Thursday => 4,
            DayOfWeek.Friday => 5,
            _ => 6,
        };
        return today.AddDays(-day);
    }
}