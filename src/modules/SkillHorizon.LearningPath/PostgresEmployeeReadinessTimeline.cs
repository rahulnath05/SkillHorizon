using System.Text.Json;
using Npgsql;
using SkillHorizon.JobRoles;
using SkillHorizon.SkillAssessment;

namespace SkillHorizon.LearningPath;

public sealed class PostgresEmployeeReadinessTimeline(
    NpgsqlDataSource dataSource,
    IEmployeeSkillProgress employeeSkillProgress,
    IRoleSkillTargets roleSkillTargets) : IEmployeeHomeTimeline, IEmployeeRoleLearningPathList
{
    public Task<EmployeeHomeTimelineResponse> LoadHomeTimelineAsync(
        string employeeId,
        DateOnly asOf,
        DateTimeOffset? nowUtc,
        CancellationToken cancellationToken) =>
        LoadHomeAsync(employeeId, asOf, nowUtc, cancellationToken);

    public Task<EmployeeRoleLearningPathResponse> LoadRoleLearningPathAsync(
        string employeeId,
        DateOnly asOf,
        DateTimeOffset? nowUtc,
        CancellationToken cancellationToken) =>
        LoadLearningPathAsync(employeeId, asOf, nowUtc, cancellationToken);

    private async Task<EmployeeHomeTimelineResponse> LoadHomeAsync(
        string employeeId,
        DateOnly asOf,
        DateTimeOffset? nowUtc,
        CancellationToken cancellationToken)
    {
        var context = await BuildContextAsync(employeeId, asOf, nowUtc, cancellationToken).ConfigureAwait(false);
        if (context is null)
            return new EmployeeHomeTimelineResponse(false, null);

        var snapshot = context.Snapshot;
        var slippingCount = context.Skills.Count(s =>
            s.Status != RoleAssignmentSkillProgressStatus.Cleared
            && s.LatestStartDay is int d
            && d < snapshot.DayCount);

        var metrics = new EmployeeHomeTimelineMetrics(
            snapshot.ExpectedClearedToday,
            snapshot.ActualCleared,
            snapshot.ClearedGap,
            snapshot.ExpectedStartedToday,
            snapshot.ActualStarted,
            snapshot.StartedGap,
            snapshot.TakenCount,
            snapshot.RetakePendingCount,
            snapshot.TotalSkills);

        var checkpoints = snapshot.Checkpoints
            .Select(c => new EmployeeHomeTimelineCheckpointItem(
                c.CheckpointPercent,
                c.CheckpointDay,
                c.ExpectedCleared,
                c.ExpectedStarted))
            .ToList();

        var next = BuildNextAction(context);
        var urgent = snapshot.UrgentOpenSkills
            .Take(3)
            .Select(u => new EmployeeHomeTimelineUrgentSkill(
                u.SkillCode,
                u.SkillName,
                context.TargetByCode[u.SkillCode],
                EmployeeReadinessTimelineCopy.PendingTrack(
                    context.Skills.First(s => s.SkillCode == u.SkillCode).Status),
                u.MissedSubTopics,
                u.SoftRetakeStartBy,
                ToDate(context.Assignment.AssignedAt, u.LatestStartDay),
                u.LatestStartDay))
            .ToList();

        var weekly = snapshot.WeeklyActivity;
        var openByTrack = new EmployeeHomeTimelineOpenTrackBreakdown(
            snapshot.RetakePendingCount,
            context.Skills.Count(s => s.Status == RoleAssignmentSkillProgressStatus.BenchmarkLearning),
            context.Skills.Count(s => s.Status == RoleAssignmentSkillProgressStatus.AssessmentPending),
            context.Skills.Count(s => s.Status == RoleAssignmentSkillProgressStatus.NotStarted));

        var projectedDate = snapshot.BufferForecast.ProjectedFinishDay is int finishDay
            ? DateOnly.FromDateTime(context.Assignment.AssignedAt.UtcDateTime.Date.AddDays(finishDay))
            : (DateOnly?)null;

        var buffer = new EmployeeHomeTimelineBufferForecast(
            snapshot.BufferForecast.ProjectedFinishDay,
            projectedDate,
            snapshot.BufferForecast.BufferDaysBeforeDue,
            EmployeeReadinessTimelineCopy.Motivation(snapshot, context.Assignment.AssignedAt));

        return new EmployeeHomeTimelineResponse(
            true,
            new EmployeeHomeTimelinePayload(
                context.RoleHeader,
                EmployeeReadinessTimelineCopy.StatusSummary(snapshot),
                metrics,
                checkpoints,
                EmployeeReadinessTimelineCopy.SlippageReason(snapshot, slippingCount),
                next,
                urgent,
                new EmployeeHomeTimelineWeeklyActivity(
                    weekly.ClearedLast7Days,
                    weekly.ClearedPrior7Days,
                    weekly.AttemptsLast7Days,
                    weekly.AttemptsPrior7Days,
                    weekly.SkillsStartedLast7Days,
                    openByTrack),
                buffer));
    }

    private async Task<EmployeeRoleLearningPathResponse> LoadLearningPathAsync(
        string employeeId,
        DateOnly asOf,
        DateTimeOffset? nowUtc,
        CancellationToken cancellationToken)
    {
        var context = await BuildContextAsync(employeeId, asOf, nowUtc, cancellationToken).ConfigureAwait(false);
        if (context is null)
            return new EmployeeRoleLearningPathResponse(false, null);

        var dayCount = context.Snapshot.DayCount;
        var skills = context.Skills.Select(row =>
        {
            var target = context.TargetByCode[row.SkillCode];
            context.VerifiedByCode.TryGetValue(row.SkillCode, out var current);
            var isSlipping = row.Status != RoleAssignmentSkillProgressStatus.Cleared
                && row.LatestStartDay is int latest
                && latest < dayCount;
            return new EmployeeRoleLearningPathSkill(
                row.SkillCode,
                row.SkillName,
                current,
                target,
                row.Status,
                EmployeeReadinessTimelineCopy.WorkType(row.Status),
                EmployeeReadinessTimelineCopy.StatusLabel(row.Status),
                row.MissedSubTopics,
                ToDate(context.Assignment.AssignedAt, row.LatestStartDay),
                ToDate(context.Assignment.AssignedAt, row.SoftRetakeStartDay),
                row.LatestStartDay,
                isSlipping,
                context.CoreByCode.GetValueOrDefault(row.SkillCode));
        }).ToList();

        var filters = new EmployeeRoleLearningPathFilterCounts(
            AllOpen: skills.Count(s => s.Status != RoleAssignmentSkillProgressStatus.Cleared),
            RetakePending: skills.Count(s => s.Status == RoleAssignmentSkillProgressStatus.RetakePending),
            BenchmarkLearning: skills.Count(s => s.Status is RoleAssignmentSkillProgressStatus.BenchmarkLearning or RoleAssignmentSkillProgressStatus.NotStarted),
            AssessmentPending: skills.Count(s => s.Status == RoleAssignmentSkillProgressStatus.AssessmentPending),
            Cleared: skills.Count(s => s.Status == RoleAssignmentSkillProgressStatus.Cleared));

        var alerts = skills
            .Where(s => s.Status == RoleAssignmentSkillProgressStatus.RetakePending || s.IsSlipping)
            .Select(s => new EmployeeRoleLearningPathAlert(
                s.SkillCode,
                s.SkillName,
                s.Status == RoleAssignmentSkillProgressStatus.RetakePending ? "retake_pending" : "slippage",
                s.Status == RoleAssignmentSkillProgressStatus.RetakePending
                    ? "Review missed topics and retake when ready."
                    : $"Latest start day was {s.LatestStartDay}; still open on day {dayCount}."))
            .ToList();

        return new EmployeeRoleLearningPathResponse(
            true,
            new EmployeeRoleLearningPathPayload(context.RoleHeader, skills, filters, alerts));
    }

    private static EmployeeHomeTimelineNextAction? BuildNextAction(ReadinessContext context)
    {
        var urgent = context.Snapshot.UrgentOpenSkills.FirstOrDefault();
        if (urgent is null)
            return null;

        context.VerifiedByCode.TryGetValue(urgent.SkillCode, out var current);
        var target = context.TargetByCode[urgent.SkillCode];
        var row = context.Skills.First(s => s.SkillCode == urgent.SkillCode);
        var actionText = row.Status switch
        {
            RoleAssignmentSkillProgressStatus.RetakePending =>
                "Review missed topics, then retake when ready (no cool-down).",
            RoleAssignmentSkillProgressStatus.AssessmentPending =>
                "Take or continue the assessment for this skill.",
            RoleAssignmentSkillProgressStatus.BenchmarkLearning =>
                "Complete benchmark learning, then take the assessment.",
            _ => "Start benchmark learning and plan the assessment."
        };

        return new EmployeeHomeTimelineNextAction(
            urgent.SkillCode,
            urgent.SkillName,
            current,
            target,
            actionText,
            urgent.MissedSubTopics,
            urgent.SoftRetakeStartBy,
            urgent.SoftRetakeStartDay,
            urgent.LatestStartDay);
    }

    private async Task<ReadinessContext?> BuildContextAsync(
        string employeeId,
        DateOnly asOf,
        DateTimeOffset? nowUtc,
        CancellationToken cancellationToken)
    {
        var now = nowUtc ?? DateTimeOffset.UtcNow;
        try
        {
            await employeeSkillProgress.SyncFromCurrentRoleAsync(employeeId, asOf, "primary", cancellationToken)
                .ConfigureAwait(false);
            var targets = await roleSkillTargets.ListForEmployeeAsync(employeeId, asOf, "primary", cancellationToken)
                .ConfigureAwait(false);
            var assignment = await LoadAssignmentAsync(targets.AssignmentId, cancellationToken).ConfigureAwait(false);
            if (assignment is null)
                return null;

            var targetByCode = targets.Skills.ToDictionary(s => s.SkillCode, s => s.TargetLevel);
            var coreByCode = targets.Skills.ToDictionary(s => s.SkillCode, s => s.IsCore);
            var verifiedByCode = await LoadVerifiedLevelsAsync(employeeId, cancellationToken).ConfigureAwait(false);
            var progressRows = await LoadProgressRowsAsync(targets.AssignmentId, cancellationToken).ConfigureAwait(false);
            var events = await LoadAssessmentEventsAsync(employeeId, targets.AssignmentId, targetByCode, cancellationToken)
                .ConfigureAwait(false);

            var timelineAssignment = new RoleReadinessTimelineAssignment(
                assignment.AssignedAt,
                assignment.DueAt,
                assignment.WindowDays);
            var snapshot = TimelineService.Build(timelineAssignment, progressRows, events, now);
            var roleHeader = new EmployeeHomeTimelineRoleHeader(
                $"{assignment.RoleName} ({assignment.LevelCode})",
                assignment.AssignedAt,
                assignment.DueAt,
                assignment.WindowDays,
                snapshot.DayCount,
                snapshot.DaysLeft,
                snapshot.PctWindowUsed,
                snapshot.IsOverdue,
                new EmployeeHomeTimelineRetakePolicy(0));

            return new ReadinessContext(
                timelineAssignment,
                roleHeader,
                snapshot,
                progressRows,
                targetByCode,
                coreByCode,
                verifiedByCode);
        }
        catch (SkillAssessmentException exception) when (exception.Code is "no_assignment")
        {
            return null;
        }
    }

    private async Task<ActiveAssignmentRow?> LoadAssignmentAsync(Guid assignmentId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT a.assigned_at, a.due_at, v.readiness_window_days, f.name, lv.level_code
            FROM job_roles.employee_role_assignment a
            JOIN job_roles.role_variant v ON v.variant_id = a.variant_id
            JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
            JOIN job_roles.role_level lv ON lv.role_level_id = a.role_level_id
            WHERE a.assignment_id = $1
            """,
            connection);
        command.Parameters.AddWithValue(assignmentId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new ActiveAssignmentRow(
            reader.GetFieldValue<DateTimeOffset>(0),
            reader.GetFieldValue<DateTimeOffset>(1),
            reader.GetInt32(2),
            reader.GetString(3),
            reader.GetString(4));
    }

    private async Task<IReadOnlyList<RoleReadinessSkillProgressRow>> LoadProgressRowsAsync(
        Guid assignmentId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT p.skill_code, s.display_name, p.status, p.started_at, p.cleared_at, p.last_failed_at,
                   p.latest_start_day, p.soft_retake_start_day, p.missed_sub_topics::text, p.sort_order
            FROM job_roles.role_assignment_skill_progress p
            JOIN skill_language.skill s ON s.skill_id = p.skill_id
            WHERE p.assignment_id = $1
            ORDER BY p.sort_order, p.skill_code
            """,
            connection);
        command.Parameters.AddWithValue(assignmentId);
        var rows = new List<RoleReadinessSkillProgressRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new RoleReadinessSkillProgressRow(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetFieldValue<DateTimeOffset>(3),
                reader.IsDBNull(4) ? null : reader.GetFieldValue<DateTimeOffset>(4),
                reader.IsDBNull(5) ? null : reader.GetFieldValue<DateTimeOffset>(5),
                reader.IsDBNull(6) ? null : reader.GetInt32(6),
                reader.IsDBNull(7) ? null : reader.GetInt32(7),
                ReadMissedSubTopics(reader.GetString(8)),
                reader.GetInt32(9)));
        }

        return rows;
    }

    private static IReadOnlyList<string> ReadMissedSubTopics(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json == "[]")
            return [];
        try
        {
            return JsonSerializer.Deserialize<string[]>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private async Task<Dictionary<string, int>> LoadVerifiedLevelsAsync(
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT skill_id, verified_level
            FROM skill_bank.employee_skill_progress
            WHERE employee_id = $1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            map[reader.GetString(0)] = reader.GetInt16(1);
        return map;
    }

    private async Task<IReadOnlyList<RoleReadinessAssessmentEvent>> LoadAssessmentEventsAsync(
        string employeeId,
        Guid assignmentId,
        IReadOnlyDictionary<string, int> targetByCode,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT s.skill_id, COALESCE(s.ended_at, s.started_at), s.verified_level
            FROM skill_bank.assessment_session s
            WHERE s.employee_id = $1
              AND s.assignment_id = $2
              AND s.status = 'completed'
              AND s.verified_level IS NOT NULL
            ORDER BY COALESCE(s.ended_at, s.started_at)
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(assignmentId);
        var list = new List<RoleReadinessAssessmentEvent>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var code = reader.GetString(0);
            var at = reader.GetFieldValue<DateTimeOffset>(1);
            var verified = reader.GetInt16(2);
            var target = targetByCode.GetValueOrDefault(code, verified);
            list.Add(new RoleReadinessAssessmentEvent(code, at, verified >= target));
        }

        return list;
    }

    private static DateOnly? ToDate(DateTimeOffset assignedAt, int? dayOffset) =>
        dayOffset is null ? null : DateOnly.FromDateTime(assignedAt.UtcDateTime.Date.AddDays(dayOffset.Value));

    private sealed record ActiveAssignmentRow(
        DateTimeOffset AssignedAt,
        DateTimeOffset DueAt,
        int WindowDays,
        string RoleName,
        string LevelCode);

    private sealed record ReadinessContext(
        RoleReadinessTimelineAssignment Assignment,
        EmployeeHomeTimelineRoleHeader RoleHeader,
        RoleReadinessTimelineSnapshot Snapshot,
        IReadOnlyList<RoleReadinessSkillProgressRow> Skills,
        IReadOnlyDictionary<string, int> TargetByCode,
        IReadOnlyDictionary<string, bool> CoreByCode,
        IReadOnlyDictionary<string, int> VerifiedByCode);
}