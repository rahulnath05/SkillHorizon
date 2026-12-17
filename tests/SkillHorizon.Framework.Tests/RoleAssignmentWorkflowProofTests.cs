using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SkillHorizon.Database;
using SkillHorizon.JobRoles;

namespace SkillHorizon.Framework.Tests;

[Collection(FrameworkCollection.Name)]
public sealed class RoleAssignmentWorkflowProofTests
{
    private readonly FrameworkInfrastructure _infrastructure;
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..8];

    public RoleAssignmentWorkflowProofTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task Role_assignment_workflow_columns_exist()
    {
        await using var connection = await OpenAsync();
        foreach (var column in new[]
                 {
                     "workflow_status", "proposed_at", "decided_at", "rejection_reason", "manager_comment",
                     "supersedes_assignment_id",
                 })
            Assert.True(await ColumnExistsAsync(connection, "employee_role_assignment", column));

        foreach (var column in new[] { "last_reminded_at", "reminder_count" })
            Assert.True(await ColumnExistsAsync(connection, "skill_profile", column));

        foreach (var column in new[] { "linked_assignment_id", "payload" })
            Assert.True(await ColumnExistsAsync(connection, "notification", column));

        Assert.True(await IndexExistsAsync(connection, "employee_role_assignment_one_pending_primary"));
    }

    [Fact]
    public async Task Superseding_keeps_prior_assignment_row()
    {
        var employeeId = "wf-" + _suffix;
        var (variantId, levelId) = await SeedMinimalVariantAsync();
        var oldId = Guid.NewGuid();
        var newId = Guid.NewGuid();
        await Execute(
            """
            INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, employment_status, personal_learning_assigned, display_name, projected_at, email, designation_code)
            VALUES ($1, 'LE-LOCAL', 'IN', 'active', true, 'Workflow proof', now(), $1 || '@local', 'associate')
            """,
            employeeId);
        await Execute(
            """
            INSERT INTO job_roles.employee_role_assignment (
                assignment_id, employee_id, variant_id, role_level_id, assignment_type, effective_from,
                workflow_status, proposed_at, decided_at, is_provisional)
            VALUES ($1, $2, $3, $4, 'primary', CURRENT_DATE, 'approved', now(), now(), false)
            """,
            oldId,
            employeeId,
            variantId,
            levelId);
        await Execute(
            """
            UPDATE job_roles.employee_role_assignment
            SET effective_to = effective_from + 1, workflow_status = 'superseded', end_reason = 'changed', decided_at = now()
            WHERE assignment_id = $1
            """,
            oldId);
        await Execute(
            """
            INSERT INTO job_roles.employee_role_assignment (
                assignment_id, employee_id, variant_id, role_level_id, assignment_type, effective_from,
                workflow_status, proposed_at, supersedes_assignment_id, is_provisional)
            VALUES ($1, $2, $3, $4, 'primary', CURRENT_DATE, 'pending_employee', now(), $5, false)
            """,
            newId,
            employeeId,
            variantId,
            levelId,
            oldId);

        Assert.Equal(2, await CountAsync("SELECT count(*) FROM job_roles.employee_role_assignment WHERE employee_id = $1", employeeId));
        Assert.Equal("superseded", await TextAsync("SELECT workflow_status FROM job_roles.employee_role_assignment WHERE assignment_id = $1", oldId));
        Assert.Equal("pending_employee", await TextAsync("SELECT workflow_status FROM job_roles.employee_role_assignment WHERE assignment_id = $1", newId));
    }

    [Fact]
    public async Task Remind_increments_count_and_enforces_24h_gap()
    {
        var manager = "mgr-wf-" + _suffix;
        var employee = "emp-wf-" + _suffix;
        var fresh = "emp-fresh-" + _suffix;
        await SeedReport(manager, employee);
        await SeedEmployeeUnderManager(manager, fresh);
        await Execute("DELETE FROM job_roles.skill_profile WHERE employee_id = $1", fresh);
        var team = _infrastructure.Api.Services.GetRequiredService<IManagerTeam>();

        await team.RemindAsync(manager, fresh, CancellationToken.None);
        Assert.Equal("not_started", await TextAsync("SELECT status FROM job_roles.skill_profile WHERE employee_id = $1", fresh));

        await team.RemindAsync(manager, employee, CancellationToken.None);
        Assert.Equal(1, await IntAsync("SELECT reminder_count FROM job_roles.skill_profile WHERE employee_id = $1", employee));
        Assert.NotNull(await ScalarAsync("SELECT last_reminded_at FROM job_roles.skill_profile WHERE employee_id = $1", employee));

        await Assert.ThrowsAsync<JobRoleException>(() => team.RemindAsync(manager, employee, CancellationToken.None));
        await Execute("UPDATE job_roles.skill_profile SET last_reminded_at = now() - interval '25 hours' WHERE employee_id = $1", employee);
        await team.RemindAsync(manager, employee, CancellationToken.None);
        Assert.Equal(2, await IntAsync("SELECT reminder_count FROM job_roles.skill_profile WHERE employee_id = $1", employee));
    }

    [Fact]
    public async Task Skill_profile_build_requires_done_and_at_least_one_skill()
    {
        var employee = "build-" + _suffix;
        var skillId = await TextAsync("SELECT skill_id::text FROM skill_language.skill LIMIT 1");
        await Execute(
            """
            INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, employment_status, personal_learning_assigned, display_name, projected_at, email, designation_code)
            VALUES ($1, 'LE-LOCAL', 'IN', 'active', true, 'Build check', now(), $1 || '@local', 'associate')
            """,
            employee);
        var build = _infrastructure.Api.Services.GetRequiredService<ISkillProfileBuild>();
        var missing = await build.GetAsync(employee, CancellationToken.None);
        Assert.False(missing.IsBuilt);
        Assert.False(missing.HasProfileRow);

        await Execute("INSERT INTO job_roles.skill_profile (employee_id, status) VALUES ($1, 'done')", employee);
        var doneNoSkills = await build.GetAsync(employee, CancellationToken.None);
        Assert.False(doneNoSkills.IsBuilt);

        await Execute(
            "INSERT INTO job_roles.employee_skill (employee_id, skill_id, self_level, status) VALUES ($1, $2, 1, 'pending')",
            employee,
            Guid.Parse(skillId));
        var built = await build.GetAsync(employee, CancellationToken.None);
        Assert.True(built.IsBuilt);
    }

    [Fact]
    public async Task Catalogue_primary_assign_requires_a_built_skill_profile()
    {
        var employee = "ld-assign-" + _suffix;
        await Execute(
            """
            INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, employment_status, personal_learning_assigned, display_name, projected_at, email, designation_code)
            VALUES ($1, 'LE-LOCAL', 'IN', 'active', true, 'LD assign proof', now(), $1 || '@local', 'associate')
            """,
            employee);
        var (variantId, _) = await SeedMinimalVariantAsync();
        await Execute("INSERT INTO job_roles.skill_profile (employee_id, status) VALUES ($1, 'done')", employee);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        var write = new AssignmentWrite(employee, variantId, "Junior", null, null, "primary", DateOnly.FromDateTime(DateTime.UtcNow));
        var conflict = await Assert.ThrowsAsync<JobRoleException>(() => roles.AssignAsync(write, "person-ld", learningAndDevelopment: true, CancellationToken.None));
        Assert.Equal(409, conflict.Status);

        var skillId = await TextAsync("SELECT skill_id::text FROM skill_language.skill LIMIT 1");
        await Execute(
            "INSERT INTO job_roles.employee_skill (employee_id, skill_id, self_level, status) VALUES ($1, $2, 1, 'pending')",
            employee,
            Guid.Parse(skillId));
        var result = await roles.AssignAsync(write, "person-ld", learningAndDevelopment: true, CancellationToken.None);
        Assert.Equal(employee, result.EmployeeId);
    }

    [Fact]
    public async Task Employee_can_read_pending_role_assignment_and_reject_it()
    {
        var manager = "mgr-ra-" + _suffix;
        var employee = "emp-ra-" + _suffix;
        await SeedReport(manager, employee);
        await Execute(
            "INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), $1, 'employee', now())",
            employee);
        var (variantId, levelId) = await SeedMinimalVariantAsync();
        var assignmentId = Guid.NewGuid();
        await Execute(
            """
            INSERT INTO job_roles.employee_role_assignment (
                assignment_id, employee_id, variant_id, role_level_id, assignment_type, effective_from,
                assigned_by, workflow_status, proposed_at, manager_comment, is_provisional)
            VALUES ($1, $2, $3, $4, 'primary', CURRENT_DATE, $5, 'pending_employee', now(), 'Please confirm this role.', false)
            """,
            assignmentId,
            employee,
            variantId,
            levelId,
            manager);

        using var api = _infrastructure.Api.CreateClient();
        var read = await SendAsync(api, HttpMethod.Get, "/employee/role-assignment", employee, null);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await read.Content.ReadAsStringAsync());
        Assert.Equal(assignmentId.ToString(), body.GetProperty("assignment").GetProperty("assignmentId").GetString());

        var reject = await SendAsync(api, HttpMethod.Post, "/employee/role-assignment/" + assignmentId + "/reject", employee, new { reason = "I expect a different level." });
        Assert.Equal(HttpStatusCode.OK, reject.StatusCode);
        Assert.Equal(1, await CountAsync("SELECT count(*) FROM job_roles.notification WHERE recipient_id = $1 AND notification_type = 'role_rejected'", manager));

        var empty = await SendAsync(api, HttpMethod.Get, "/employee/role-assignment", employee, null);
        var after = JsonSerializer.Deserialize<JsonElement>(await empty.Content.ReadAsStringAsync());
        Assert.True(after.GetProperty("assignment").ValueKind == JsonValueKind.Null);
    }

    [Fact]
    public async Task Notifications_accept_payload_and_linked_assignment()
    {
        var recipient = "note-" + _suffix;
        await Execute(
            """
            INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, employment_status, personal_learning_assigned, display_name, projected_at, email, designation_code)
            VALUES ($1, 'LE-LOCAL', 'IN', 'active', true, 'Note', now(), $1 || '@local', 'associate')
            """,
            recipient);
        var notifications = _infrastructure.Api.Services.GetRequiredService<IJobRoleNotifications>();
        var id = await notifications.InsertAsync(
            new JobRoleNotificationWrite(recipient, JobRoleNotificationTypes.RoleRejected, "Role was rejected.", Payload: new Dictionary<string, object?> { ["reason"] = "Prefer another track" }),
            CancellationToken.None);
        Assert.Equal(JobRoleNotificationTypes.RoleRejected, await TextAsync("SELECT notification_type FROM job_roles.notification WHERE notification_id = $1", id));
        Assert.Equal(1, await CountAsync("SELECT count(*) FROM job_roles.notification WHERE notification_id = $1 AND read_at IS NULL", id));
        await notifications.MarkReadAsync(recipient, id, CancellationToken.None);
        Assert.NotNull(await ScalarAsync("SELECT read_at FROM job_roles.notification WHERE notification_id = $1", id));
    }

    private async Task SeedReport(string manager, string employee)
    {
        await Execute(
            """
            INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, employment_status, personal_learning_assigned, display_name, projected_at, email, designation_code)
            VALUES ($1, 'LE-LOCAL', 'IN', 'active', true, 'Mgr', now(), $1 || '@local', 'manager'),
                   ($2, 'LE-LOCAL', 'IN', 'active', true, 'Emp', now(), $2 || '@local', 'associate')
            """,
            manager,
            employee);
        await Execute(
            "INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), $1, 'people_manager', now())",
            manager);
        await Execute(
            "INSERT INTO workforce.person_competency (employee_id, competency_id) SELECT $1, competency_id FROM taxonomy.competency WHERE code = 'data-analytics'",
            manager);
        await SeedEmployeeUnderManager(manager, employee);
        await Execute("INSERT INTO job_roles.skill_profile (employee_id, status) VALUES ($1, 'in_progress')", employee);
    }

    private async Task SeedEmployeeUnderManager(string manager, string employee)
    {
        await Execute(
            """
            INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, employment_status, personal_learning_assigned, display_name, projected_at, email, designation_code)
            VALUES ($1, 'LE-LOCAL', 'IN', 'active', true, 'Emp', now(), $1 || '@local', 'associate')
            ON CONFLICT (employee_id) DO NOTHING
            """,
            employee);
        await Execute(
            """
            INSERT INTO workforce.person_team_membership (membership_id, employee_id, manager_employee_id, from_date)
            VALUES (gen_random_uuid(), $2, $1, CURRENT_DATE)
            """,
            manager,
            employee);
    }

    private async Task<(Guid VariantId, Guid LevelId)> SeedMinimalVariantAsync()
    {
        await EnsureCompetency();
        var familyId = Guid.NewGuid();
        var variantId = Guid.NewGuid();
        var levelId = Guid.NewGuid();
        await Execute(
            """
            INSERT INTO job_roles.role_family (role_family_id, code, name, status, created_by)
            VALUES ($1, $2, 'Workflow family', 'Active', 'proof')
            """,
            familyId,
            "WF-" + _suffix);
        await Execute(
            """
            INSERT INTO job_roles.role_level (role_level_id, role_family_id, level_code, rank, designation_band)
            VALUES ($1, $2, 'Junior', 1, 'Associate')
            """,
            levelId,
            familyId);
        await Execute(
            """
            INSERT INTO job_roles.role_variant (variant_id, role_family_id, competency_id, status, approved_by, approved_at, activated_at, effective_from)
            VALUES ($1, $2, 'e8bf1aa1-b71d-5b53-9a1f-ebe1cac714c7'::uuid, 'Active', 'proof', now(), now(), CURRENT_DATE)
            """,
            variantId,
            familyId);
        return (variantId, levelId);
    }

    private async Task EnsureCompetency()
    {
        var name = "Data & Analytics WF " + _suffix;
        await Execute(
            """
            INSERT INTO skill_language.competency (competency_id, display_name)
            VALUES ($1, $2)
            ON CONFLICT (competency_id) DO NOTHING
            """,
            Guid.Parse("e8bf1aa1-b71d-5b53-9a1f-ebe1cac714c7"),
            name);
        await Execute(
            """
            INSERT INTO taxonomy.competency (competency_id, practice_id, code, display_name)
            SELECT $1, practice_id, $2, $3
            FROM taxonomy.practice WHERE code = 'data' LIMIT 1
            ON CONFLICT (competency_id) DO NOTHING
            """,
            Guid.Parse("e8bf1aa1-b71d-5b53-9a1f-ebe1cac714c7"),
            "data-analytics-wf-" + _suffix,
            name);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, string subjectId, object? body)
    {
        var bearer = await _infrastructure.IssueTokenAsync(subjectId, "LE-LOCAL");
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        request.Headers.Add("X-Active-Workspace", "employee");
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    private async Task<NpgsqlConnection> OpenAsync()
    {
        var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        return connection;
    }

    private async Task Execute(string sql, params object[] args)
    {
        await using var connection = await OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        for (var i = 0; i < args.Length; i++)
            command.Parameters.AddWithValue(args[i]);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<int> CountAsync(string sql, params object[] args)
    {
        await using var connection = await OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        for (var i = 0; i < args.Length; i++)
            command.Parameters.AddWithValue(args[i]);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private async Task<int> IntAsync(string sql, params object[] args) => await CountAsync(sql, args);

    private async Task<string> TextAsync(string sql, params object[] args)
    {
        await using var connection = await OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        for (var i = 0; i < args.Length; i++)
            command.Parameters.AddWithValue(args[i]);
        return (await command.ExecuteScalarAsync())?.ToString() ?? "";
    }

    private async Task<object?> ScalarAsync(string sql, params object[] args)
    {
        await using var connection = await OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        for (var i = 0; i < args.Length; i++)
            command.Parameters.AddWithValue(args[i]);
        return await command.ExecuteScalarAsync();
    }

    private static async Task<bool> ColumnExistsAsync(NpgsqlConnection connection, string tableName, string columnName)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'job_roles' AND table_name = $1 AND column_name = $2
            """,
            connection);
        command.Parameters.AddWithValue(tableName);
        command.Parameters.AddWithValue(columnName);
        return await command.ExecuteScalarAsync() is not null;
    }

    private static async Task<bool> IndexExistsAsync(NpgsqlConnection connection, string indexName)
    {
        await using var command = new NpgsqlCommand(
            "SELECT 1 FROM pg_indexes WHERE schemaname = 'job_roles' AND indexname = $1",
            connection);
        command.Parameters.AddWithValue(indexName);
        return await command.ExecuteScalarAsync() is not null;
    }
}