using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;
using SkillHorizon.JobRoles;

namespace SkillHorizon.Framework.Tests;

[Collection(FrameworkCollection.Name)]
public sealed class RoleMappingFlowProofTests
{
    private readonly FrameworkInfrastructure _infrastructure;
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..8];

    public RoleMappingFlowProofTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task Role_mapping_assign_approve_nudge_and_reject_flow()
    {
        using var author = WebClient();
        await SignIn(author, "person-ld");
        var shell = await Read(author, "/api/shell");
        var token = shell.GetProperty("requestToken").GetString()!;
        var created = await PostOk(author, "/api/catalogue/roles", await RolePayload(author, token).ConfigureAwait(false), token);
        var detail = await Read(author, "/api/catalogue/roles/" + created.GetProperty("id").GetString());
        var variantId = Guid.Parse(detail.GetProperty("variants").EnumerateArray().Single().GetProperty("id").GetString()!);
        await Execute(
            """
            UPDATE job_roles.role_variant
            SET status = 'Active', approved_by = 'person-ld', approved_at = now(), activated_at = now(), effective_from = CURRENT_DATE
            WHERE variant_id = $1
            """,
            variantId);

        var manager = "rm-mgr-" + _suffix;
        var employee = "rm-emp-" + _suffix;
        await SeedPeople(manager, employee);
        using var api = _infrastructure.Api.CreateClient();

        var nudged = await Send(api, HttpMethod.Post, "/manager/role-mapping/team/" + employee + "/nudge", manager, "people_manager", null);
        Assert.Equal(HttpStatusCode.OK, nudged.StatusCode);
        Assert.Equal(1, await Count("SELECT reminder_count FROM job_roles.skill_profile WHERE employee_id = $1", employee));
        Assert.Equal(1, await Count("SELECT count(*) FROM job_roles.notification WHERE recipient_id = $1 AND notification_type = 'profile_nudge'", employee));

        var nudgeAgain = await Send(api, HttpMethod.Post, "/manager/role-mapping/team/" + employee + "/nudge", manager, "people_manager", null);
        Assert.Equal(HttpStatusCode.Conflict, nudgeAgain.StatusCode);

        await Execute("UPDATE job_roles.skill_profile SET status = 'done', completed_at = now(), last_reminded_at = now() - interval '25 hours' WHERE employee_id = $1", employee);
        await Execute(
            "INSERT INTO job_roles.employee_skill (employee_id, skill_id, self_level, status) SELECT $1, skill_id, 2, 'pending' FROM skill_language.skill LIMIT 1",
            employee);

        var assignBlocked = await Send(api, HttpMethod.Post, "/manager/role-mapping/team/" + employee + "/assign", manager, "people_manager", new { variantId, level = "Junior", track = "Alpha" });
        Assert.Equal(HttpStatusCode.OK, assignBlocked.StatusCode);

        var assignmentId = Guid.Parse(await Text("SELECT assignment_id::text FROM job_roles.employee_role_assignment WHERE employee_id = $1 AND decision_status = 'pending_employee'", employee));
        Assert.Equal("pending_employee", await Text("SELECT decision_status FROM job_roles.employee_role_assignment WHERE assignment_id = $1", assignmentId));

        var secondAssign = await Send(api, HttpMethod.Post, "/manager/role-mapping/team/" + employee + "/assign", manager, "people_manager", new { variantId, level = "Junior", track = "Alpha" });
        Assert.Equal(HttpStatusCode.Conflict, secondAssign.StatusCode);

        var rejectShort = await Send(api, HttpMethod.Post, "/employee/role-mapping/assignments/" + assignmentId + "/reject", employee, "employee", new { reason = "too short" });
        Assert.Equal(HttpStatusCode.BadRequest, rejectShort.StatusCode);

        var rejected = await Send(api, HttpMethod.Post, "/employee/role-mapping/assignments/" + assignmentId + "/reject", employee, "employee", new { reason = "I prefer to stay on my current learning path for now." });
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        Assert.Equal("rejected", await Text("SELECT decision_status FROM job_roles.employee_role_assignment WHERE assignment_id = $1", assignmentId));
        Assert.Equal(1, await Count("SELECT count(*) FROM job_roles.notification WHERE recipient_id = $1 AND notification_type = 'role_rejected'", manager));

        var reassigned = await Send(
            api,
            HttpMethod.Post,
            "/manager/role-mapping/team/" + employee + "/reassign",
            manager,
            "people_manager",
            new { variantId, level = "Mid", track = "Alpha", managerComment = "Updated band after discussion.", replacesAssignmentId = assignmentId });
        Assert.Equal(HttpStatusCode.OK, reassigned.StatusCode);
        Assert.Equal(1, await Count("SELECT count(*) FROM job_roles.notification WHERE recipient_id = $1 AND notification_type = 'role_reassigned'", employee));

        var pendingId = Guid.Parse(await Text("SELECT assignment_id::text FROM job_roles.employee_role_assignment WHERE employee_id = $1 AND decision_status = 'pending_employee'", employee));
        var approved = await Send(api, HttpMethod.Post, "/employee/role-mapping/assignments/" + pendingId + "/approve", employee, "employee", null);
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        Assert.Equal("approved", await Text("SELECT decision_status FROM job_roles.employee_role_assignment WHERE assignment_id = $1", pendingId));

        var reportees = JsonSerializer.Deserialize<JsonElement>(await (await Send(api, HttpMethod.Get, "/manager/role-mapping/reportees", manager, "people_manager", null)).Content.ReadAsStringAsync());
        var row = reportees.EnumerateArray().Single(item => item.GetProperty("employeeId").GetString() == employee);
        Assert.True(row.GetProperty("hasCompleteProfile").GetBoolean());
        Assert.Equal("approved", row.GetProperty("latestAssignment").GetProperty("decisionStatus").GetString());
    }

    [Fact]
    public async Task Has_skill_profile_requires_done_status_and_at_least_one_employee_skill()
    {
        var bare = "rm-bare-" + _suffix;
        var doneNoSkills = "rm-done0-" + _suffix;
        var complete = "rm-done1-" + _suffix;
        await Execute(
            """
            INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, employment_status, personal_learning_assigned, display_name, projected_at, email)
            VALUES ($1, 'LE-LOCAL', 'IN', 'active', true, 'bare', now(), $1 || '@local'),
                   ($2, 'LE-LOCAL', 'IN', 'active', true, 'done0', now(), $2 || '@local'),
                   ($3, 'LE-LOCAL', 'IN', 'active', true, 'done1', now(), $3 || '@local')
            """,
            bare,
            doneNoSkills,
            complete);
        await Execute(
            "INSERT INTO job_roles.skill_profile (employee_id, status, completed_at) VALUES ($1, 'not_started', NULL), ($2, 'done', now())",
            bare,
            doneNoSkills);
        await Execute("INSERT INTO job_roles.skill_profile (employee_id, status, completed_at) VALUES ($1, 'done', now())", complete);
        await Execute(
            "INSERT INTO job_roles.employee_skill (employee_id, skill_id, self_level, status) SELECT $1, skill_id, 1, 'pending' FROM skill_language.skill LIMIT 1",
            complete);

        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        Assert.False(await SkillProfileReadiness.HasCompleteProfileAsync(connection, bare, CancellationToken.None));
        Assert.False(await SkillProfileReadiness.HasCompleteProfileAsync(connection, doneNoSkills, CancellationToken.None));
        Assert.True(await SkillProfileReadiness.HasCompleteProfileAsync(connection, complete, CancellationToken.None));
    }

    private async Task<object> RolePayload(HttpClient author, string token)
    {
        var catalogue = await Read(author, "/api/catalogue/skill-language");
        string areaId;
        string groupId;
        if (catalogue.GetProperty("areas").GetArrayLength() == 0)
        {
            var area = await PostOk(author, "/api/catalogue/skill-language/areas", new { name = "RM area " + _suffix, description = "" }, token);
            areaId = area.GetProperty("areaId").GetString()!;
            var group = await PostOk(author, "/api/catalogue/skill-language/groups", new { areaId, name = "RM group " + _suffix, description = "" }, token);
            groupId = group.GetProperty("groupId").GetString()!;
        }
        else
        {
            areaId = catalogue.GetProperty("areas")[0].GetProperty("areaId").GetString()!;
            groupId = catalogue.GetProperty("areas")[0].GetProperty("groups")[0].GetProperty("groupId").GetString()!;
        }

        var skill = await PostOk(author, "/api/catalogue/skill-language/skills", new { areaId, groupId, name = "RM skill " + _suffix, type = "Technical", definition = "Flow skill.", aliases = Array.Empty<string>() }, token);
        var code = skill.GetProperty("code").GetString()!;
        await EnsureCompetency();
        return new
        {
            code = "RF-RM-" + _suffix,
            name = "RM role " + _suffix,
            summary = "Role mapping proof",
            levels = new[] { new { level = "Junior", designationBand = "Associate" }, new { level = "Mid", designationBand = "Senior Associate" } },
            tracks = new[] { new { name = "Alpha" } },
            roleSkills = new[]
            {
                new { skillId = code, track = "Alpha", isCore = true, choiceGroup = (string?)null, targets = new Dictionary<string, int> { ["Junior"] = 2, ["Mid"] = 3 } },
            },
            variants = new[]
            {
                new
                {
                    competency = "Data & Analytics",
                    enabledTracks = new[] { "Alpha" },
                    disabledTracks = Array.Empty<string>(),
                    overrides = Array.Empty<object>(),
                    excludedSkills = Array.Empty<string>(),
                    extraSkills = Array.Empty<object>(),
                    notes = "RM flow",
                },
            },
        };
    }

    private async Task SeedPeople(string manager, string employee)
    {
        await Execute(
            """
            INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email, designation_code)
            VALUES ($1, 'LE-LOCAL', 'IN', NULL, 'active', true, 'RM manager', now(), $1 || '@local', 'manager'),
                   ($2, 'LE-LOCAL', 'IN', $1, 'active', true, 'RM employee', now(), $2 || '@local', 'associate')
            """,
            manager,
            employee);
        await Execute(
            "INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), $1, 'people_manager', now()), (gen_random_uuid(), $2, 'employee', now())",
            manager,
            employee);
        await Execute("INSERT INTO workforce.person_competency (employee_id, competency_id) SELECT $1, competency_id FROM taxonomy.competency WHERE code = 'data-analytics'", manager);
        await Execute(
            "INSERT INTO workforce.person_team_membership (membership_id, employee_id, manager_employee_id, from_date) VALUES (gen_random_uuid(), $2, $1, CURRENT_DATE)",
            manager,
            employee);
        await Execute("INSERT INTO job_roles.skill_profile (employee_id, status) VALUES ($2, 'in_progress')", manager, employee);
    }

    private async Task EnsureCompetency()
    {
        await Execute(
            """
            INSERT INTO skill_language.competency (competency_id, display_name)
            VALUES ('e8bf1aa1-b71d-5b53-9a9e-ebe1cac714c7', 'Data & Analytics')
            ON CONFLICT DO NOTHING;
            INSERT INTO taxonomy.practice (practice_id, code, display_name)
            SELECT gen_random_uuid(), 'data', 'Data'
            WHERE NOT EXISTS (SELECT 1 FROM taxonomy.practice WHERE code = 'data');
            INSERT INTO taxonomy.competency (competency_id, practice_id, code, display_name)
            SELECT gen_random_uuid(), practice.practice_id, 'data-analytics', 'Data & Analytics'
            FROM taxonomy.practice AS practice
            WHERE practice.code = 'data'
              AND NOT EXISTS (SELECT 1 FROM taxonomy.competency WHERE code = 'data-analytics');
            """);
    }

    private async Task Execute(string sql, params object[] values)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var value in values)
            command.Parameters.AddWithValue(value);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<int> Count(string sql, params object[] values)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var value in values)
            command.Parameters.AddWithValue(value);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private async Task<string> Text(string sql, params object[] values)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var value in values)
            command.Parameters.AddWithValue(value);
        return (await command.ExecuteScalarAsync())?.ToString() ?? "";
    }

    private async Task<HttpResponseMessage> Send(HttpClient client, HttpMethod method, string path, string subjectId, string workspace, object? body)
    {
        var bearer = await _infrastructure.IssueTokenAsync(subjectId, "LE-LOCAL");
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        request.Headers.Add("X-Active-Workspace", workspace);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    private HttpClient WebClient() =>
        _infrastructure.Web.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

    private static async Task SignIn(HttpClient client, string subjectId)
    {
        var shell = await Read(client, "/api/shell");
        var response = await Post(client, "/api/signin", new { subjectId, password = "password" }, shell.GetProperty("requestToken").GetString()!);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static async Task<JsonElement> Read(HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
        return JsonSerializer.Deserialize<JsonElement>(body);
    }

    private static async Task<HttpResponseMessage> Post(HttpClient client, string path, object body, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Add("RequestVerificationToken", token);
        request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    private static async Task<JsonElement> PostOk(HttpClient client, string path, object body, string token)
    {
        var response = await Post(client, path, body, token);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.Created, text);
        return JsonSerializer.Deserialize<JsonElement>(text);
    }
}