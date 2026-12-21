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
    public async Task Assign_creates_pending_employee_and_role_assigned_notification()
    {
        var (manager, employee, variantId) = await PrepareReadyEmployeeAsync();
        using var api = _infrastructure.Api.CreateClient();
        var response = await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/assign", manager, "people_manager", AssignmentBody(variantId));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("pending_employee", await Text("SELECT decision_status FROM job_roles.employee_role_assignment WHERE employee_id = $1 AND effective_to IS NULL", employee));
        Assert.Equal(1, await Count("SELECT count(*) FROM job_roles.notification WHERE recipient_id = $1 AND notification_type = 'role_assigned'", employee));
    }

    [Fact]
    public async Task Pending_assignment_is_not_counted_as_mapped_on_manager_team()
    {
        var (manager, employee, variantId) = await PrepareReadyEmployeeAsync();
        using var api = _infrastructure.Api.CreateClient();
        await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/assign", manager, "people_manager", AssignmentBody(variantId));
        var team = await Send(api, HttpMethod.Get, "/manager/team?mapped=false", manager, "people_manager", null);
        Assert.Equal(HttpStatusCode.OK, team.StatusCode);
        var rows = JsonSerializer.Deserialize<JsonElement>(await team.Content.ReadAsStringAsync());
        Assert.Contains(rows.EnumerateArray(), row => row.GetProperty("employeeId").GetString() == employee);
        var mapped = await Send(api, HttpMethod.Get, "/manager/team?mapped=true", manager, "people_manager", null);
        var mappedRows = JsonSerializer.Deserialize<JsonElement>(await mapped.Content.ReadAsStringAsync());
        Assert.DoesNotContain(mappedRows.EnumerateArray(), row => row.GetProperty("employeeId").GetString() == employee);
    }

    [Fact]
    public async Task Assign_refused_when_skill_profile_is_not_complete()
    {
        var (manager, employee, variantId) = await PrepareReadyEmployeeAsync(profileOnly: true);
        using var api = _infrastructure.Api.CreateClient();
        var response = await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/assign", manager, "people_manager", AssignmentBody(variantId));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Second_pending_assignment_for_same_employee_is_refused()
    {
        var (manager, employee, variantId) = await PrepareReadyEmployeeAsync();
        using var api = _infrastructure.Api.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/assign", manager, "people_manager", AssignmentBody(variantId))).StatusCode);
        var second = await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/assign", manager, "people_manager", AssignmentBody(variantId));
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Second_approve_on_decided_assignment_is_refused()
    {
        var (manager, employee, variantId) = await PrepareReadyEmployeeAsync();
        using var api = _infrastructure.Api.CreateClient();
        await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/assign", manager, "people_manager", AssignmentBody(variantId));
        var assignmentId = await PendingIdAsync(employee);
        Assert.Equal(HttpStatusCode.OK, (await Send(api, HttpMethod.Post, $"/employee/role-mapping/assignments/{assignmentId}/approve", employee, "employee", null)).StatusCode);
        var again = await Send(api, HttpMethod.Post, $"/employee/role-mapping/assignments/{assignmentId}/approve", employee, "employee", null);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task Second_reject_on_decided_assignment_is_refused()
    {
        var (manager, employee, variantId) = await PrepareReadyEmployeeAsync();
        using var api = _infrastructure.Api.CreateClient();
        await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/assign", manager, "people_manager", AssignmentBody(variantId));
        var assignmentId = await PendingIdAsync(employee);
        var reason = "I need more time before taking this role.";
        Assert.Equal(HttpStatusCode.OK, (await Send(api, HttpMethod.Post, $"/employee/role-mapping/assignments/{assignmentId}/reject", employee, "employee", new { reason })).StatusCode);
        var again = await Send(api, HttpMethod.Post, $"/employee/role-mapping/assignments/{assignmentId}/reject", employee, "employee", new { reason });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task Approve_sets_approved_and_decided_at()
    {
        var (manager, employee, variantId) = await PrepareReadyEmployeeAsync();
        using var api = _infrastructure.Api.CreateClient();
        await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/assign", manager, "people_manager", AssignmentBody(variantId));
        var assignmentId = await PendingIdAsync(employee);
        Assert.Equal(HttpStatusCode.OK, (await Send(api, HttpMethod.Post, $"/employee/role-mapping/assignments/{assignmentId}/approve", employee, "employee", null)).StatusCode);
        Assert.Equal("approved", await Text("SELECT decision_status FROM job_roles.employee_role_assignment WHERE assignment_id = $1", assignmentId));
        Assert.NotNull(await Scalar("SELECT decided_at FROM job_roles.employee_role_assignment WHERE assignment_id = $1", assignmentId));
    }

    [Fact]
    public async Task Reject_without_reason_or_shorter_than_ten_characters_is_refused()
    {
        var (manager, employee, variantId) = await PrepareReadyEmployeeAsync();
        using var api = _infrastructure.Api.CreateClient();
        await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/assign", manager, "people_manager", AssignmentBody(variantId));
        var assignmentId = await PendingIdAsync(employee);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(api, HttpMethod.Post, $"/employee/role-mapping/assignments/{assignmentId}/reject", employee, "employee", new { reason = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(api, HttpMethod.Post, $"/employee/role-mapping/assignments/{assignmentId}/reject", employee, "employee", new { reason = "too short" })).StatusCode);
    }

    [Fact]
    public async Task Reject_stores_reason_and_notifies_manager()
    {
        var (manager, employee, variantId) = await PrepareReadyEmployeeAsync();
        using var api = _infrastructure.Api.CreateClient();
        await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/assign", manager, "people_manager", AssignmentBody(variantId));
        var assignmentId = await PendingIdAsync(employee);
        var reason = "I need more time before taking this role.";
        Assert.Equal(HttpStatusCode.OK, (await Send(api, HttpMethod.Post, $"/employee/role-mapping/assignments/{assignmentId}/reject", employee, "employee", new { reason })).StatusCode);
        Assert.Equal(reason, await Text("SELECT rejection_reason FROM job_roles.employee_role_assignment WHERE assignment_id = $1", assignmentId));
        Assert.Equal(1, await Count("SELECT count(*) FROM job_roles.notification WHERE recipient_id = $1 AND notification_type = 'role_rejected'", manager));
    }

    [Fact]
    public async Task Reassign_supersedes_prior_row_and_links_replacement()
    {
        var (manager, employee, variantId) = await PrepareReadyEmployeeAsync();
        using var api = _infrastructure.Api.CreateClient();
        await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/assign", manager, "people_manager", AssignmentBody(variantId, comment: "First proposal"));
        var firstId = await PendingIdAsync(employee);
        var reason = "I need more time before taking this role.";
        await Send(api, HttpMethod.Post, $"/employee/role-mapping/assignments/{firstId}/reject", employee, "employee", new { reason });
        var comment = "Happy to discuss the Mid level instead.";
        Assert.Equal(HttpStatusCode.OK, (await Send(
            api,
            HttpMethod.Post,
            $"/manager/role-mapping/team/{employee}/reassign",
            manager,
            "people_manager",
            new { variantId, level = "Mid", track = "Alpha", managerComment = comment, replacesAssignmentId = firstId })).StatusCode);
        var secondId = await PendingIdAsync(employee);
        Assert.Equal(firstId.ToString(), await Text("SELECT replaces_assignment_id::text FROM job_roles.employee_role_assignment WHERE assignment_id = $1", secondId));
        Assert.Equal(comment, await Text("SELECT manager_comment FROM job_roles.employee_role_assignment WHERE assignment_id = $1", secondId));
        Assert.Equal("rejected", await Text("SELECT decision_status FROM job_roles.employee_role_assignment WHERE assignment_id = $1", firstId));
        Assert.Equal(1, await Count("SELECT count(*) FROM job_roles.notification WHERE recipient_id = $1 AND notification_type = 'role_reassigned'", employee));
    }

    [Fact]
    public async Task Nudge_updates_profile_and_sends_profile_nudge()
    {
        var (manager, employee, _) = await PrepareReadyEmployeeAsync(profileOnly: true);
        using var api = _infrastructure.Api.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/nudge", manager, "people_manager", null)).StatusCode);
        Assert.Equal(1, await Count("SELECT reminder_count FROM job_roles.skill_profile WHERE employee_id = $1", employee));
        Assert.NotNull(await Scalar("SELECT last_reminded_at FROM job_roles.skill_profile WHERE employee_id = $1", employee));
        Assert.Equal(1, await Count("SELECT count(*) FROM job_roles.notification WHERE recipient_id = $1 AND notification_type = 'profile_nudge'", employee));
    }

    [Fact]
    public async Task Second_nudge_within_twenty_four_hours_is_refused()
    {
        var (manager, employee, _) = await PrepareReadyEmployeeAsync(profileOnly: true);
        using var api = _infrastructure.Api.CreateClient();
        await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/nudge", manager, "people_manager", null);
        var again = await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/nudge", manager, "people_manager", null);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task Reportees_list_marks_built_profile_and_last_reminded_at()
    {
        var (manager, incomplete, _) = await PrepareReadyEmployeeAsync(profileOnly: true);
        var complete = "rm-complete-" + _suffix;
        await Execute(
            "INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email, designation_code) VALUES ($1, 'LE-LOCAL', 'IN', $2, 'active', true, 'Complete', now(), $1 || '@local', 'associate')",
            complete,
            manager);
        await Execute(
            "INSERT INTO workforce.person_team_membership (membership_id, employee_id, manager_employee_id, from_date) VALUES (gen_random_uuid(), $1, $2, CURRENT_DATE)",
            complete,
            manager);
        await Execute("INSERT INTO job_roles.skill_profile (employee_id, status, completed_at) VALUES ($1, 'done', now())", complete);
        await Execute(
            "INSERT INTO job_roles.employee_skill (employee_id, skill_id, self_level, status) SELECT $1, skill_id, 2, 'pending' FROM skill_language.skill LIMIT 1",
            complete);
        using var api = _infrastructure.Api.CreateClient();
        await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{incomplete}/nudge", manager, "people_manager", null);
        var response = await Send(api, HttpMethod.Get, "/manager/role-mapping/reportees", manager, "people_manager", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rows = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        var incompleteRow = rows.EnumerateArray().Single(row => row.GetProperty("employeeId").GetString() == incomplete);
        var completeRow = rows.EnumerateArray().Single(row => row.GetProperty("employeeId").GetString() == complete);
        Assert.False(incompleteRow.GetProperty("hasCompleteProfile").GetBoolean());
        Assert.NotEqual(JsonValueKind.Null, incompleteRow.GetProperty("lastRemindedAt").ValueKind);
        Assert.True(completeRow.GetProperty("hasCompleteProfile").GetBoolean());
        Assert.Equal(JsonValueKind.Null, completeRow.GetProperty("lastRemindedAt").ValueKind);
    }

    [Fact]
    public async Task Nudge_is_refused_when_skill_profile_is_complete()
    {
        var (manager, employee, _) = await PrepareReadyEmployeeAsync();
        using var api = _infrastructure.Api.CreateClient();
        var refused = await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/nudge", manager, "people_manager", null);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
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
        await Execute("INSERT INTO job_roles.skill_profile (employee_id, status, completed_at) VALUES ($1, 'not_started', NULL), ($2, 'done', now())", bare, doneNoSkills);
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

    [Fact]
    public async Task Declared_employee_skills_promote_skill_profile_for_manager_assign()
    {
        var manager = "rm-mgr-decl-" + _suffix;
        var employee = "rm-emp-decl-" + _suffix;
        await Execute(
            """
            INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email, designation_code)
            VALUES ($1, 'LE-LOCAL', 'IN', NULL, 'active', true, 'Mgr', now(), $1 || '@local', 'manager'),
                   ($2, 'LE-LOCAL', 'IN', $1, 'active', true, 'Emp', now(), $2 || '@local', 'associate')
            """,
            manager,
            employee);
        await Execute(
            "INSERT INTO workforce.person_team_membership (membership_id, employee_id, manager_employee_id, from_date) VALUES (gen_random_uuid(), $1, $2, CURRENT_DATE)",
            employee,
            manager);
        await Execute(
            "INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), $1, 'people_manager', now())",
            manager);
        await Execute(
            "INSERT INTO workforce.person_competency (employee_id, competency_id) SELECT $1, competency_id FROM taxonomy.competency WHERE code = 'data-analytics'",
            manager);
        await Execute(
            """
            INSERT INTO workforce.person_declared_skill (employee_id, skill_id, skill_code, proficiency_rank, recorded_at)
            SELECT $1, skill_id, public_code, 2, now()
            FROM skill_language.skill
            LIMIT 1
            """,
            employee);
        using var api = _infrastructure.Api.CreateClient();
        var response = await Send(api, HttpMethod.Get, "/manager/role-mapping/reportees", manager, "people_manager", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rows = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        var row = rows.EnumerateArray().Single(r => r.GetProperty("employeeId").GetString() == employee);
        Assert.True(row.GetProperty("hasCompleteProfile").GetBoolean());
    }

    [Fact]
    public async Task Assessment_start_and_intro_blocked_while_role_pending_employee()
    {
        var (manager, employee, variantId) = await PrepareReadyEmployeeAsync();
        using var api = _infrastructure.Api.CreateClient();
        await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/assign", manager, "people_manager", AssignmentBody(variantId));
        var skillCode = await Text("SELECT public_code FROM skill_language.skill ORDER BY public_code LIMIT 1");
        var session = await Send(api, HttpMethod.Post, "/assessment/sessions", employee, "employee", new { skillCode });
        Assert.Equal(HttpStatusCode.Conflict, session.StatusCode);
        var sessionBody = JsonSerializer.Deserialize<JsonElement>(await session.Content.ReadAsStringAsync());
        Assert.Equal("role_approval_pending", sessionBody.GetProperty("code").GetString());
        var intro = await Send(api, HttpMethod.Get, $"/assessment/skills/{skillCode}/intro", employee, "employee", null);
        Assert.Equal(HttpStatusCode.Conflict, intro.StatusCode);
        var introBody = JsonSerializer.Deserialize<JsonElement>(await intro.Content.ReadAsStringAsync());
        Assert.Equal("role_approval_pending", introBody.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Employee_cannot_approve_or_reject_someone_elses_assignment()
    {
        var (manager, employee, variantId) = await PrepareReadyEmployeeAsync();
        var other = "rm-other-" + _suffix;
        await Execute(
            "INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, employment_status, personal_learning_assigned, display_name, projected_at, email) VALUES ($1, 'LE-LOCAL', 'IN', 'active', true, 'other', now(), $1 || '@local')",
            other);
        await Execute("INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), $1, 'employee', now())", other);
        using var api = _infrastructure.Api.CreateClient();
        await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/assign", manager, "people_manager", AssignmentBody(variantId));
        var assignmentId = await PendingIdAsync(employee);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(api, HttpMethod.Post, $"/employee/role-mapping/assignments/{assignmentId}/approve", other, "employee", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(api, HttpMethod.Post, $"/employee/role-mapping/assignments/{assignmentId}/reject", other, "employee", new { reason = "This should not apply to me at all." })).StatusCode);
    }

    [Fact]
    public async Task Reassign_after_approval_supersedes_the_old_approved_row()
    {
        var (manager, employee, variantId) = await PrepareReadyEmployeeAsync();
        using var api = _infrastructure.Api.CreateClient();
        await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/assign", manager, "people_manager", AssignmentBody(variantId));
        var pendingId = await PendingIdAsync(employee);
        await Send(api, HttpMethod.Post, $"/employee/role-mapping/assignments/{pendingId}/approve", employee, "employee", null);
        Assert.Equal(HttpStatusCode.OK, (await Send(
            api,
            HttpMethod.Post,
            $"/manager/role-mapping/team/{employee}/reassign",
            manager,
            "people_manager",
            new { variantId, level = "Mid", track = "Alpha", managerComment = "Promotion track", replacesAssignmentId = pendingId })).StatusCode);
        Assert.Equal("superseded", await Text("SELECT decision_status FROM job_roles.employee_role_assignment WHERE assignment_id = $1", pendingId));
        Assert.Equal(1, await Count("SELECT count(*) FROM job_roles.employee_role_assignment WHERE employee_id = $1 AND decision_status = 'pending_employee'", employee));
    }

    [Fact]
    public async Task Manager_cannot_act_on_another_managers_reportee()
    {
        var (manager, employee, variantId) = await PrepareReadyEmployeeAsync();
        var outsider = "rm-out-" + _suffix;
        await Execute(
            """
            INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, employment_status, personal_learning_assigned, display_name, projected_at, email, designation_code)
            VALUES ($1, 'LE-LOCAL', 'IN', 'active', true, 'Outsider', now(), $1 || '@local', 'manager')
            """,
            outsider);
        await Execute("INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), $1, 'people_manager', now())", outsider);
        await Execute("INSERT INTO workforce.person_competency (employee_id, competency_id) SELECT $1, competency_id FROM taxonomy.competency WHERE code = 'data-analytics'", outsider);
        using var api = _infrastructure.Api.CreateClient();
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/assign", outsider, "people_manager", AssignmentBody(variantId))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/nudge", outsider, "people_manager", null)).StatusCode);
    }

  private async Task<(string Manager, string Employee, Guid VariantId)> PrepareReadyEmployeeAsync(bool profileOnly = false)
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
        await Execute("INSERT INTO job_roles.skill_profile (employee_id, status) VALUES ($1, 'in_progress')", employee);
        if (!profileOnly)
        {
            await Execute("UPDATE job_roles.skill_profile SET status = 'done', completed_at = now() WHERE employee_id = $1", employee);
            await Execute(
                "INSERT INTO job_roles.employee_skill (employee_id, skill_id, self_level, status) SELECT $1, skill_id, 2, 'pending' FROM skill_language.skill LIMIT 1",
                employee);
        }

        return (manager, employee, variantId);
    }

    private static object AssignmentBody(Guid variantId, string comment = "Proposed for you.") =>
        new { variantId, level = "Junior", track = "Alpha", managerComment = comment };

    private async Task<Guid> PendingIdAsync(string employee) =>
        Guid.Parse(await Text("SELECT assignment_id::text FROM job_roles.employee_role_assignment WHERE employee_id = $1 AND decision_status = 'pending_employee'", employee));

    private async Task<object?> Scalar(string sql, params object[] values)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var value in values)
            command.Parameters.AddWithValue(value);
        var result = await command.ExecuteScalarAsync();
        return result is DBNull ? null : result;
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