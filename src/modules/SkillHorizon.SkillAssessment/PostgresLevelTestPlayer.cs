using Npgsql;

namespace SkillHorizon.SkillAssessment;

public sealed class PostgresLevelTestPlayer(NpgsqlDataSource dataSource) : ILevelTestPlayer
{
    public async Task<LevelTestScreenView> LoadAsync(
        long sessionId,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var session = await LoadSessionRowAsync(connection, sessionId, employeeId, cancellationToken).ConfigureAwait(false);
        var skillName = await LoadSkillNameAsync(connection, session.SkillId, cancellationToken).ConfigureAwait(false);
        var attempts = await LoadAttemptsAsync(connection, sessionId, cancellationToken).ConfigureAwait(false);

        if (!string.Equals(session.Status, "in_progress", StringComparison.Ordinal))
        {
            return new LevelTestScreenView(
                sessionId,
                session.SkillId,
                skillName,
                session.Status,
                PostgresAssessmentIntro.MaxLevelsPerSitting,
                session.VerifiedLevel,
                null,
                null);
        }

        var active = attempts.FirstOrDefault(row => string.Equals(row.Outcome, "in_progress", StringComparison.Ordinal));
        if (active is not null)
        {
            var attemptView = await BuildActiveAttemptAsync(
                connection,
                sessionId,
                active,
                attempts.Count(row => !string.Equals(row.Outcome, "in_progress", StringComparison.Ordinal)) + 1,
                cancellationToken).ConfigureAwait(false);
            return new LevelTestScreenView(
                sessionId,
                session.SkillId,
                skillName,
                session.Status,
                PostgresAssessmentIntro.MaxLevelsPerSitting,
                null,
                attemptView,
                null);
        }

        var completed = attempts.Where(row => row.Outcome is "passed" or "failed").OrderBy(row => row.StartedAt).ToList();
        if (completed.Count == 0)
        {
            return new LevelTestScreenView(
                sessionId,
                session.SkillId,
                skillName,
                session.Status,
                PostgresAssessmentIntro.MaxLevelsPerSitting,
                null,
                null,
                null);
        }

        var last = completed[^1];
        var passed = string.Equals(last.Outcome, "passed", StringComparison.Ordinal);
        var levelTests = completed.Select(row => new LevelTestResult(row.LevelTested, string.Equals(row.Outcome, "passed", StringComparison.Ordinal))).ToList();
        var kind = string.Equals(session.Kind, "retake", StringComparison.Ordinal) ? SessionKind.Retake : SessionKind.Initial;
        var (stop, _) = AdaptiveSittingRules.ShouldStop(levelTests);
        if (kind == SessionKind.Retake)
            stop = true;

        if (stop)
        {
            return new LevelTestScreenView(
                sessionId,
                session.SkillId,
                skillName,
                "completed",
                PostgresAssessmentIntro.MaxLevelsPerSitting,
                session.VerifiedLevel,
                null,
                null);
        }

        var nextLevel = AdaptiveSittingRules.NextLevelAfter(last.LevelTested, passed)
                        ?? throw new SkillAssessmentException(409, "session_state", "The sitting cannot continue.");
        var blueprint = await LoadBlueprintSummaryAsync(connection, session.SkillId, nextLevel, cancellationToken).ConfigureAwait(false);
        var between = new LevelTestBetweenLevelsView(
            last.LevelTested,
            nextLevel,
            blueprint.QuestionCount,
            blueprint.Minutes,
            skillName,
            completed.Count);
        return new LevelTestScreenView(
            sessionId,
            session.SkillId,
            skillName,
            session.Status,
            PostgresAssessmentIntro.MaxLevelsPerSitting,
            null,
            null,
            between);
    }

    public async Task SaveAnswerAsync(
        long sessionId,
        long exposureId,
        string employeeId,
        SaveLevelTestAnswerBody body,
        CancellationToken cancellationToken)
    {
        var selected = body.SelectedOptionIds ?? [];
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        await EnsureExposureEditableAsync(connection, transaction, sessionId, exposureId, employeeId, cancellationToken)
            .ConfigureAwait(false);

        await using var command = new NpgsqlCommand(
            """
            UPDATE skill_bank.question_exposure
            SET selected_option_ids = $2,
                justification_text = $3,
                answered_at = CASE WHEN cardinality($2) > 0 OR $3 IS NOT NULL THEN COALESCE(answered_at, now()) ELSE NULL END
            WHERE id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(exposureId);
        command.Parameters.AddWithValue(selected.ToArray());
        command.Parameters.Add(new NpgsqlParameter
        {
            NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.Text,
            Value = string.IsNullOrWhiteSpace(body.JustificationText) ? DBNull.Value : body.JustificationText.Trim(),
        });
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task AbandonSessionAsync(long sessionId, string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            UPDATE skill_bank.assessment_session
            SET status = 'abandoned', ended_at = now()
            WHERE id = $1 AND employee_id = $2 AND status = 'in_progress'
            """,
            connection);
        command.Parameters.AddWithValue(sessionId);
        command.Parameters.AddWithValue(employeeId);
        var rows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        if (rows == 0)
            throw new SkillAssessmentException(404, "session_not_found", "That sitting was not found or is already closed.");
    }

    private sealed record SessionRow(string SkillId, string Kind, string Status, int? VerifiedLevel);

    private sealed record AttemptRow(
        long AttemptId,
        string BlueprintId,
        short LevelTested,
        DateTimeOffset StartedAt,
        string Outcome);

    private sealed record BlueprintSummary(int QuestionCount, int Minutes, int TimeLimitSeconds);

    private static async Task<SessionRow> LoadSessionRowAsync(
        NpgsqlConnection connection,
        long sessionId,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT skill_id, kind, status, verified_level
            FROM skill_bank.assessment_session
            WHERE id = $1 AND employee_id = $2
            """,
            connection);
        command.Parameters.AddWithValue(sessionId);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new SkillAssessmentException(404, "session_not_found", "That sitting was not found.");
        return new SessionRow(
            reader.GetString(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetInt16(3));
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
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value as string ?? skillCode;
    }

    private static async Task<List<AttemptRow>> LoadAttemptsAsync(
        NpgsqlConnection connection,
        long sessionId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT id, blueprint_id, level_tested, started_at, outcome
            FROM skill_bank.assessment_attempt
            WHERE session_id = $1
            ORDER BY started_at, id
            """,
            connection);
        command.Parameters.AddWithValue(sessionId);
        var rows = new List<AttemptRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new AttemptRow(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetInt16(2),
                reader.GetFieldValue<DateTimeOffset>(3),
                reader.GetString(4)));
        }

        return rows;
    }

    private async Task<LevelTestActiveAttemptView> BuildActiveAttemptAsync(
        NpgsqlConnection connection,
        long sessionId,
        AttemptRow attempt,
        int levelNumberInSitting,
        CancellationToken cancellationToken)
    {
        var blueprint = await LoadBlueprintByIdAsync(connection, attempt.BlueprintId, cancellationToken).ConfigureAwait(false);
        var elapsed = (int)Math.Floor((DateTimeOffset.UtcNow - attempt.StartedAt).TotalSeconds);
        var secondsLeft = Math.Max(0, blueprint.TimeLimitSeconds - elapsed);

        var questions = await LoadQuestionsAsync(connection, attempt.AttemptId, cancellationToken).ConfigureAwait(false);
        return new LevelTestActiveAttemptView(
            attempt.AttemptId,
            attempt.LevelTested,
            levelNumberInSitting,
            questions.Count,
            blueprint.TimeLimitSeconds,
            secondsLeft,
            questions);
    }

    private static async Task<BlueprintSummary> LoadBlueprintSummaryAsync(
        NpgsqlConnection connection,
        string skillId,
        int level,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT question_count, time_limit_seconds
            FROM skill_bank.test_blueprint
            WHERE skill_id = $1 AND is_active AND level = $2
            """,
            connection);
        command.Parameters.AddWithValue(skillId);
        command.Parameters.AddWithValue((short)level);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new SkillAssessmentException(409, "no_blueprint", "No active blueprint for the next level.");
        var count = reader.GetInt16(0);
        var seconds = reader.GetInt32(1);
        return new BlueprintSummary(count, (int)Math.Ceiling(seconds / 60.0), seconds);
    }

    private static async Task<BlueprintSummary> LoadBlueprintByIdAsync(
        NpgsqlConnection connection,
        string blueprintId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT question_count, time_limit_seconds FROM skill_bank.test_blueprint WHERE id = $1",
            connection);
        command.Parameters.AddWithValue(blueprintId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new SkillAssessmentException(500, "blueprint_missing", "Blueprint metadata is missing.");
        var count = reader.GetInt16(0);
        var seconds = reader.GetInt32(1);
        return new BlueprintSummary(count, (int)Math.Ceiling(seconds / 60.0), seconds);
    }

    private static async Task<List<LevelTestQuestionView>> LoadQuestionsAsync(
        NpgsqlConnection connection,
        long attemptId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT e.id, e.slot_no, e.question_id, q.response_format, q.stem, q.code_snippet,
                   e.selected_option_ids, e.justification_text, e.answered_at
            FROM skill_bank.question_exposure e
            JOIN skill_bank.question q ON q.id = e.question_id
            WHERE e.attempt_id = $1 AND e.slot_no IS NOT NULL
            ORDER BY e.slot_no
            """,
            connection);
        command.Parameters.AddWithValue(attemptId);
        var list = new List<LevelTestQuestionView>();
        var rows = new List<(long ExposureId, int Slot, string QuestionId, string Format, string Stem, string? Snippet, string[] Selected, string? Justification, bool AnsweredAt)>();
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                rows.Add((
                    reader.GetInt64(0),
                    reader.GetInt16(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.IsDBNull(5) ? null : reader.GetString(5),
                    reader.IsDBNull(6) ? Array.Empty<string>() : reader.GetFieldValue<string[]>(6),
                    reader.IsDBNull(7) ? null : reader.GetString(7),
                    !reader.IsDBNull(8)));
            }
        }

        foreach (var row in rows)
        {
            var options = await LoadOptionsForQuestionAsync(connection, row.QuestionId, row.ExposureId, cancellationToken)
                .ConfigureAwait(false);
            list.Add(new LevelTestQuestionView(
                row.ExposureId,
                row.Slot - 1,
                row.QuestionId,
                row.Format,
                row.Stem,
                row.Snippet,
                options,
                row.Selected,
                row.Justification,
                row.AnsweredAt || row.Selected.Length > 0));
        }

        return list;
    }

    private static async Task<IReadOnlyList<LevelTestOptionView>> LoadOptionsForQuestionAsync(
        NpgsqlConnection connection,
        string questionId,
        long exposureId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT id, label, option_text
            FROM skill_bank.question_option
            WHERE question_id = $1
            ORDER BY label
            """,
            connection);
        command.Parameters.AddWithValue(questionId);
        var options = new List<LevelTestOptionView>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            options.Add(new LevelTestOptionView(reader.GetString(0), reader.GetString(1), reader.GetString(2)));
        }

        return ShuffleOptions(options, exposureId);
    }

    private static IReadOnlyList<LevelTestOptionView> ShuffleOptions(
        List<LevelTestOptionView> options,
        long exposureId)
    {
        var order = options.Select((_, index) => index).ToArray();
        var seed = (int)(exposureId % int.MaxValue);
        var random = new Random(seed);
        for (var i = order.Length - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }

        const string labels = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        var shuffled = new List<LevelTestOptionView>(order.Length);
        for (var position = 0; position < order.Length; position++)
        {
            var option = options[order[position]];
            var label = position < labels.Length
                ? labels[position].ToString()
                : (position + 1).ToString();
            shuffled.Add(new LevelTestOptionView(option.OptionId, label, option.Text));
        }

        return shuffled;
    }

    private static async Task EnsureExposureEditableAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        long exposureId,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT a.outcome, s.status, s.id, e.employee_id
            FROM skill_bank.question_exposure e
            INNER JOIN skill_bank.assessment_attempt a ON a.id = e.attempt_id
            INNER JOIN skill_bank.assessment_session s ON s.id = a.session_id
            WHERE e.id = $1 AND s.id = $2 AND e.employee_id = $3
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(exposureId);
        command.Parameters.AddWithValue(sessionId);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new SkillAssessmentException(404, "exposure_not_found", "That question was not found.");
        if (!string.Equals(reader.GetString(0), "in_progress", StringComparison.Ordinal))
            throw new SkillAssessmentException(409, "attempt_closed", "That level test is already finished.");
        if (!string.Equals(reader.GetString(1), "in_progress", StringComparison.Ordinal))
            throw new SkillAssessmentException(409, "session_closed", "That sitting is no longer open.");
    }
}