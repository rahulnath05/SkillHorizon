using Npgsql;
using SkillHorizon.JobRoles;

namespace SkillHorizon.SkillAssessment;

public sealed class PostgresRoleSkillTargets(NpgsqlDataSource dataSource, IJobRoles jobRoles) : IRoleSkillTargets
{
    public async Task<EmployeeRoleSkillTargets> ListForEmployeeAsync(
        string employeeId,
        DateOnly asOf,
        string assignmentType,
        CancellationToken cancellationToken)
    {
        var normalizedType = string.Equals(assignmentType, "growth", StringComparison.OrdinalIgnoreCase) ? "growth" : "primary";
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT a.assignment_id, a.variant_id, a.role_level_id, a.track_id, a.secondary_track_id,
                   v.role_family_id, f.name, c.display_name, lv.level_code, tr.name, sec.name
            FROM job_roles.employee_role_assignment a
            JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            JOIN skill_language.competency c ON c.competency_id = v.competency_id
            JOIN job_roles.role_level lv ON lv.role_level_id = a.role_level_id
            LEFT JOIN job_roles.role_track tr ON tr.role_track_id = a.track_id
            LEFT JOIN job_roles.role_track sec ON sec.role_track_id = a.secondary_track_id
            WHERE a.employee_id = $1 AND a.assignment_type = $2
              AND a.workflow_status = 'approved'
              AND a.effective_from <= $3 AND (a.effective_to IS NULL OR a.effective_to > $3)
            ORDER BY a.effective_from DESC
            LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(normalizedType);
        command.Parameters.AddWithValue(asOf);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new SkillAssessmentException(404, "no_assignment", "No job role is assigned for that date.");
        var assignmentId = reader.GetGuid(0);
        var variantId = reader.GetGuid(1);
        var familyId = reader.GetGuid(5);
        var roleName = reader.GetString(6);
        var competency = reader.GetString(7);
        var levelCode = reader.GetString(8);
        var primaryTrack = reader.IsDBNull(9) ? null : reader.GetString(9);
        var secondaryTrack = reader.IsDBNull(10) ? null : reader.GetString(10);
        await reader.DisposeAsync().ConfigureAwait(false);

        var detail = await jobRoles.GetAsync(familyId, cancellationToken).ConfigureAwait(false);
        var variant = detail.Variants.Single(item => item.Id == variantId);
        var resolved = RoleSkillResolution.ResolveTargets(levelCode, primaryTrack, secondaryTrack, detail, variant);
        var skills = resolved
            .Select(row => new RoleSkillTarget(
                row.SkillCode,
                row.Name,
                row.TargetLevel,
                row.IsCore,
                row.ChoiceGroupLabel,
                row.IsSecondaryTrack))
            .ToList();

        return new EmployeeRoleSkillTargets(
            assignmentId,
            employeeId,
            roleName,
            competency,
            levelCode,
            primaryTrack,
            secondaryTrack,
            skills);
    }
}

public sealed class SkillAssessmentException : Exception
{
    public SkillAssessmentException(int status, string code, string message, DateTimeOffset? cooldownUntil = null)
        : base(message)
    {
        Status = status;
        Code = code;
        CooldownUntil = cooldownUntil;
    }

    public int Status { get; }

    public string Code { get; }

    public DateTimeOffset? CooldownUntil { get; }
}