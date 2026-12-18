using Npgsql;
using SkillHorizon.JobRoles;

namespace SkillHorizon.SkillAssessment;

public sealed class PostgresEmployeeRolePage(
    NpgsqlDataSource dataSource,
    IRoleMappingFlow mappingFlow,
    IJobRoles jobRoles,
    IEmployeeMySkills employeeMySkills) : IEmployeeRolePage
{
    public async Task<EmployeeRolePageView> LoadAsync(string employeeId, DateOnly asOf, CancellationToken cancellationToken)
    {
        var pending = await mappingFlow.PendingAssignmentForEmployeeAsync(employeeId, cancellationToken).ConfigureAwait(false);
        if (pending is not null)
        {
            var assignment = await LoadAssignmentContextAsync(employeeId, "pending_employee", cancellationToken).ConfigureAwait(false);
            var (header, sections) = assignment is null
                ? (null, (IReadOnlyList<EmployeeRoleSkillSection>)[])
                : await BuildRoleContentAsync(assignment, benchmarkOnly: true, employeeId, asOf, cancellationToken).ConfigureAwait(false);
            return new EmployeeRolePageView(
                "pending",
                pending,
                new EmployeeRoleBanner(
                    "Waiting for your approval",
                    $"{pending.ManagerDisplayName} assigned this role on {FormatDate(pending.ProposedAt)}."),
                header,
                0,
                0,
                false,
                sections);
        }

        var approved = await LoadAssignmentContextAsync(employeeId, "approved", cancellationToken).ConfigureAwait(false);
        if (approved is null)
            return new EmployeeRolePageView("none", null, null, null, 0, 0, false, []);

        var mySkills = await employeeMySkills.LoadAsync(employeeId, asOf, "primary", cancellationToken).ConfigureAwait(false);
        var pursuing = !mySkills.BenchmarkAchieved;
        var banner = pursuing
            ? new EmployeeRoleBanner(
                "You are currently pursuing this role.",
                $"{mySkills.CoreAtTarget} of {mySkills.CoreAssessable} skills meet the benchmark.")
            : new EmployeeRoleBanner(
                "You are active in this role.",
                $"{mySkills.CoreAtTarget} of {mySkills.CoreAssessable} skills meet the benchmark.");

        var (roleHeader, roleSections) = await BuildRoleContentAsync(approved, benchmarkOnly: false, employeeId, asOf, cancellationToken)
            .ConfigureAwait(false);
        return new EmployeeRolePageView(
            pursuing ? "pursuing" : "active",
            null,
            banner,
            roleHeader,
            mySkills.CoreAtTarget,
            mySkills.CoreAssessable,
            mySkills.BenchmarkAchieved,
            roleSections);
    }

    private async Task<(EmployeeRoleHeader? Header, IReadOnlyList<EmployeeRoleSkillSection> Sections)> BuildRoleContentAsync(
        AssignmentContext assignment,
        bool benchmarkOnly,
        string employeeId,
        DateOnly asOf,
        CancellationToken cancellationToken)
    {
        var detail = await jobRoles.GetAsync(assignment.FamilyId, cancellationToken).ConfigureAwait(false);
        var variant = detail.Variants.Single(item => item.Id == assignment.VariantId);
        var resolved = RoleSkillResolution.ResolveTargets(
            assignment.LevelCode,
            assignment.TrackName,
            assignment.SecondaryTrackName,
            detail,
            variant);

        IReadOnlyDictionary<string, EmployeeMySkillRow> progress = new Dictionary<string, EmployeeMySkillRow>(StringComparer.Ordinal);
        if (!benchmarkOnly)
        {
            var view = await employeeMySkills.LoadAsync(employeeId, asOf, "primary", cancellationToken).ConfigureAwait(false);
            progress = view.RoleSkills.ToDictionary(row => row.SkillCode, StringComparer.Ordinal);
        }

        EmployeeRoleSkillRow MapRow(ResolvedRoleSkillTarget target)
        {
            progress.TryGetValue(target.SkillCode, out var row);
            return new EmployeeRoleSkillRow(
                target.SkillCode,
                target.Name,
                target.TargetLevel,
                benchmarkOnly ? null : row?.VerifiedLevel,
                benchmarkOnly ? null : row?.Status,
                target.IsCore);
        }

        var primary = resolved
            .Where(row => row.IsCore && row.ChoiceGroupLabel is null && !row.IsSecondaryTrack)
            .Select(MapRow)
            .ToList();
        var pickGroups = resolved.Where(row => row.ChoiceGroupLabel is not null).GroupBy(row => row.ChoiceGroupLabel!, StringComparer.Ordinal);
        var secondary = resolved
            .Where(row => row.ChoiceGroupLabel is null && (!row.IsCore || row.IsSecondaryTrack))
            .Select(MapRow)
            .ToList();

        var sections = new List<EmployeeRoleSkillSection> { new("Primary skills", null, primary) };
        foreach (var group in pickGroups)
            sections.Add(new(group.Key, null, group.Select(MapRow).ToList()));
        if (secondary.Count > 0)
            sections.Add(new("Secondary skills", null, secondary));

        var chips = new List<EmployeeRoleChip>();
        if (detail.Tracks.Count > 0 && !string.IsNullOrWhiteSpace(assignment.TrackName))
            chips.Add(new EmployeeRoleChip("Track", assignment.TrackName));

        var header = new EmployeeRoleHeader(
            detail.Name,
            assignment.LevelCode,
            assignment.TrackName,
            detail.Summary,
            chips,
            detail.Tracks.Count > 0);
        return (header, sections);
    }

    private async Task<AssignmentContext?> LoadAssignmentContextAsync(
        string employeeId,
        string decisionStatus,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT v.role_family_id, a.variant_id, lv.level_code, tr.name, sec.name
            FROM job_roles.employee_role_assignment a
            JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
            JOIN job_roles.role_level lv ON lv.role_level_id = a.role_level_id
            LEFT JOIN job_roles.role_track tr ON tr.role_track_id = a.track_id
            LEFT JOIN job_roles.role_track sec ON sec.role_track_id = a.secondary_track_id
            WHERE a.employee_id = $1 AND a.assignment_type = 'primary'
              AND a.decision_status = $2 AND a.effective_to IS NULL
            ORDER BY a.effective_from DESC
            LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(decisionStatus);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new AssignmentContext(
            reader.GetGuid(0),
            reader.GetGuid(1),
            reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetString(3),
            reader.IsDBNull(4) ? null : reader.GetString(4));
    }

    private static string FormatDate(DateTimeOffset at) => at.ToString("d MMM yyyy");

    private sealed record AssignmentContext(
        Guid FamilyId,
        Guid VariantId,
        string LevelCode,
        string? TrackName,
        string? SecondaryTrackName);
}