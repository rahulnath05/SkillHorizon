using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SkillHorizon.JobRoles;

namespace SkillHorizon.Framework.Tests;

[Collection(FrameworkCollection.Name)]
public sealed class ManagerTeamProofTests
{
    private readonly FrameworkInfrastructure _infrastructure;
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..8];

    public ManagerTeamProofTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task A_manager_assigns_only_after_the_profile_is_done_and_only_for_their_team()
    {
        using var author = WebClient();
        await SignIn(author, "person-ld");
        var shell = await Read(author, "/api/shell");
        var token = shell.GetProperty("requestToken").GetString()!;
        var catalogue = await Read(author, "/api/catalogue/skill-language");
        string areaId;
        string groupId;
        if (catalogue.GetProperty("areas").GetArrayLength() == 0)
        {
            var area = await PostOk(author, "/api/catalogue/skill-language/areas", new { name = "Manager area " + _suffix, description = "" }, token);
            areaId = area.GetProperty("areaId").GetString()!;
            var group = await PostOk(author, "/api/catalogue/skill-language/groups", new { areaId, name = "Manager group " + _suffix, description = "" }, token);
            groupId = group.GetProperty("groupId").GetString()!;
        }
        else
        {
            areaId = catalogue.GetProperty("areas")[0].GetProperty("areaId").GetString()!;
            groupId = catalogue.GetProperty("areas")[0].GetProperty("groups")[0].GetProperty("groupId").GetString()!;
        }

        var skill = await PostOk(author, "/api/catalogue/skill-language/skills", new { areaId, groupId, name = "Manager skill " + _suffix, type = "Technical", definition = "Used by the team.", aliases = Array.Empty<string>() }, token);
        var code = skill.GetProperty("code").GetString()!;
        await EnsureCompetency();
        var created = await PostOk(author, "/api/catalogue/roles", Role(code), token);
        var detail = await Read(author, "/api/catalogue/roles/" + created.GetProperty("id").GetString());
        var variantId = Guid.Parse(detail.GetProperty("variants").EnumerateArray().Single().GetProperty("id").GetString()!);
        await Execute(
            """
            UPDATE job_roles.role_variant
            SET status = 'Active', approved_by = 'person-ld', approved_at = now(), activated_at = now(), effective_from = CURRENT_DATE
            WHERE variant_id = $1
            """,
            variantId);

        var manager = "mgr-" + _suffix;
        var other = "mgr2-" + _suffix;
        var waiting = "wait-" + _suffix;
        var ready = "ready-" + _suffix;
        await Execute(
            """
            INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email, designation_code)
            VALUES
                ($1, 'LE-LOCAL', 'IN', NULL, 'active', true, 'Proof manager', now(), $1 || '@local', 'manager'),
                ($2, 'LE-LOCAL', 'IN', NULL, 'active', true, 'Other manager', now(), $2 || '@local', 'manager'),
                ($3, 'LE-LOCAL', 'IN', $1, 'active', true, 'Waiting person', now(), $3 || '@local', 'associate'),
                ($4, 'LE-LOCAL', 'IN', $1, 'active', true, 'Ready person', now(), $4 || '@local', 'senior-associate')
            """,
            manager, other, waiting, ready);
        await Execute(
            "INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), $1, 'people_manager', now()), (gen_random_uuid(), $2, 'people_manager', now())",
            manager, other);
        await Execute("INSERT INTO workforce.person_competency (employee_id, competency_id) SELECT $1, competency_id FROM taxonomy.competency WHERE code = 'data-analytics'", manager);
        await Execute(
            """
            INSERT INTO workforce.person_team_membership (membership_id, employee_id, manager_employee_id, from_date)
            VALUES (gen_random_uuid(), $2, $1, CURRENT_DATE - 40), (gen_random_uuid(), $3, $1, CURRENT_DATE - 5)
            """,
            manager, waiting, ready);
        await Execute("INSERT INTO job_roles.skill_profile (employee_id, status, completed_at) VALUES ($1, 'not_started', NULL), ($2, 'done', now())", waiting, ready);
        await Execute(
            "INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), $1, 'employee', now()), (gen_random_uuid(), $2, 'employee', now())",
            ready, waiting);
        await Execute(
            "INSERT INTO job_roles.employee_skill (employee_id, skill_id, self_level, status) SELECT $1, skill_id, 2, 'pending' FROM skill_language.skill WHERE public_code = $2",
            ready, code);

        using var api = _infrastructure.Api.CreateClient();
        var refused = await Send(api, HttpMethod.Post, "/manager/team/" + waiting + "/assign", manager, new { variantId, level = "Junior", track = "Alpha" });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);

        var assigned = await Send(api, HttpMethod.Post, "/manager/team/" + ready + "/assign", manager, new { variantId, level = "Junior", track = "Alpha", comment = "Welcome to the role." });
        Assert.Equal(HttpStatusCode.OK, assigned.StatusCode);
        Assert.Equal(1, await Count("SELECT count(*) FROM job_roles.notification WHERE recipient_id = $1 AND notification_type = 'role_assigned'", ready));
        Assert.Equal(1, await Count("SELECT count(*) FROM job_roles.employee_role_assignment WHERE employee_id = $1 AND workflow_status = 'pending_employee' AND effective_to IS NULL", ready));

        var outsider = await Send(api, HttpMethod.Get, "/manager/team/" + ready, other, null);
        Assert.Equal(HttpStatusCode.Forbidden, outsider.StatusCode);

        var teamPending = JsonSerializer.Deserialize<JsonElement>(await (await Send(api, HttpMethod.Get, "/manager/team?mapped=true", manager, null)).Content.ReadAsStringAsync());
        Assert.DoesNotContain(teamPending.EnumerateArray(), person => person.GetProperty("employeeId").GetString() == ready);
        Assert.DoesNotContain(teamPending.EnumerateArray(), person => person.GetProperty("employeeId").GetString() == waiting);

        var assignmentId = Guid.Parse(await Text("SELECT assignment_id::text FROM job_roles.employee_role_assignment WHERE employee_id = $1 AND workflow_status = 'pending_employee'", ready));
        var approved = await Send(api, HttpMethod.Post, "/employee/role-assignment/" + assignmentId + "/approve", ready, "employee", null);
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);

        var team = JsonSerializer.Deserialize<JsonElement>(await (await Send(api, HttpMethod.Get, "/manager/team?mapped=true", manager, null)).Content.ReadAsStringAsync());
        Assert.Contains(team.EnumerateArray(), person => person.GetProperty("employeeId").GetString() == ready);
        Assert.DoesNotContain(team.EnumerateArray(), person => person.GetProperty("employeeId").GetString() == waiting);

        var skillId = await Text("SELECT skill_id::text FROM skill_language.skill WHERE public_code = $1", code);
        var adjusted = await Send(api, HttpMethod.Post, "/manager/team/" + ready + "/skills/" + skillId + "/adjust", manager, new { level = 4, reason = "Observed on the last project" });
        Assert.Equal(HttpStatusCode.OK, adjusted.StatusCode);
        Assert.Equal("adjusted", await Text("SELECT status FROM job_roles.employee_skill WHERE employee_id = $1", ready));

        await Execute("UPDATE job_roles.skill_profile SET status = 'done', completed_at = now() WHERE employee_id = $1", waiting);
        await Execute(
            "INSERT INTO job_roles.employee_skill (employee_id, skill_id, self_level, status) SELECT $1, skill_id, 2, 'pending' FROM skill_language.skill WHERE public_code = $2",
            waiting, code);
        var waitingAssign = await Send(api, HttpMethod.Post, "/manager/team/" + waiting + "/assign", manager, new { variantId, level = "Mid", track = "Alpha" });
        Assert.Equal(HttpStatusCode.OK, waitingAssign.StatusCode);
        var waitAssignmentId = Guid.Parse(await Text("SELECT assignment_id::text FROM job_roles.employee_role_assignment WHERE employee_id = $1 AND workflow_status = 'pending_employee'", waiting));
        var waitApproved = await Send(api, HttpMethod.Post, "/employee/role-assignment/" + waitAssignmentId + "/approve", waiting, "employee", null);
        Assert.Equal(HttpStatusCode.OK, waitApproved.StatusCode);
        var promoted = JsonSerializer.Deserialize<JsonElement>(await (await Send(api, HttpMethod.Get, "/manager/team?mapped=true", manager, null)).Content.ReadAsStringAsync());
        Assert.Contains(promoted.EnumerateArray(), person => person.GetProperty("employeeId").GetString() == waiting && person.GetProperty("official").GetBoolean());

        var existing = await Text("SELECT variant_version_id::text FROM job_roles.variant_version WHERE variant_id = $1 ORDER BY version_number DESC LIMIT 1", variantId);
        var versionId = string.IsNullOrEmpty(existing) ? Guid.NewGuid() : Guid.Parse(existing);
        if (string.IsNullOrEmpty(existing))
        {
            await Execute(
                """
                INSERT INTO job_roles.variant_version (variant_version_id, variant_id, version_number, status, effective_date, activated_by, activated_at, approved_by, approved_at)
                VALUES ($2, $1, 1, 'active', CURRENT_DATE, 'person-ld', now(), 'person-lead', now())
                """,
                variantId,
                versionId);
        }
        else
        {
            await Execute(
                """
                UPDATE job_roles.variant_version
                SET status = 'active', effective_date = CURRENT_DATE, activated_by = 'person-ld', activated_at = now(), approved_by = 'person-lead', approved_at = now()
                WHERE variant_version_id = $1
                """,
                versionId);
        }

        await Execute("UPDATE job_roles.role_variant SET active_version_id = $2, status = 'Active' WHERE variant_id = $1", variantId, versionId);
        var roles = _infrastructure.Api.Services.GetRequiredService<IJobRoles>();
        await roles.RetireVariantVersionAsync(versionId, "person-ld", CancellationToken.None);
        var unmapped = JsonSerializer.Deserialize<JsonElement>(await (await Send(api, HttpMethod.Get, "/manager/team?mapped=false", manager, null)).Content.ReadAsStringAsync());
        Assert.Contains(unmapped.EnumerateArray(), person => person.GetProperty("employeeId").GetString() == ready && person.GetProperty("roleRetired").GetBoolean());
        Assert.Equal(0, await Count("SELECT count(*) FROM job_roles.employee_role_assignment WHERE employee_id = $1 AND effective_to IS NULL", ready));
    }

    private object Role(string skill) => new
    {
        code = "RF-MGR-" + _suffix,
        name = "Manager role " + _suffix,
        summary = "Proof role",
        levels = new[] { new { level = "Junior", designationBand = "Associate" }, new { level = "Mid", designationBand = "Senior Associate" } },
        tracks = new[] { new { name = "Alpha" } },
        roleSkills = new[]
        {
            new { skillId = skill, track = "Alpha", isCore = true, choiceGroup = (string?)null, targets = new Dictionary<string, int> { ["Junior"] = 2, ["Mid"] = 3 } },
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
                notes = "Live for managers",
            },
        },
    };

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

    private Task<HttpResponseMessage> Send(HttpClient client, HttpMethod method, string path, string subjectId, object? body) =>
        Send(client, method, path, subjectId, "people_manager", body);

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
