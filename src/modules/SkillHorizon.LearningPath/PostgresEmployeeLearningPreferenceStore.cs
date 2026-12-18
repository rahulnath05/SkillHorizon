using Npgsql;

namespace SkillHorizon.LearningPath;

public sealed class PostgresEmployeeLearningPreferenceStore(NpgsqlDataSource dataSource) : IEmployeeLearningPreferenceStore
{
    public async Task<EmployeeLearningPreferences> GetAsync(string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT lesson_reference_note_dismissed
            FROM skill_bank.employee_learning_preference
            WHERE employee_id = $1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return new EmployeeLearningPreferences(value is true);
    }

    public async Task SetLessonReferenceNoteDismissedAsync(
        string employeeId,
        bool dismissed,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.employee_learning_preference (employee_id, lesson_reference_note_dismissed, updated_at)
            VALUES ($1, $2, now())
            ON CONFLICT (employee_id) DO UPDATE
            SET lesson_reference_note_dismissed = EXCLUDED.lesson_reference_note_dismissed,
                updated_at = now()
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(dismissed);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}