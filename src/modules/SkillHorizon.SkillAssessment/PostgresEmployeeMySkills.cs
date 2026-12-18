using Npgsql;

namespace SkillHorizon.SkillAssessment;

public interface IEmployeeMySkills
{
    Task<EmployeeMySkillsView> LoadAsync(
        string employeeId,
        DateOnly asOf,
        string assignmentType,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<EmployeeSkillSittingHistory>> LoadHistoryAsync(
        string employeeId,
        string skillCode,
        CancellationToken cancellationToken);
}

public sealed record EmployeeMySkillsView(
    string DisplayName,
    string? RoleTitle,
    bool BenchmarkAchieved,
    int CoreAtTarget,
    int CoreAssessable,
    IReadOnlyList<EmployeeMySkillRow> RoleSkills,
    IReadOnlyList<EmployeeMySkillRow> AddedSkills);

public sealed record EmployeeMySkillRow(
    string SkillCode,
    string Name,
    bool IsCore,
    int TargetLevel,
    int? VerifiedLevel,
    string Status,
    DateTimeOffset? CooldownUntil,
    DateTimeOffset? LastAssessedAt);

public sealed record EmployeeSkillSittingHistory(
    DateOnly Date,
    int Level,
    bool Passed);

public sealed class PostgresEmployeeMySkills(
    NpgsqlDataSource dataSource,
    IEmployeeSkillProgress progress,
    IRoleSkillTargets roleSkillTargets) : IEmployeeMySkills
{
    public async Task<EmployeeMySkillsView> LoadAsync(
        string employeeId,
        DateOnly asOf,
        string assignmentType,
        CancellationToken cancellationToken)
    {
        var displayName = await LoadDisplayNameAsync(employeeId, cancellationToken).ConfigureAwait(false);
        HashSet<string> roleCodes;
        string? roleTitle = null;

        try
        {
            await progress.SyncFromCurrentRoleAsync(employeeId, asOf, assignmentType, cancellationToken)
                .ConfigureAwait(false);
            var assignment = await roleSkillTargets.ListForEmployeeAsync(employeeId, asOf, assignmentType, cancellationToken)
                .ConfigureAwait(false);
            roleCodes = assignment.Skills.Select(skill => skill.SkillCode).ToHashSet(StringComparer.Ordinal);
            roleTitle = $"{assignment.RoleName} ({assignment.LevelCode})";
        }
        catch (SkillAssessmentException error) when (error.Status == 404)
        {
            roleCodes = [];
        }

        var rows = await LoadProgressRowsAsync(employeeId, cancellationToken).ConfigureAwait(false);
        var inputs = rows
            .Select(row => new SkillGapInput(
                row.SkillCode,
                row.TargetLevel,
                row.VerifiedLevel,
                row.IsCore,
                row.ChoiceGroupLabel,
                row.Status))
            .ToList();

        var coreAssessable = inputs
            .Where(row => row.IsCore && !string.Equals(row.Status, ProgressStatus.NotAssessable, StringComparison.Ordinal))
            .ToList();
        var coreAtTarget = coreAssessable.Count(row =>
            string.Equals(row.Status, ProgressStatus.AtTarget, StringComparison.Ordinal));

        var roleSkills = rows
            .Where(row => roleCodes.Contains(row.SkillCode))
            .Select(ToApiRow)
            .OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var addedSkills = rows
            .Where(row => !roleCodes.Contains(row.SkillCode))
            .Select(ToApiRow)
            .OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new EmployeeMySkillsView(
            displayName,
            roleTitle,
            EmployeeSkillGapRules.BenchmarkAchieved(inputs),
            coreAtTarget,
            coreAssessable.Count,
            roleSkills,
            addedSkills);
    }

    public async Task<IReadOnlyList<EmployeeSkillSittingHistory>> LoadHistoryAsync(
        string employeeId,
        string skillCode,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT COALESCE(s.ended_at, s.started_at) AS finished_at,
                   s.verified_level,
                   COALESCE(p.target_level, 1) AS target_level
            FROM skill_bank.assessment_session s
            LEFT JOIN skill_bank.employee_skill_progress p
              ON p.employee_id = s.employee_id AND p.skill_id = s.skill_id
            WHERE s.employee_id = $1 AND s.skill_id = $2
              AND s.status = 'completed' AND s.verified_level IS NOT NULL
            ORDER BY finished_at DESC
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(skillCode);
        var list = new List<EmployeeSkillSittingHistory>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var when = reader.GetFieldValue<DateTimeOffset>(0);
            var level = reader.GetInt16(1);
            var target = reader.GetInt16(2);
            list.Add(new EmployeeSkillSittingHistory(
                DateOnly.FromDateTime(when.UtcDateTime),
                level,
                level >= target));
        }

        return list;
    }

    private static EmployeeMySkillRow ToApiRow(ProgressLoadRow row)
    {
        int? verified = string.Equals(row.Status, ProgressStatus.NotTested, StringComparison.Ordinal)
                        && row.VerifiedLevel == 0
            ? null
            : row.VerifiedLevel;
        return new EmployeeMySkillRow(
            row.SkillCode,
            row.Name,
            row.IsCore,
            row.TargetLevel,
            verified,
            row.Status,
            row.CooldownUntil,
            row.LastAssessedAt);
    }

    private async Task<string> LoadDisplayNameAsync(string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            "SELECT display_name FROM workforce.person WHERE employee_id = $1",
            connection);
        command.Parameters.AddWithValue(employeeId);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value as string ?? employeeId;
    }

    private async Task<List<ProgressLoadRow>> LoadProgressRowsAsync(
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT p.skill_id, s.display_name, p.target_level, p.verified_level, p.is_core,
                   p.choice_group_label, p.status, p.cooldown_until, p.last_assessed_at
            FROM skill_bank.employee_skill_progress p
            JOIN skill_language.skill s ON s.public_code = p.skill_id
            WHERE p.employee_id = $1
            ORDER BY s.display_name
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        var list = new List<ProgressLoadRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            list.Add(new ProgressLoadRow(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetInt16(2),
                reader.GetInt16(3),
                reader.GetBoolean(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.GetString(6),
                reader.IsDBNull(7) ? null : reader.GetFieldValue<DateTimeOffset>(7),
                reader.IsDBNull(8) ? null : reader.GetFieldValue<DateTimeOffset>(8)));
        }

        return list;
    }

    private sealed record ProgressLoadRow(
        string SkillCode,
        string Name,
        int TargetLevel,
        int VerifiedLevel,
        bool IsCore,
        string? ChoiceGroupLabel,
        string Status,
        DateTimeOffset? CooldownUntil,
        DateTimeOffset? LastAssessedAt);
}