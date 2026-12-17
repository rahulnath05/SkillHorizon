using Npgsql;

namespace SkillHorizon.SkillAssessment;

public sealed class PostgresAssessmentSessionResultView(
    NpgsqlDataSource dataSource,
    IRoleSkillTargets roleSkillTargets) : IAssessmentSessionResultView
{
    public async Task<AssessmentSessionResultScreen> LoadAsync(
        long sessionId,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);

        var session = await LoadSessionAsync(connection, sessionId, employeeId, cancellationToken).ConfigureAwait(false);
        if (session is null)
            throw new SkillAssessmentException(404, "session_not_found", "That sitting was not found.");
        if (!string.Equals(session.Status, "completed", StringComparison.Ordinal))
            throw new SkillAssessmentException(409, "session_not_complete", "That sitting has not finished yet.");

        var displayName = await LoadDisplayNameAsync(connection, employeeId, cancellationToken).ConfigureAwait(false);
        var skillName = await LoadSkillNameAsync(connection, session.SkillCode, cancellationToken).ConfigureAwait(false);
        string? roleTitle = null;
        try
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var assignment = await roleSkillTargets.ListForEmployeeAsync(employeeId, today, "primary", cancellationToken)
                .ConfigureAwait(false);
            roleTitle = $"{assignment.RoleName} ({assignment.LevelCode})";
        }
        catch (SkillAssessmentException)
        {
            // Employee may have no role assignment in tests.
        }

        var progress = await LoadProgressAsync(connection, employeeId, session.SkillCode, cancellationToken).ConfigureAwait(false);
        var targetLevel = progress?.TargetLevel ?? session.StartLevel;
        var verified = session.VerifiedLevel ?? progress?.VerifiedLevel ?? 0;
        var gap = Math.Max(0, targetLevel - verified);
        var status = progress?.Status ?? ProgressStatus.Gap;

        var attempts = await LoadAttemptsAsync(connection, sessionId, cancellationToken).ConfigureAwait(false);
        var passMark = attempts.Count > 0 ? attempts[0].PassMarkPercent : (short)70;
        var levels = BuildLevelRows(attempts);

        var l5Pending = await HasL5PendingGradingAsync(connection, sessionId, cancellationToken).ConfigureAwait(false);
        var retakeFailed = string.Equals(session.Kind, "retake", StringComparison.Ordinal)
            && attempts.Any(row => row.Outcome == "failed");

        var missedIds = progress?.MissedSubTopicIds ?? [];
        var firstFailed = attempts.FirstOrDefault(row => row.Outcome == "failed");
        var focusLevel = firstFailed?.LevelTested;
        var focusAreas = firstFailed is not null && missedIds.Length > 0
            ? await LoadFocusNamesAsync(connection, missedIds, cancellationToken).ConfigureAwait(false)
            : [];

        var learningLevel = focusLevel ?? (gap > 0 ? Math.Min(verified + 1, targetLevel) : targetLevel);
        if (learningLevel < 1)
            learningLevel = 1;

        var stepId = await FindLearningStepAsync(connection, employeeId, session.SkillCode, learningLevel, cancellationToken)
            .ConfigureAwait(false);

        var benchmarkRows = await LoadBenchmarkInputsAsync(connection, employeeId, cancellationToken).ConfigureAwait(false);
        var benchmarkAchieved = EmployeeSkillGapRules.BenchmarkAchieved(benchmarkRows);
        var coreAssessable = benchmarkRows.Count(row => row.IsCore && !string.Equals(row.Status, ProgressStatus.NotAssessable, StringComparison.Ordinal));
        var coreAtTarget = benchmarkRows.Count(row =>
            row.IsCore
            && !string.Equals(row.Status, ProgressStatus.NotAssessable, StringComparison.Ordinal)
            && row.VerifiedLevel >= row.TargetLevel);

        var benchmarkJustAchieved = benchmarkAchieved
            && progress is not null
            && progress.IsCore
            && progress.LastSessionId == sessionId
            && verified >= targetLevel
            && coreAtTarget == coreAssessable
            && coreAssessable > 0;

        return new AssessmentSessionResultScreen(
            sessionId,
            session.Kind,
            session.SkillCode,
            skillName,
            displayName,
            roleTitle,
            targetLevel,
            verified,
            retakeFailed ? verified : null,
            gap,
            status,
            RetakeFailedKeepsLevel: retakeFailed,
            l5Pending,
            true,
            benchmarkAchieved,
            benchmarkJustAchieved,
            coreAtTarget,
            coreAssessable,
            progress?.CooldownUntil,
            passMark,
            levels,
            focusAreas,
            learningLevel,
            stepId);
    }

    private static async Task<SessionRow?> LoadSessionAsync(
        NpgsqlConnection connection,
        long sessionId,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT skill_id, kind, status, start_level, verified_level
            FROM skill_bank.assessment_session
            WHERE id = $1 AND employee_id = $2
            """,
            connection);
        command.Parameters.AddWithValue(sessionId);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new SessionRow(
            reader.GetString(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetInt16(3),
            reader.IsDBNull(4) ? null : reader.GetInt16(4));
    }

    private sealed record SessionRow(
        string SkillCode,
        string Kind,
        string Status,
        short StartLevel,
        short? VerifiedLevel);

    private sealed record ProgressRow(
        int TargetLevel,
        int VerifiedLevel,
        string Status,
        bool IsCore,
        long? LastSessionId,
        DateTimeOffset? CooldownUntil,
        string[] MissedSubTopicIds);

    private static async Task<ProgressRow?> LoadProgressAsync(
        NpgsqlConnection connection,
        string employeeId,
        string skillCode,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT target_level, verified_level, status, is_core, last_session_id, cooldown_until, missed_sub_topic_ids
            FROM skill_bank.employee_skill_progress
            WHERE employee_id = $1 AND skill_id = $2
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(skillCode);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new ProgressRow(
            reader.GetInt16(0),
            reader.GetInt16(1),
            reader.GetString(2),
            reader.GetBoolean(3),
            reader.IsDBNull(4) ? null : reader.GetInt64(4),
            reader.IsDBNull(5) ? null : reader.GetFieldValue<DateTimeOffset>(5),
            reader.IsDBNull(6) ? [] : reader.GetFieldValue<string[]>(6));
    }

    private sealed record AttemptRow(
        short LevelTested,
        short QuestionCount,
        short PassMarkPercent,
        decimal? ScorePercent,
        string Outcome,
        bool PendingGrading);

    private static async Task<List<AttemptRow>> LoadAttemptsAsync(
        NpgsqlConnection connection,
        long sessionId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT a.level_tested, b.question_count, b.pass_mark_percent, a.score_percent, a.outcome,
                   EXISTS (
                     SELECT 1 FROM skill_bank.question_exposure e
                     WHERE e.attempt_id = a.id AND e.grading_status = 'pending'
                   )
            FROM skill_bank.assessment_attempt a
            INNER JOIN skill_bank.test_blueprint b ON b.id = a.blueprint_id
            WHERE a.session_id = $1 AND a.outcome IN ('passed', 'failed', 'in_progress')
            ORDER BY a.started_at, a.id
            """,
            connection);
        command.Parameters.AddWithValue(sessionId);
        var list = new List<AttemptRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            list.Add(new AttemptRow(
                reader.GetInt16(0),
                reader.GetInt16(1),
                reader.GetInt16(2),
                reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                reader.GetString(4),
                reader.GetBoolean(5)));
        }

        return list;
    }

    private static List<AssessmentSessionLevelResultRow> BuildLevelRows(IReadOnlyList<AttemptRow> attempts)
    {
        return attempts
            .Select(row =>
            {
                var pending = row.PendingGrading || string.Equals(row.Outcome, "in_progress", StringComparison.Ordinal);
                int? correct = row.ScorePercent is decimal score
                    ? (int)Math.Round(score / 100m * row.QuestionCount, MidpointRounding.AwayFromZero)
                    : null;
                bool? passed = pending
                    ? null
                    : string.Equals(row.Outcome, "passed", StringComparison.Ordinal);
                return new AssessmentSessionLevelResultRow(
                    row.LevelTested,
                    pending ? null : correct,
                    row.QuestionCount,
                    row.ScorePercent,
                    passed,
                    pending);
            })
            .ToList();
    }

    private static async Task<bool> HasL5PendingGradingAsync(
        NpgsqlConnection connection,
        long sessionId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT EXISTS (
              SELECT 1
              FROM skill_bank.assessment_attempt a
              INNER JOIN skill_bank.question_exposure e ON e.attempt_id = a.id
              WHERE a.session_id = $1
                AND a.level_tested = 5
                AND e.grading_status = 'pending')
            """,
            connection);
        command.Parameters.AddWithValue(sessionId);
        return (bool)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
    }

    private static async Task<IReadOnlyList<AssessmentSessionFocusArea>> LoadFocusNamesAsync(
        NpgsqlConnection connection,
        string[] ids,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT id, name
            FROM skill_bank.sub_topic
            WHERE id = ANY($1)
            ORDER BY name
            """,
            connection);
        command.Parameters.AddWithValue(ids);
        var list = new List<AssessmentSessionFocusArea>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            list.Add(new AssessmentSessionFocusArea(reader.GetString(0), reader.GetString(1)));
        return list;
    }

    private static async Task<Guid?> FindLearningStepAsync(
        NpgsqlConnection connection,
        string employeeId,
        string skillCode,
        int level,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT s.id
            FROM skill_bank.learning_path_step s
            INNER JOIN skill_bank.learning_path p ON p.id = s.learning_path_id
            WHERE p.employee_id = $1 AND s.skill_id = $2 AND s.to_level = $3
            ORDER BY s.step_order
            LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(skillCode);
        command.Parameters.AddWithValue((short)level);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is Guid id ? id : null;
    }

    private static async Task<List<SkillGapInput>> LoadBenchmarkInputsAsync(
        NpgsqlConnection connection,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT skill_id, target_level, verified_level, is_core, choice_group_label, status
            FROM skill_bank.employee_skill_progress
            WHERE employee_id = $1 AND assignment_id IS NOT NULL
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        var list = new List<SkillGapInput>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            list.Add(new SkillGapInput(
                reader.GetString(0),
                reader.GetInt16(1),
                reader.GetInt16(2),
                reader.GetBoolean(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetString(5)));
        }

        return list;
    }

    private static async Task<string> LoadDisplayNameAsync(
        NpgsqlConnection connection,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT display_name FROM workforce.person WHERE employee_id = $1",
            connection);
        command.Parameters.AddWithValue(employeeId);
        return (await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false)) as string ?? employeeId;
    }

    private static async Task<string> LoadSkillNameAsync(
        NpgsqlConnection connection,
        string skillCode,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT display_name FROM skill_language.skill WHERE public_code = $1",
            connection);
        command.Parameters.AddWithValue(skillCode);
        return (await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false)) as string ?? skillCode;
    }
}