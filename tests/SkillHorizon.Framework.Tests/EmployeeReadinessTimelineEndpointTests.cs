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
public sealed class EmployeeReadinessTimelineEndpointTests
{
    private readonly FrameworkInfrastructure _infrastructure;

    public EmployeeReadinessTimelineEndpointTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task Home_timeline_unassigned_employee_returns_empty_state()
    {
        var employee = "emp-tl-none-" + Guid.NewGuid().ToString("N")[..8];
        await SeedEmployeeAsync(employee);
        using var api = _infrastructure.Api.CreateClient();
        var response = await Send(api, HttpMethod.Get, "/employee/home-timeline", employee);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        Assert.False(body.GetProperty("hasActiveRole").GetBoolean());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("timeline").ValueKind);
        AssertNoCompetencyLeak(body);
    }

    [Fact]
    public async Task Learning_path_list_unassigned_employee_returns_empty_state()
    {
        var employee = "emp-tl-lp-" + Guid.NewGuid().ToString("N")[..8];
        await SeedEmployeeAsync(employee);
        using var api = _infrastructure.Api.CreateClient();
        var response = await Send(api, HttpMethod.Get, "/employee/learning-path", employee);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        Assert.False(body.GetProperty("hasActiveRole").GetBoolean());
        AssertNoCompetencyLeak(body);
    }

    [Fact]
    public async Task Home_timeline_on_pace_active_role_without_competency_fields()
    {
        const string employeeId = "person-single";
        await PreparePersonSingleAssignmentAsync();
        using var api = _infrastructure.Api.CreateClient();
        var assignedAt = DateTimeOffset.UtcNow.AddDays(-10);
        await SetAssignmentClockAsync(employeeId, assignedAt, windowDays: 60);
        var now = assignedAt.AddDays(10);
        var response = await Send(
            api,
            HttpMethod.Get,
            $"/employee/home-timeline?now={Uri.EscapeDataString(now.ToString("O"))}",
            employeeId);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        Assert.True(body.GetProperty("hasActiveRole").GetBoolean());
        var timeline = body.GetProperty("timeline");
        var role = timeline.GetProperty("role");
        Assert.Equal(60, role.GetProperty("windowDays").GetInt32());
        Assert.Equal(10, role.GetProperty("dayCount").GetInt32());
        Assert.False(role.GetProperty("isOverdue").GetBoolean());
        Assert.Equal(0, role.GetProperty("retakePolicy").GetProperty("cooldownDays").GetInt32());
        var metrics = timeline.GetProperty("metrics");
        var totalSkills = metrics.GetProperty("totalSkills").GetInt32();
        Assert.Equal(
            TimelineService.ExpectedCount(10, 60, totalSkills),
            metrics.GetProperty("expectedCleared").GetInt32());
        Assert.True(totalSkills > 0);
        AssertNoCompetencyLeak(body);
    }

    [Fact]
    public async Task Home_timeline_two_retake_pending_skills_with_missed_topics()
    {
        const string employeeId = "person-single";
        var assignedAt = await PreparePersonSingleAssignmentAsync();
        var progress = _infrastructure.Api.Services.GetRequiredService<IEmployeeSkillProgress>();
        var targets = _infrastructure.Api.Services.GetRequiredService<IRoleSkillTargets>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await progress.SyncFromCurrentRoleAsync(employeeId, today, "primary", CancellationToken.None);
        var assignment = await targets.ListForEmployeeAsync(employeeId, today, "primary", CancellationToken.None);
        var codes = assignment.Skills.Take(2).Select(s => s.SkillCode).ToArray();
        Assert.Equal(2, codes.Length);
        await SeedRetakePendingAsync(assignment.AssignmentId, codes[0], assignedAt.AddDays(18), ["TOPIC-A", "TOPIC-B"]);
        await SeedRetakePendingAsync(assignment.AssignmentId, codes[1], assignedAt.AddDays(19), ["TOPIC-C"]);

        var now = assignedAt.AddDays(19);
        using var api = _infrastructure.Api.CreateClient();
        var home = await Send(
            api,
            HttpMethod.Get,
            $"/employee/home-timeline?now={Uri.EscapeDataString(now.ToString("O"))}",
            employeeId);
        var homeBody = JsonSerializer.Deserialize<JsonElement>(await home.Content.ReadAsStringAsync());
        Assert.Equal(2, homeBody.GetProperty("timeline").GetProperty("metrics").GetProperty("retakePendingCount").GetInt32());

        var path = await Send(
            api,
            HttpMethod.Get,
            $"/employee/learning-path?now={Uri.EscapeDataString(now.ToString("O"))}",
            employeeId);
        var pathBody = JsonSerializer.Deserialize<JsonElement>(await path.Content.ReadAsStringAsync());
        var skills = pathBody.GetProperty("learningPath").GetProperty("skills").EnumerateArray().ToList();
        var retakes = skills.Where(s => s.GetProperty("status").GetString() == "retake_pending").ToList();
        Assert.Equal(2, retakes.Count);
        Assert.Contains(retakes, s => s.GetProperty("missedSubTopics").GetArrayLength() == 2);
        Assert.All(retakes, s => Assert.NotNull(s.GetProperty("softRetakeStartDate").GetString()));
        AssertNoCompetencyLeak(pathBody);
    }

    [Fact]
    public async Task Home_timeline_day_62_is_overdue()
    {
        const string employeeId = "person-single";
        await PreparePersonSingleAssignmentAsync();
        var assignedAt = DateTimeOffset.UtcNow.AddDays(-62);
        await SetAssignmentClockAsync(employeeId, assignedAt, windowDays: 60);
        var now = assignedAt.AddDays(62);
        using var api = _infrastructure.Api.CreateClient();
        var response = await Send(
            api,
            HttpMethod.Get,
            $"/employee/home-timeline?now={Uri.EscapeDataString(now.ToString("O"))}",
            employeeId);
        var body = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        Assert.True(body.GetProperty("timeline").GetProperty("role").GetProperty("isOverdue").GetBoolean());
        Assert.Equal(62, body.GetProperty("timeline").GetProperty("role").GetProperty("dayCount").GetInt32());
    }

    private async Task<DateTimeOffset> PreparePersonSingleAssignmentAsync()
    {
        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        await roles.SeedAsync(CancellationToken.None);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var assignedAt = DateTimeOffset.UtcNow.AddDays(-19);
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

        if (versionId is Guid version)
        {
            await using var promote = new NpgsqlCommand(
                """
                UPDATE job_roles.variant_version
                SET status = 'active',
                    activated_by = 'timeline-proof',
                    activated_at = now(),
                    approved_by = COALESCE(approved_by, 'timeline-proof'),
                    approved_at = COALESCE(approved_at, now()),
                    effective_date = COALESCE(effective_date, $2)
                WHERE variant_version_id = $1
                """,
                connection);
            promote.Parameters.AddWithValue(version);
            promote.Parameters.AddWithValue(effective);
            await promote.ExecuteNonQueryAsync();
        }

        await using (var insert = new NpgsqlCommand(
            """
            INSERT INTO job_roles.employee_role_assignment (
                assignment_id, employee_id, variant_id, role_level_id, track_id,
                assignment_type, effective_from, assigned_by, is_provisional, seen_version_id,
                decision_status, decided_at, assigned_at, due_at)
            VALUES (gen_random_uuid(), 'person-single', $1, $2, $3, 'primary', $4, 'timeline-proof', false, $5,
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
        return assignedAt;
    }

    private async Task SetAssignmentClockAsync(string employeeId, DateTimeOffset assignedAt, int windowDays)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            UPDATE job_roles.employee_role_assignment a
            SET assigned_at = $2,
                due_at = $2 + ($3 || ' days')::interval
            FROM job_roles.role_variant v
            WHERE a.variant_id = v.variant_id
              AND a.employee_id = $1
              AND a.decision_status = 'approved'
              AND a.effective_to IS NULL
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(assignedAt);
        command.Parameters.AddWithValue(windowDays);
        await command.ExecuteNonQueryAsync();
    }

    private async Task SeedRetakePendingAsync(
        Guid assignmentId,
        string skillCode,
        DateTimeOffset failedAt,
        string[] missed)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        var json = JsonSerializer.Serialize(missed);
        var softDay = RoleReadinessSoftRetake.ComputeSoftStartDay(19, 60, 8);
        await using var command = new NpgsqlCommand(
            """
            UPDATE job_roles.role_assignment_skill_progress
            SET status = 'retake_pending',
                last_failed_at = $3,
                started_at = COALESCE(started_at, $3),
                soft_retake_start_day = $4,
                missed_sub_topics = $5::jsonb
            WHERE assignment_id = $1 AND skill_code = $2
            """,
            connection);
        command.Parameters.AddWithValue(assignmentId);
        command.Parameters.AddWithValue(skillCode);
        command.Parameters.AddWithValue(failedAt);
        command.Parameters.AddWithValue(softDay);
        command.Parameters.AddWithValue(json);
        await command.ExecuteNonQueryAsync();
    }

    private async Task SeedEmployeeAsync(string employeeId)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using (var insert = new NpgsqlCommand(
            """
            INSERT INTO workforce.person (
                employee_id, legal_entity_id, country_code, manager_employee_id, employment_status,
                personal_learning_assigned, display_name, projected_at, email, designation_code)
            VALUES ($1, 'LE-LOCAL', 'IN', NULL, 'active', true, 'Timeline test', now(), $1 || '@local', 'associate')
            ON CONFLICT DO NOTHING
            """,
            connection))
        {
            insert.Parameters.AddWithValue(employeeId);
            await insert.ExecuteNonQueryAsync();
        }

        await using (var grant = new NpgsqlCommand(
            "INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), $1, 'employee', now())",
            connection))
        {
            grant.Parameters.AddWithValue(employeeId);
            await grant.ExecuteNonQueryAsync();
        }
    }

    private static void AssertNoCompetencyLeak(JsonElement body)
    {
        var raw = body.GetRawText();
        Assert.DoesNotContain("competency", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Data & Analytics", raw, StringComparison.Ordinal);
    }

    private async Task<HttpResponseMessage> Send(HttpClient client, HttpMethod method, string path, string subjectId)
    {
        var bearer = await _infrastructure.IssueTokenAsync(subjectId, "LE-LOCAL");
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        request.Headers.Add("X-Active-Workspace", "employee");
        return await client.SendAsync(request);
    }
}