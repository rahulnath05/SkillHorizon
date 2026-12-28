using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SkillHorizon.Database;
using SkillHorizon.JobRoles;
using SkillHorizon.SkillAssessment;

namespace SkillHorizon.Framework.Tests;

[Collection(FrameworkCollection.Name)]
public sealed class RoleReadinessWindowPhase5Tests
{
    private readonly FrameworkInfrastructure _infrastructure;

    public RoleReadinessWindowPhase5Tests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task Ld_ninety_day_window_sets_due_at_and_manager_summary_marks_overdue_past_day_90()
    {
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        await roles.SeedAsync(CancellationToken.None);

        const string employeeId = "emp-rw90-" + nameof(RoleReadinessWindowPhase5Tests);
        const string managerId = "person-multi";

        Guid variantId;
        var originalWindowDays = 60;
        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using (var person = new NpgsqlCommand(
                """
                INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email, designation_code)
                VALUES ($1, 'LE-LOCAL', 'IN', $2, 'active', true, 'RW90 test', now(), $1 || '@local', 'associate')
                ON CONFLICT (employee_id) DO UPDATE SET manager_employee_id = EXCLUDED.manager_employee_id
                """,
                connection))
            {
                person.Parameters.AddWithValue(employeeId);
                person.Parameters.AddWithValue(managerId);
                await person.ExecuteNonQueryAsync();
            }

            await using (var grant = new NpgsqlCommand(
                "INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), $1, 'employee', now()) ON CONFLICT DO NOTHING",
                connection))
            {
                grant.Parameters.AddWithValue(employeeId);
                await grant.ExecuteNonQueryAsync();
            }

            await using (var teamMembership = new NpgsqlCommand(
                """
                INSERT INTO workforce.person_team_membership (membership_id, employee_id, manager_employee_id, from_date)
                VALUES (gen_random_uuid(), $1, $2, CURRENT_DATE - 30)
                ON CONFLICT DO NOTHING
                """,
                connection))
            {
                teamMembership.Parameters.AddWithValue(employeeId);
                teamMembership.Parameters.AddWithValue(managerId);
                await teamMembership.ExecuteNonQueryAsync();
            }

            await using (var comp = new NpgsqlCommand(
                "INSERT INTO workforce.person_competency (employee_id, competency_id) SELECT $1, competency_id FROM taxonomy.competency WHERE code = 'data-analytics' ON CONFLICT DO NOTHING",
                connection))
            {
                comp.Parameters.AddWithValue(employeeId);
                await comp.ExecuteNonQueryAsync();
            }

            await using (var profile = new NpgsqlCommand(
                """
                INSERT INTO job_roles.skill_profile (employee_id, status, completed_at)
                VALUES ($1, 'done', now())
                ON CONFLICT (employee_id) DO UPDATE SET status = 'done', completed_at = now()
                """,
                connection))
            {
                profile.Parameters.AddWithValue(employeeId);
                await profile.ExecuteNonQueryAsync();
            }

            await using (var pick = new NpgsqlCommand(
                """
                SELECT v.variant_id, v.readiness_window_days FROM job_roles.role_family rf
                JOIN job_roles.role_variant v ON v.role_family_id = rf.role_family_id
                WHERE rf.code = 'RF-DE' LIMIT 1
                """,
                connection))
            {
                await using var reader = await pick.ExecuteReaderAsync();
                Assert.True(await reader.ReadAsync());
                variantId = reader.GetGuid(0);
                originalWindowDays = reader.GetInt32(1);
            }

            await using (var activate = new NpgsqlCommand(
                """
                UPDATE job_roles.role_variant
                SET status = 'Active', approved_by = 'person-ld', approved_at = now(), activated_at = now(), effective_from = CURRENT_DATE
                WHERE variant_id = $1
                """,
                connection))
            {
                activate.Parameters.AddWithValue(variantId);
                await activate.ExecuteNonQueryAsync();
            }
        }

        try
        {
            using var ldClient = _infrastructure.Api.CreateClient();
            var ldToken = await _infrastructure.IssueTokenAsync("person-ld", "LE-LOCAL");
            using var patch = new HttpRequestMessage(HttpMethod.Patch, $"/catalogue/variants/{variantId}/readiness-window");
            patch.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ldToken);
            patch.Headers.Add("X-Active-Workspace", "learning_and_development");
            patch.Content = JsonContent.Create(new { readinessWindowDays = 90 });
            var patchResponse = await ldClient.SendAsync(patch);
            Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);
            var patchBody = JsonSerializer.Deserialize<JsonElement>(await patchResponse.Content.ReadAsStringAsync());
            Assert.Equal(90, patchBody.GetProperty("readinessWindowDays").GetInt32());

            await EnsureApprovedAssignmentAsync(employeeId, variantId);

            DateTimeOffset assignedAt;
            DateTimeOffset dueAt;
            await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
            {
                await connection.OpenAsync();
                await using var read = new NpgsqlCommand(
                    """
                    SELECT assigned_at, due_at FROM job_roles.employee_role_assignment
                    WHERE employee_id = $1 AND assignment_type = 'primary' AND effective_to IS NULL
                    """,
                    connection);
                read.Parameters.AddWithValue(employeeId);
                await using var reader = await read.ExecuteReaderAsync();
                Assert.True(await reader.ReadAsync());
                assignedAt = reader.GetFieldValue<DateTimeOffset>(0);
                dueAt = reader.GetFieldValue<DateTimeOffset>(1);
            }

            Assert.Equal(assignedAt.AddDays(90), dueAt);

            var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
            await progress.SyncFromCurrentRoleAsync(employeeId, DateOnly.FromDateTime(DateTime.UtcNow), "primary", CancellationToken.None);

            var overdueAssignedAt = DateTimeOffset.UtcNow.AddDays(-91);
            await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
            {
                await connection.OpenAsync();
                await using var shift = new NpgsqlCommand(
                    """
                    UPDATE job_roles.employee_role_assignment
                    SET assigned_at = $2, due_at = $2 + interval '90 days'
                    WHERE employee_id = $1 AND assignment_type = 'primary' AND effective_to IS NULL
                    """,
                    connection);
                shift.Parameters.AddWithValue(employeeId);
                shift.Parameters.AddWithValue(overdueAssignedAt);
                await shift.ExecuteNonQueryAsync();
            }

            using var mgrClient = _infrastructure.Api.CreateClient();
            var mgrToken = await _infrastructure.IssueTokenAsync(managerId, "LE-LOCAL");
            using var teamReq = new HttpRequestMessage(HttpMethod.Get, "/manager/team?mapped=true");
            teamReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", mgrToken);
            teamReq.Headers.Add("X-Active-Workspace", "people_manager");
            var teamResponse = await mgrClient.SendAsync(teamReq);
            Assert.Equal(HttpStatusCode.OK, teamResponse.StatusCode);
            var team = JsonSerializer.Deserialize<JsonElement>(await teamResponse.Content.ReadAsStringAsync());
            var row = team.EnumerateArray().FirstOrDefault(e => e.GetProperty("employeeId").GetString() == employeeId);
            Assert.NotEqual(default, row);
            var readiness = row.GetProperty("roleReadiness");
            Assert.Equal(90, readiness.GetProperty("windowDays").GetInt32());
            Assert.Equal(91, readiness.GetProperty("dayCount").GetInt32());
            Assert.True(readiness.GetProperty("isOverdue").GetBoolean());
        }
        finally
        {
            await CleanupPhase5ProofAsync(employeeId, variantId, originalWindowDays);
        }
    }

    private async Task CleanupPhase5ProofAsync(string employeeId, Guid variantId, int restoreWindowDays)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using (var progress = new NpgsqlCommand(
            """
            DELETE FROM job_roles.role_assignment_skill_progress
            WHERE assignment_id IN (SELECT assignment_id FROM job_roles.employee_role_assignment WHERE employee_id = $1)
            """,
            connection))
        {
            progress.Parameters.AddWithValue(employeeId);
            await progress.ExecuteNonQueryAsync();
        }

        await using (var assignments = new NpgsqlCommand(
            "DELETE FROM job_roles.employee_role_assignment WHERE employee_id = $1",
            connection))
        {
            assignments.Parameters.AddWithValue(employeeId);
            await assignments.ExecuteNonQueryAsync();
        }

        await using (var skills = new NpgsqlCommand(
            "DELETE FROM job_roles.employee_skill WHERE employee_id = $1",
            connection))
        {
            skills.Parameters.AddWithValue(employeeId);
            await skills.ExecuteNonQueryAsync();
        }

        await using (var profile = new NpgsqlCommand(
            "DELETE FROM job_roles.skill_profile WHERE employee_id = $1",
            connection))
        {
            profile.Parameters.AddWithValue(employeeId);
            await profile.ExecuteNonQueryAsync();
        }

        await using (var membership = new NpgsqlCommand(
            "DELETE FROM workforce.person_team_membership WHERE employee_id = $1",
            connection))
        {
            membership.Parameters.AddWithValue(employeeId);
            await membership.ExecuteNonQueryAsync();
        }

        await using (var competency = new NpgsqlCommand(
            "DELETE FROM workforce.person_competency WHERE employee_id = $1",
            connection))
        {
            competency.Parameters.AddWithValue(employeeId);
            await competency.ExecuteNonQueryAsync();
        }

        await using (var grant = new NpgsqlCommand(
            "DELETE FROM access.workspace_grant WHERE subject_id = $1 AND workspace = 'employee'",
            connection))
        {
            grant.Parameters.AddWithValue(employeeId);
            await grant.ExecuteNonQueryAsync();
        }

        await using (var person = new NpgsqlCommand(
            "DELETE FROM workforce.person WHERE employee_id = $1",
            connection))
        {
            person.Parameters.AddWithValue(employeeId);
            await person.ExecuteNonQueryAsync();
        }

        await using (var window = new NpgsqlCommand(
            "UPDATE job_roles.role_variant SET readiness_window_days = $2 WHERE variant_id = $1",
            connection))
        {
            window.Parameters.AddWithValue(variantId);
            window.Parameters.AddWithValue(RoleReadinessWindow.NormalizeOrDefault(restoreWindowDays));
            await window.ExecuteNonQueryAsync();
        }
    }

    private async Task EnsureApprovedAssignmentAsync(string employeeId, Guid variantId)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        Guid levelId;
        Guid? trackId;
        await using (var pick = new NpgsqlCommand(
            """
            SELECT lv.role_level_id,
                   (SELECT tr.role_track_id FROM job_roles.variant_track vt
                    JOIN job_roles.role_track tr ON tr.role_track_id = vt.track_id
                    WHERE vt.variant_id = $1 AND vt.is_enabled ORDER BY tr.sort_order LIMIT 1)
            FROM job_roles.role_level lv
            JOIN job_roles.role_variant v ON v.role_family_id = lv.role_family_id
            WHERE v.variant_id = $1 AND lv.level_code = 'Mid'
            LIMIT 1
            """,
            connection))
        {
            pick.Parameters.AddWithValue(variantId);
            await using var reader = await pick.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            levelId = reader.GetGuid(0);
            trackId = reader.IsDBNull(1) ? null : reader.GetGuid(1);
        }

        await using (var clear = new NpgsqlCommand(
            "DELETE FROM job_roles.employee_role_assignment WHERE employee_id = $1 AND assignment_type = 'primary'",
            connection))
        {
            clear.Parameters.AddWithValue(employeeId);
            await clear.ExecuteNonQueryAsync();
        }

        await using (var insert = new NpgsqlCommand(
            """
            INSERT INTO job_roles.employee_role_assignment (
                assignment_id, employee_id, variant_id, role_level_id, track_id,
                assignment_type, effective_from, assigned_by, is_provisional, decision_status)
            VALUES (gen_random_uuid(), $1, $2, $3, $4, 'primary', CURRENT_DATE, 'phase5-proof', false, 'approved')
            """,
            connection))
        {
            insert.Parameters.AddWithValue(employeeId);
            insert.Parameters.AddWithValue(variantId);
            insert.Parameters.AddWithValue(levelId);
            insert.Parameters.AddWithValue(trackId is Guid t ? t : DBNull.Value);
            await insert.ExecuteNonQueryAsync();
        }
    }
}