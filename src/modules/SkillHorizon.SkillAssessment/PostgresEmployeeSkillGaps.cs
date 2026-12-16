using Npgsql;

namespace SkillHorizon.SkillAssessment;

public interface IEmployeeSkillGaps
{
    Task<EmployeeGapsResult> ListForEmployeeAsync(
        string employeeId,
        CancellationToken cancellationToken);
}

public sealed record EmployeeGapsResult(bool BenchmarkAchieved, IReadOnlyList<EmployeeSkillGap> Gaps);

public sealed record EmployeeSkillGap(
    string SkillCode,
    string Name,
    int TargetLevel,
    int VerifiedLevel,
    int Gap,
    bool IsCore,
    string? ChoiceGroupLabel,
    string Status);

public sealed class PostgresEmployeeSkillGaps(NpgsqlDataSource dataSource) : IEmployeeSkillGaps
{
    public async Task<EmployeeGapsResult> ListForEmployeeAsync(string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT p.skill_id, s.display_name, p.target_level, p.verified_level, p.gap,
                   p.is_core, p.choice_group_label, p.status
            FROM skill_bank.employee_skill_progress p
            JOIN skill_language.skill s ON s.public_code = p.skill_id
            WHERE p.employee_id = $1
            ORDER BY p.skill_id
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        var inputs = new List<SkillGapInput>();
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var code = reader.GetString(0);
            names[code] = reader.GetString(1);
            inputs.Add(new SkillGapInput(
                code,
                reader.GetInt16(2),
                reader.GetInt16(3),
                reader.GetBoolean(5),
                reader.IsDBNull(6) ? null : reader.GetString(6),
                reader.GetString(7)));
        }

        var gapInputs = EmployeeSkillGapRules.ListGaps(inputs);
        var gaps = gapInputs
            .Select(row => new EmployeeSkillGap(
                row.SkillCode,
                names[row.SkillCode],
                row.TargetLevel,
                row.VerifiedLevel,
                Math.Max(0, row.TargetLevel - row.VerifiedLevel),
                row.IsCore,
                row.ChoiceGroupLabel,
                row.Status))
            .ToList();

        return new EmployeeGapsResult(EmployeeSkillGapRules.BenchmarkAchieved(inputs), gaps);
    }
}