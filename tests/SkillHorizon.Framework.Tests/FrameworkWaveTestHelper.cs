using Npgsql;

namespace SkillHorizon.Framework.Tests;

/// <summary>Clears cross-test pollution on the shared framework database before L&amp;D wave proofs run.</summary>
internal static class FrameworkWaveTestHelper
{
    private static readonly string[] WaveSubjects =
    [
        "person-single",
        "person-multi",
        "person-ld",
        "asha-rao",
        "dev-kapoor"
    ];

    internal static async Task PrepareAsync(FrameworkInfrastructure infrastructure, CancellationToken cancellationToken = default)
    {
        await using var connection = new NpgsqlConnection(infrastructure.DomainConnection);
        await connection.OpenAsync(cancellationToken);
        foreach (var subjectId in WaveSubjects)
        {
            await using var command = new NpgsqlCommand(
                "UPDATE workforce.person SET job_profile_id = NULL WHERE employee_id = $1",
                connection);
            command.Parameters.AddWithValue(subjectId);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var clear = new NpgsqlCommand(
            """
            DELETE FROM activation.sitting_authorization;
            DELETE FROM activation.admission;
            DELETE FROM activation.wave;
            """,
            connection))
        {
            await clear.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    /// <summary>ADR-016: three graded items per skill so the staircase can measure.</summary>
    internal static async Task AssignPersonToProfileAsync(
        FrameworkInfrastructure infrastructure,
        string employeeId,
        Guid profileId,
        string competencyCode,
        CancellationToken cancellationToken = default)
    {
        await using var connection = new NpgsqlConnection(infrastructure.DomainConnection);
        await connection.OpenAsync(cancellationToken);
        await using (var update = new NpgsqlCommand(
            "UPDATE workforce.person SET job_profile_id = $1 WHERE employee_id = $2",
            connection))
        {
            update.Parameters.AddWithValue(profileId);
            update.Parameters.AddWithValue(employeeId);
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var clear = new NpgsqlCommand(
            "DELETE FROM workforce.person_competency WHERE employee_id = $1",
            connection))
        {
            clear.Parameters.AddWithValue(employeeId);
            await clear.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var link = new NpgsqlCommand(
            """
            INSERT INTO workforce.person_competency (employee_id, competency_id)
            SELECT $1, competency.competency_id
            FROM taxonomy.competency AS competency
            WHERE competency.code = $2
            """,
            connection))
        {
            link.Parameters.AddWithValue(employeeId);
            link.Parameters.AddWithValue(competencyCode);
            await link.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    internal static async Task InsertGradedItems(
        FrameworkInfrastructure infrastructure,
        string skillCode,
        string prompt,
        string choiceLabel,
        int itemCount = 3,
        string rankTwoLabel = "Later")
    {
        await using var connection = new NpgsqlConnection(infrastructure.AssessmentConnection);
        await connection.OpenAsync();
        for (var difficulty = 1; difficulty <= itemCount; difficulty++)
        {
            var itemId = Guid.NewGuid();
            await using (var item = new NpgsqlCommand(
                "INSERT INTO assessment.item (item_id, skill_code, prompt, difficulty, kind) VALUES ($1, $2, $3, $4, 'graded')",
                connection))
            {
                item.Parameters.AddWithValue(itemId);
                item.Parameters.AddWithValue(skillCode);
                item.Parameters.AddWithValue(prompt);
                item.Parameters.AddWithValue(difficulty);
                await item.ExecuteNonQueryAsync();
            }

            await using var choice = new NpgsqlCommand(
                "INSERT INTO assessment.choice (item_id, rank, label) VALUES ($1, 1, $2), ($1, 2, $3)",
                connection);
            choice.Parameters.AddWithValue(itemId);
            choice.Parameters.AddWithValue(choiceLabel);
            choice.Parameters.AddWithValue(rankTwoLabel);
            await choice.ExecuteNonQueryAsync();
        }
    }
}