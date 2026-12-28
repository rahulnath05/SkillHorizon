using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;

namespace SkillHorizon.Learning.Assistant;

// ADR-019. Everything the assistant may say about a person is in this sheet.
// It is read from the stores for the signed-in person only. It holds no item text,
// no answer keys, no rubrics and nobody else's record.
public sealed record FactSheet(
    string SubjectId,
    DateOnly Today,
    IReadOnlyList<FactSkill> Skills,
    FactSitting? Sitting,
    FactResult? Result,
    FactPath? Path,
    FactRecord? Record = null,
    FactRoleReadiness? RoleReadiness = null);

// Where the facts came from: the HR feed row and the role profile the person is measured against.
// Either can be missing; the assistant says so instead of filling the gap.
public sealed record FactRecord(FactHr? Hr, FactRole? Role);

public sealed record FactHr(string CountryCode, string EmploymentStatus, bool HasManager, DateTimeOffset? JoinedAt, DateTimeOffset ProjectedAt);

public sealed record FactRole(string ProfileName, IReadOnlyList<FactTarget> Targets);

public sealed record FactTarget(string SkillCode, string SkillName, int TargetRank, string TargetName);

public sealed record FactSkill(string SkillCode, string SkillName, int CurrentRank, string CurrentName, int TargetRank, string TargetName);

public sealed record FactSitting(Guid SittingId, string Status, int AreasDone, int AreaCount, DateTimeOffset OpenedAt);

public sealed record FactResult(Guid ResultId, DateTimeOffset SealedAt, IReadOnlyList<FactSealedSkill> Skills);

public sealed record FactSealedSkill(string SkillCode, string SkillName, bool Measured, int Rank, string LevelName, int QuestionsUsed);

public sealed record FactPath(Guid PathId, DateTimeOffset CreatedAt, IReadOnlyList<FactStep> Steps);

public sealed record FactStep(Guid StepId, string Title, string? SkillCode, string Status, DateOnly? DueOn, bool EvidenceAdded, bool Validated);

public static class FactJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Write(FactSheet facts) => JsonSerializer.Serialize(facts, Options);

    public static FactSheet? Read(string? json) =>
        string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<FactSheet>(json, Options);
}

public sealed class FactReader
{
    private readonly NpgsqlDataSource _assessment;
    private readonly NpgsqlDataSource _progress;
    private readonly HttpClient _core;
    private readonly TimelineReader _timeline;

    public FactReader(NpgsqlDataSource assessment, NpgsqlDataSource progress, HttpClient core, TimelineReader timeline)
    {
        _assessment = assessment;
        _progress = progress;
        _core = core;
        _timeline = timeline;
    }

    public async Task<string> SubjectAsync(Caller caller, CancellationToken cancellationToken)
    {
        using var request = caller.Request(HttpMethod.Get, "employee/subject");
        using var response = await _core.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw new UnauthorizedAccessException("This conversation is refused for the active workspace.");
        var body = await response.Content.ReadFromJsonAsync<SubjectBody>(FactJson.Options, cancellationToken).ConfigureAwait(false);
        if (body is null || string.IsNullOrWhiteSpace(body.SubjectId))
            throw new UnauthorizedAccessException("This conversation is refused for the active workspace.");
        return body.SubjectId;
    }

    public async Task<FactSheet> ReadAsync(Caller caller, string subjectId, DateOnly today, CancellationToken cancellationToken)
    {
        var skills = await SkillsAsync(caller, cancellationToken).ConfigureAwait(false);
        var record = await RecordAsync(caller, cancellationToken).ConfigureAwait(false);
        // Before a first result, core holds no skill levels; the role profile still holds the targets.
        if (skills.Count == 0 && record?.Role is { Targets.Count: > 0 } role)
            skills = role.Targets.Select(target => new FactSkill(target.SkillCode, target.SkillName, 0, "", target.TargetRank, target.TargetName)).ToList();
        var sitting = await SittingAsync(subjectId, cancellationToken).ConfigureAwait(false);
        var result = await ResultAsync(subjectId, cancellationToken).ConfigureAwait(false);
        var path = await PathAsync(subjectId, cancellationToken).ConfigureAwait(false);
        var roleReadiness = await _timeline.ReadAsync(caller, cancellationToken).ConfigureAwait(false);
        return new FactSheet(subjectId, today, skills, sitting, result, path, record, roleReadiness);
    }

    // A missing or refused record is not an error: the briefing says the source was not read.
    private async Task<FactRecord?> RecordAsync(Caller caller, CancellationToken cancellationToken)
    {
        using var request = caller.Request(HttpMethod.Get, "employee/record");
        using var response = await _core.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            return null;
        var body = await response.Content.ReadFromJsonAsync<RecordBody>(FactJson.Options, cancellationToken).ConfigureAwait(false);
        if (body is null)
            return null;
        var hr = body.Hr is { } row ? new FactHr(row.CountryCode, row.EmploymentStatus, row.HasManager, row.JoinedAt, row.ProjectedAt) : null;
        var role = body.Role is { } profile
            ? new FactRole(profile.ProfileName, (profile.Targets ?? []).Select(target => new FactTarget(target.SkillCode, target.SkillName, target.TargetRank, target.TargetName)).ToList())
            : null;
        return new FactRecord(hr, role);
    }

    private async Task<IReadOnlyList<FactSkill>> SkillsAsync(Caller caller, CancellationToken cancellationToken)
    {
        using var request = caller.Request(HttpMethod.Get, "employee/skills");
        using var response = await _core.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException("Your skills could not be read.");
        var body = await response.Content.ReadFromJsonAsync<SkillsBody>(FactJson.Options, cancellationToken).ConfigureAwait(false);
        return body?.Skills ?? [];
    }

    private async Task<FactSitting?> SittingAsync(string subjectId, CancellationToken cancellationToken)
    {
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT sitting.sitting_id, sitting.status, sitting.opened_at,
                   (SELECT count(*)::int FROM assessment.skill_estimate AS area WHERE area.sitting_id = sitting.sitting_id AND area.done),
                   (SELECT count(*)::int FROM assessment.skill_estimate AS area WHERE area.sitting_id = sitting.sitting_id)
            FROM assessment.sitting AS sitting
            WHERE sitting.subject_id = $1 AND sitting.status = 'open'
              AND EXISTS (SELECT 1 FROM assessment.skill_estimate AS any_area WHERE any_area.sitting_id = sitting.sitting_id)
            ORDER BY sitting.opened_at DESC
            LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue(subjectId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new FactSitting(reader.GetGuid(0), reader.GetString(1), reader.GetInt32(3), reader.GetInt32(4), Time(reader.GetValue(2)));
    }

    private async Task<FactResult?> ResultAsync(string subjectId, CancellationToken cancellationToken)
    {
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        Guid resultId;
        DateTimeOffset sealedAt;
        await using (var latest = new NpgsqlCommand(
            "SELECT result_id, sealed_at FROM assessment.sealed_result WHERE subject_id = $1 ORDER BY sealed_at DESC LIMIT 1",
            connection))
        {
            latest.Parameters.AddWithValue(subjectId);
            await using var reader = await latest.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                return null;
            resultId = reader.GetGuid(0);
            sealedAt = Time(reader.GetValue(1));
        }

        var skills = new List<FactSealedSkill>();
        await using var command = new NpgsqlCommand(
            """
            SELECT skill_code, skill_name, measured, proficiency_rank, proficiency_name, COALESCE(items_used, 0)
            FROM assessment.sealed_proficiency
            WHERE result_id = $1
            ORDER BY skill_name
            """,
            connection);
        command.Parameters.AddWithValue(resultId);
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                skills.Add(new FactSealedSkill(reader.GetString(0), reader.GetString(1), reader.GetBoolean(2), reader.GetInt32(3), reader.GetString(4), reader.GetInt32(5)));
        }

        return new FactResult(resultId, sealedAt, skills);
    }

    private async Task<FactPath?> PathAsync(string subjectId, CancellationToken cancellationToken)
    {
        await using var connection = await _progress.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        Guid pathId;
        DateTimeOffset createdAt;
        await using (var latest = new NpgsqlCommand(
            "SELECT path_id, created_at FROM progress.path WHERE subject_id = $1 ORDER BY created_at DESC LIMIT 1",
            connection))
        {
            latest.Parameters.AddWithValue(subjectId);
            await using var reader = await latest.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                return null;
            pathId = reader.GetGuid(0);
            createdAt = Time(reader.GetValue(1));
        }

        var steps = new List<FactStep>();
        await using var command = new NpgsqlCommand(
            """
            SELECT step.step_id, step.title, step.skill_code, step.status, step.due_on,
                   EXISTS (SELECT 1 FROM progress.evidence AS evidence WHERE evidence.step_id = step.step_id),
                   EXISTS (SELECT 1 FROM progress.validation AS validation WHERE validation.step_id = step.step_id)
            FROM progress.step AS step
            WHERE step.path_id = $1 AND step.subject_id = $2
            ORDER BY step.due_on NULLS LAST, step.title
            """,
            connection);
        command.Parameters.AddWithValue(pathId);
        command.Parameters.AddWithValue(subjectId);
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                steps.Add(new FactStep(
                    reader.GetGuid(0),
                    reader.GetString(1),
                    reader.IsDBNull(2) ? null : reader.GetString(2),
                    reader.GetString(3),
                    reader.IsDBNull(4) ? null : DateOnly.FromDateTime(reader.GetDateTime(4)),
                    reader.GetBoolean(5),
                    reader.GetBoolean(6)));
            }
        }

        return new FactPath(pathId, createdAt, steps);
    }

    private static DateTimeOffset Time(object value) => value switch
    {
        DateTimeOffset offset => offset,
        DateTime time => new DateTimeOffset(DateTime.SpecifyKind(time, time.Kind == DateTimeKind.Unspecified ? DateTimeKind.Utc : time.Kind)),
        _ => throw new InvalidOperationException("A timestamp could not be read.")
    };

    private sealed record SubjectBody(string SubjectId);

    private sealed record SkillsBody(FactSkill[]? Skills);

    private sealed record RecordBody(HrBody? Hr, RoleBody? Role);

    private sealed record HrBody(string CountryCode, string EmploymentStatus, bool HasManager, DateTimeOffset? JoinedAt, DateTimeOffset ProjectedAt);

    private sealed record RoleBody(string ProfileName, TargetBody[]? Targets);

    private sealed record TargetBody(string SkillCode, string SkillName, int TargetRank, string TargetName);
}

// The signed-in person's call, passed through to core unchanged.
public sealed record Caller(string Bearer, string Workspace, string Correlation)
{
    public HttpRequestMessage Request(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Bearer);
        request.Headers.TryAddWithoutValidation("X-Active-Workspace", Workspace);
        if (!string.IsNullOrWhiteSpace(Correlation))
            request.Headers.TryAddWithoutValidation("X-Correlation-Id", Correlation);
        return request;
    }
}
