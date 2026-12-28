using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace SkillHorizon.Learning.Assistant;

/// <summary>Compact role-readiness snapshot from <c>employee/home-timeline</c> — same source as Home and Learning Path.</summary>
public sealed record FactRoleReadiness(
    string RoleName,
    int DayCount,
    int WindowDays,
    decimal PctWindowUsed,
    bool IsOverdue,
    string StatusLabel,
    string BufferSummary,
    int ExpectedCleared,
    int ActualCleared,
    int ClearedGap,
    int ExpectedStarted,
    int ActualStarted,
    int StartedGap,
    int RetakePendingCount,
    int TotalSkills,
    int ClearedThisWeek,
    int ClearedLastWeek,
    int? BufferDays,
    int? ProjectedFinishDay,
    IReadOnlyList<FactRetakeSkill> Retakes,
    IReadOnlyList<FactUrgentSkill> UrgentSkills,
    FactNextSkill? Next);

public sealed record FactRetakeSkill(string SkillName, IReadOnlyList<string> MissedSubTopics, DateOnly? SoftRetakeStartDate, int? SoftRetakeStartDay);

public sealed record FactUrgentSkill(
    string SkillName,
    int TargetLevel,
    string PendingTrack,
    IReadOnlyList<string> MissedSubTopics,
    DateOnly? SoftRetakeStartDate,
    DateOnly? LatestStartDate);

public sealed record FactNextSkill(string SkillName, string ActionText, IReadOnlyList<string> MissedSubTopics);

public sealed record AssistantTimelineStrip(
    bool HasActiveRole,
    string? RoleName,
    int? CurrentDay,
    int? WindowDays,
    decimal? PercentConsumed,
    int? ClearedCount,
    int? ExpectedCleared,
    int? StartedCount,
    int? ExpectedStarted,
    int? RetakePendingCount,
    bool? IsOverdue,
    string? StatusLabel,
    string? BufferSummary);

public sealed class TimelineReader(HttpClient core)
{
    public async Task<FactRoleReadiness?> ReadAsync(Caller caller, CancellationToken cancellationToken)
    {
        using var request = caller.Request(HttpMethod.Get, "employee/home-timeline");
        using var response = await core.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            return null;
        var body = await response.Content.ReadFromJsonAsync<HomeTimelineBody>(FactJson.Options, cancellationToken).ConfigureAwait(false);
        if (body is null || !body.HasActiveRole || body.Timeline is null)
            return null;
        return Map(body.Timeline);
    }

    public static AssistantTimelineStrip? ToStrip(FactRoleReadiness? readiness) =>
        readiness is null
            ? new AssistantTimelineStrip(false, null, null, null, null, null, null, null, null, null, null, null, null)
            : new AssistantTimelineStrip(
                true,
                readiness.RoleName,
                readiness.DayCount,
                readiness.WindowDays,
                readiness.PctWindowUsed,
                readiness.ActualCleared,
                readiness.ExpectedCleared,
                readiness.ActualStarted,
                readiness.ExpectedStarted,
                readiness.RetakePendingCount,
                readiness.IsOverdue,
                readiness.StatusLabel,
                readiness.BufferSummary);

    private static FactRoleReadiness Map(TimelineBody timeline)
    {
        var role = timeline.Role!;
        var metrics = timeline.Metrics!;
        var weekly = timeline.WeeklyActivity!;
        var buffer = timeline.BufferForecast!;
        var retakes = (timeline.UrgentSkills ?? [])
            .Where(s => string.Equals(s.PendingTrack, "retake_pending", StringComparison.OrdinalIgnoreCase)
                        || (s.MissedSubTopics?.Length ?? 0) > 0)
            .Select(s => new FactRetakeSkill(s.SkillName ?? "", s.MissedSubTopics ?? [], s.SoftRetakeStartDate, null))
            .ToList();
        if (retakes.Count == 0 && metrics.RetakePendingCount > 0)
        {
            retakes = (timeline.UrgentSkills ?? [])
                .Take(metrics.RetakePendingCount)
                .Select(s => new FactRetakeSkill(s.SkillName ?? "", s.MissedSubTopics ?? [], s.SoftRetakeStartDate, null))
                .ToList();
        }

        var urgent = (timeline.UrgentSkills ?? []).Select(s => new FactUrgentSkill(
            s.SkillName ?? "",
            s.TargetLevel,
            s.PendingTrack ?? "",
            s.MissedSubTopics ?? [],
            s.SoftRetakeStartDate,
            s.LatestStartDate)).ToList();

        FactNextSkill? next = timeline.NextAction is { } action
            ? new FactNextSkill(action.SkillName ?? "", action.ActionText ?? "", action.MissedSubTopics ?? [])
            : null;

        return new FactRoleReadiness(
            role.RoleName ?? "Your role",
            role.DayCount,
            role.WindowDays,
            role.PctWindowUsed,
            role.IsOverdue,
            timeline.StatusSummary ?? "",
            buffer.MotivationSentence ?? "",
            metrics.ExpectedCleared,
            metrics.ActualCleared,
            metrics.ClearedGap,
            metrics.ExpectedStarted,
            metrics.ActualStarted,
            metrics.StartedGap,
            metrics.RetakePendingCount,
            metrics.TotalSkills,
            weekly.ClearedThisWeek,
            weekly.ClearedLastWeek,
            buffer.BufferDays,
            buffer.ProjectedFinishDay,
            retakes,
            urgent,
            next);
    }

    private sealed record HomeTimelineBody(
        [property: JsonPropertyName("hasActiveRole")] bool HasActiveRole,
        TimelineBody? Timeline);

    private sealed record TimelineBody(
        [property: JsonPropertyName("role")] RoleBody? Role,
        [property: JsonPropertyName("statusSummary")] string? StatusSummary,
        [property: JsonPropertyName("metrics")] MetricsBody? Metrics,
        [property: JsonPropertyName("nextAction")] NextBody? NextAction,
        [property: JsonPropertyName("urgentSkills")] UrgentBody[]? UrgentSkills,
        [property: JsonPropertyName("weeklyActivity")] WeeklyBody? WeeklyActivity,
        [property: JsonPropertyName("bufferForecast")] BufferBody? BufferForecast);

    private sealed record RoleBody(
        [property: JsonPropertyName("roleName")] string? RoleName,
        [property: JsonPropertyName("dayCount")] int DayCount,
        [property: JsonPropertyName("windowDays")] int WindowDays,
        [property: JsonPropertyName("pctWindowUsed")] decimal PctWindowUsed,
        [property: JsonPropertyName("isOverdue")] bool IsOverdue);

    private sealed record MetricsBody(
        [property: JsonPropertyName("expectedCleared")] int ExpectedCleared,
        [property: JsonPropertyName("actualCleared")] int ActualCleared,
        [property: JsonPropertyName("clearedGap")] int ClearedGap,
        [property: JsonPropertyName("expectedStarted")] int ExpectedStarted,
        [property: JsonPropertyName("actualStarted")] int ActualStarted,
        [property: JsonPropertyName("startedGap")] int StartedGap,
        [property: JsonPropertyName("retakePendingCount")] int RetakePendingCount,
        [property: JsonPropertyName("totalSkills")] int TotalSkills);

    private sealed record NextBody(
        [property: JsonPropertyName("skillName")] string? SkillName,
        [property: JsonPropertyName("actionText")] string? ActionText,
        [property: JsonPropertyName("missedSubTopics")] string[]? MissedSubTopics);

    private sealed record UrgentBody(
        [property: JsonPropertyName("skillName")] string? SkillName,
        [property: JsonPropertyName("targetLevel")] int TargetLevel,
        [property: JsonPropertyName("pendingTrack")] string? PendingTrack,
        [property: JsonPropertyName("missedSubTopics")] string[]? MissedSubTopics,
        [property: JsonPropertyName("softRetakeStartDate")] DateOnly? SoftRetakeStartDate,
        [property: JsonPropertyName("latestStartDate")] DateOnly? LatestStartDate);

    private sealed record WeeklyBody(
        [property: JsonPropertyName("clearedThisWeek")] int ClearedThisWeek,
        [property: JsonPropertyName("clearedLastWeek")] int ClearedLastWeek);

    private sealed record BufferBody(
        [property: JsonPropertyName("projectedFinishDay")] int? ProjectedFinishDay,
        [property: JsonPropertyName("bufferDays")] int? BufferDays,
        [property: JsonPropertyName("motivationSentence")] string? MotivationSentence);
}