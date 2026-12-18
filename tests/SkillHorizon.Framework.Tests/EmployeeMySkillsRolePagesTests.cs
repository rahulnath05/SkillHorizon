using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;

namespace SkillHorizon.Framework.Tests;

[Collection(FrameworkCollection.Name)]
public sealed class EmployeeMySkillsRolePagesTests
{
    private readonly FrameworkInfrastructure _infrastructure;
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..8];

    public EmployeeMySkillsRolePagesTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task Declared_skill_catalog_lists_skill_language_without_competency_gate()
    {
        using var api = _infrastructure.Api.CreateClient();
        var catalog = await Send(api, HttpMethod.Get, "/employee/skill-catalog", "person-single", "employee", null);
        Assert.Equal(HttpStatusCode.OK, catalog.StatusCode);
        var catalogue = JsonSerializer.Deserialize<JsonElement>(await catalog.Content.ReadAsStringAsync());
        Assert.True(catalogue.GetProperty("skills").GetArrayLength() > 0);
        var first = catalogue.GetProperty("skills").EnumerateArray().First();
        Assert.True(first.TryGetProperty("areaName", out _));
        Assert.True(first.TryGetProperty("groupName", out _));
        Assert.False(first.TryGetProperty("competencyName", out _));

        var employee = await PrepareIsolatedEmployeeAsync();
        var code = "PRG-015";
        if (await Count("SELECT count(*) FROM skill_language.skill WHERE public_code = $1", code) == 0)
            code = await Text("SELECT public_code FROM skill_language.skill ORDER BY public_code LIMIT 1");
        await Execute("DELETE FROM workforce.person_declared_skill WHERE employee_id = $1 AND skill_code = $2", employee, code);
        var added = await Send(api, HttpMethod.Post, "/employee/declared-skills", employee, "employee", new { skillCode = code, proficiencyRank = 1 });
        var addedBody = await added.Content.ReadAsStringAsync();
        Assert.True(added.StatusCode == HttpStatusCode.OK, addedBody);
        Assert.Equal(1, await Count("SELECT count(*) FROM skill_bank.employee_skill_progress WHERE employee_id = $1 AND skill_id = $2 AND assignment_id IS NULL", employee, code));
    }

    [Fact]
    public async Task Employee_role_page_is_none_until_assignment()
    {
        var employee = await PrepareIsolatedEmployeeAsync();
        using var api = _infrastructure.Api.CreateClient();
        var response = await Send(api, HttpMethod.Get, "/employee/role", employee, "employee", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        Assert.Equal("none", body.GetProperty("lifecycle").GetString());
    }

    [Fact]
    public async Task Approve_pending_role_syncs_role_skills_into_progress()
    {
        var (manager, employee, variantId) = await PrepareReadyEmployeeAsync();
        using var api = _infrastructure.Api.CreateClient();
        await Send(api, HttpMethod.Post, $"/manager/role-mapping/team/{employee}/assign", manager, "people_manager", AssignmentBody(variantId));
        var pendingId = await PendingIdAsync(employee);
        Assert.Equal(0, await Count("SELECT count(*) FROM skill_bank.employee_skill_progress WHERE employee_id = $1 AND assignment_id IS NOT NULL", employee));
        await Send(api, HttpMethod.Post, $"/employee/role-mapping/assignments/{pendingId}/approve", employee, "employee", null);
        Assert.True(await Count("SELECT count(*) FROM skill_bank.employee_skill_progress WHERE employee_id = $1 AND assignment_id IS NOT NULL", employee) > 0);
        var role = await Send(api, HttpMethod.Get, "/employee/role", employee, "employee", null);
        var body = JsonSerializer.Deserialize<JsonElement>(await role.Content.ReadAsStringAsync());
        Assert.True(body.GetProperty("lifecycle").GetString() is "pursuing" or "active");
        Assert.True(body.GetProperty("sections").GetArrayLength() > 0);
    }

    private async Task<string> PrepareIsolatedEmployeeAsync()
    {
        var employee = "emp-iso-" + _suffix + "-" + Guid.NewGuid().ToString("N")[..6];
        await Execute(
            """
            INSERT INTO workforce.person (
                employee_id, legal_entity_id, country_code, manager_employee_id, employment_status,
                personal_learning_assigned, display_name, projected_at, email, designation_code)
            VALUES ($1, 'LE-LOCAL', 'IN', NULL, 'active', true, 'Isolated', now(), $1 || '@local', 'associate')
            """,
            employee);
        await Execute(
            "INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), $1, 'employee', now())",
            employee);
        return employee;
    }

    private async Task<(string Manager, string Employee, Guid VariantId)> PrepareReadyEmployeeAsync()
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
        var manager = "emp-mgr-" + _suffix;
        var employee = "emp-emp-" + _suffix;
        await Execute(
            """
            INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email, designation_code)
            VALUES ($1, 'LE-LOCAL', 'IN', NULL, 'active', true, 'Mgr', now(), $1 || '@local', 'manager'),
                   ($2, 'LE-LOCAL', 'IN', $1, 'active', true, 'Emp', now(), $2 || '@local', 'associate')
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
        await Execute("UPDATE job_roles.skill_profile SET status = 'done', completed_at = now() WHERE employee_id = $1", employee);
        await Execute(
            "INSERT INTO job_roles.employee_skill (employee_id, skill_id, self_level, status) SELECT $1, skill_id, 2, 'pending' FROM skill_language.skill LIMIT 1",
            employee);
        return (manager, employee, variantId);
    }

    private static object AssignmentBody(Guid variantId) =>
        new { variantId, level = "Junior", track = "Alpha", managerComment = "Please review." };

    private async Task<Guid> PendingIdAsync(string employee) =>
        Guid.Parse(await Text("SELECT assignment_id::text FROM job_roles.employee_role_assignment WHERE employee_id = $1 AND decision_status = 'pending_employee'", employee));

    private async Task<object> RolePayload(HttpClient author, string token)
    {
        var catalogue = await Read(author, "/api/catalogue/skill-language");
        string areaId;
        string groupId;
        if (catalogue.GetProperty("areas").GetArrayLength() == 0)
        {
            var area = await PostOk(author, "/api/catalogue/skill-language/areas", new { name = "Emp area " + _suffix, description = "" }, token);
            areaId = area.GetProperty("areaId").GetString()!;
            var group = await PostOk(author, "/api/catalogue/skill-language/groups", new { areaId, name = "Emp group " + _suffix, description = "" }, token);
            groupId = group.GetProperty("groupId").GetString()!;
        }
        else
        {
            areaId = catalogue.GetProperty("areas")[0].GetProperty("areaId").GetString()!;
            groupId = catalogue.GetProperty("areas")[0].GetProperty("groups")[0].GetProperty("groupId").GetString()!;
        }

        var skill = await PostOk(
            author,
            "/api/catalogue/skill-language/skills",
            new { areaId, groupId, name = "Emp skill " + _suffix, type = "Technical", definition = "Test", aliases = Array.Empty<string>() },
            token);
        var skillCode = skill.GetProperty("code").GetString()!;
        await EnsureCompetency();

        return new
        {
            code = "EMP-" + _suffix,
            name = "Emp role " + _suffix,
            summary = "Summary",
            levels = new[] { new { level = "Junior", designationBand = "G1" }, new { level = "Mid", designationBand = "G2" } },
            tracks = new[] { new { name = "Alpha" } },
            roleSkills = new[] { new { skillId = skillCode, track = "Alpha", isCore = true, choiceGroup = (string?)null, targets = new Dictionary<string, int> { ["Junior"] = 2, ["Mid"] = 3 } } },
            variants = new[] { new { competency = "Data & Analytics", enabledTracks = Array.Empty<string>(), disabledTracks = Array.Empty<string>(), overrides = Array.Empty<object>(), excludedSkills = Array.Empty<string>(), extraSkills = Array.Empty<object>(), notes = "" } },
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
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearer);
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