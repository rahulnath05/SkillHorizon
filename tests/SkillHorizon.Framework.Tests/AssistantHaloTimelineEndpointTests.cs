extern alias LearningHost;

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
public sealed class AssistantHaloTimelineEndpointTests
{
    private readonly FrameworkInfrastructure _infrastructure;

    public AssistantHaloTimelineEndpointTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task Conversation_includes_timeline_strip_and_no_competency_leak_for_assigned_employee()
    {
        const string employeeId = "person-single";
        await PreparePersonSingleAssignmentAsync();
        using var client = _infrastructure.Learning.CreateClient();
        var token = await _infrastructure.IssueTokenAsync(employeeId, "LE-LOCAL");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/assistant/conversation");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-Active-Workspace", "employee");
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var raw = await response.Content.ReadAsStringAsync();
        LearningHost::SkillHorizon.Learning.Assistant.RoleReadinessAssistant.AssertNoCompetencyLeak(raw);
        var body = JsonSerializer.Deserialize<JsonElement>(raw);
        Assert.True(body.GetProperty("timeline").GetProperty("hasActiveRole").GetBoolean());
        Assert.Equal(60, body.GetProperty("timeline").GetProperty("windowDays").GetInt32());
        Assert.True(body.GetProperty("chips").GetArrayLength() >= 2);
    }

    [Fact]
    public async Task Unassigned_employee_has_null_timeline_strip_and_role_chips()
    {
        var employee = "emp-halo-none-" + Guid.NewGuid().ToString("N")[..6];
        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var person = new NpgsqlCommand(
                """
                INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, employment_status, personal_learning_assigned, display_name, projected_at, email, designation_code)
                VALUES ($1, 'LE-LOCAL', 'IN', 'active', true, 'Halo none', now(), $1 || '@local', 'associate')
                """,
                connection);
            person.Parameters.AddWithValue(employee);
            await person.ExecuteNonQueryAsync();
            await using var grant = new NpgsqlCommand(
                "INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), $1, 'employee', now())",
                connection);
            grant.Parameters.AddWithValue(employee);
            await grant.ExecuteNonQueryAsync();
        }

        using var client = _infrastructure.Learning.CreateClient();
        var token = await _infrastructure.IssueTokenAsync(employee, "LE-LOCAL");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/assistant/conversation");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-Active-Workspace", "employee");
        var body = JsonSerializer.Deserialize<JsonElement>(await (await client.SendAsync(request)).Content.ReadAsStringAsync());
        Assert.False(body.GetProperty("timeline").GetProperty("hasActiveRole").GetBoolean());
        Assert.Contains(body.GetProperty("chips").EnumerateArray(), c => c.GetProperty("target").GetString() == "/workspace/role");
    }

    [Fact]
    public async Task Overdue_timeline_offers_close_remaining_chip()
    {
        const string employeeId = "person-single";
        await PreparePersonSingleAssignmentAsync();
        await using (var connection = new NpgsqlConnection(_infrastructure.DomainConnection))
        {
            await connection.OpenAsync();
            await using var shift = new NpgsqlCommand(
                """
                UPDATE job_roles.employee_role_assignment
                SET assigned_at = now() - interval '62 days', due_at = now() - interval '2 days'
                WHERE employee_id = $1 AND effective_to IS NULL AND assignment_type = 'primary'
                """,
                connection);
            shift.Parameters.AddWithValue(employeeId);
            await shift.ExecuteNonQueryAsync();
        }

        using var client = _infrastructure.Learning.CreateClient();
        var token = await _infrastructure.IssueTokenAsync(employeeId, "LE-LOCAL");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/assistant/conversation");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-Active-Workspace", "employee");
        var body = JsonSerializer.Deserialize<JsonElement>(await (await client.SendAsync(request)).Content.ReadAsStringAsync());
        Assert.True(body.GetProperty("timeline").GetProperty("isOverdue").GetBoolean());
        Assert.Contains(body.GetProperty("chips").EnumerateArray(), c => c.GetProperty("id").GetString() == "timeline-close-remaining");
    }

    [Fact]
    public async Task Ask_timeline_stand_returns_snapshot_card()
    {
        const string employeeId = "person-single";
        await PreparePersonSingleAssignmentAsync();
        using var client = _infrastructure.Learning.CreateClient();
        var token = await _infrastructure.IssueTokenAsync(employeeId, "LE-LOCAL");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/assistant/messages");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-Active-Workspace", "employee");
        request.Content = JsonContent.Create(new { chipId = "timeline-stand" });
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        var messages = body.GetProperty("messages");
        var answer = messages.EnumerateArray().Last(e => e.GetProperty("sender").GetString() == "assistant");
        Assert.Equal("timeline_snapshot", answer.GetProperty("card").GetProperty("kind").GetString());
    }

    private async Task PreparePersonSingleAssignmentAsync()
    {
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        await roles.SeedAsync(CancellationToken.None);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var assignedAt = DateTimeOffset.UtcNow.AddDays(-10);
        var effective = DateOnly.FromDateTime(assignedAt.UtcDateTime);
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using (var clear = new NpgsqlCommand(
            "DELETE FROM job_roles.employee_role_assignment WHERE employee_id = 'person-single'",
            connection))
        {
            await clear.ExecuteNonQueryAsync();
        }

        Guid variantId;
        Guid levelId;
        Guid? trackId;
        Guid? versionId;
        await using (var pick = new NpgsqlCommand(
            """
            SELECT v.variant_id, lv.role_level_id,
                   (SELECT tr.role_track_id FROM job_roles.variant_track vt
                    JOIN job_roles.role_track tr ON tr.role_track_id = vt.track_id
                    WHERE vt.variant_id = v.variant_id AND vt.is_enabled
                    ORDER BY tr.sort_order LIMIT 1),
                   COALESCE(v.active_version_id,
                    (SELECT vv.variant_version_id FROM job_roles.variant_version vv
                     WHERE vv.variant_id = v.variant_id ORDER BY vv.version_number DESC LIMIT 1))
            FROM job_roles.role_family rf
            JOIN job_roles.role_variant v ON v.role_family_id = rf.role_family_id
            JOIN job_roles.role_level lv ON lv.role_family_id = rf.role_family_id
            WHERE rf.code = 'RF-DE' AND lv.level_code = 'Mid'
            ORDER BY (v.status = 'Active') DESC, v.created_at
            LIMIT 1
            """,
            connection))
        {
            await using var reader = await pick.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            variantId = reader.GetGuid(0);
            levelId = reader.GetGuid(1);
            trackId = reader.IsDBNull(2) ? null : reader.GetGuid(2);
            versionId = reader.IsDBNull(3) ? null : reader.GetGuid(3);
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

        await using (var insert = new NpgsqlCommand(
            """
            INSERT INTO job_roles.employee_role_assignment (
                assignment_id, employee_id, variant_id, role_level_id, track_id,
                assignment_type, effective_from, assigned_by, is_provisional, seen_version_id,
                decision_status, decided_at, assigned_at, due_at)
            VALUES (gen_random_uuid(), 'person-single', $1, $2, $3, 'primary', $4, 'halo-proof', false, $5,
                    'approved', now(), $6, $6 + interval '60 days')
            """,
            connection))
        {
            insert.Parameters.AddWithValue(variantId);
            insert.Parameters.AddWithValue(levelId);
            insert.Parameters.AddWithValue(trackId is Guid t ? t : DBNull.Value);
            insert.Parameters.AddWithValue(effective);
            insert.Parameters.AddWithValue(versionId is Guid activeVersion ? activeVersion : DBNull.Value);
            insert.Parameters.AddWithValue(assignedAt);
            await insert.ExecuteNonQueryAsync();
        }

        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        await progress.SyncFromCurrentRoleAsync("person-single", today, "primary", CancellationToken.None);
    }
}