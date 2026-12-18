using Npgsql;

namespace SkillHorizon.SkillAssessment;

public sealed class PostgresLevelTestScoring(
    NpgsqlDataSource dataSource,
    IL5JustificationGrader grader,
    IAssessmentSessionResultWriter sessionResults) : ILevelTestScoring
{
    public async Task<LevelTestSubmitResult> SubmitAsync(
        long sessionId,
        long attemptId,
        string employeeId,
        IReadOnlyList<LevelTestAnswer>? answers,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var session = await LoadSessionAsync(connection, transaction, sessionId, employeeId, cancellationToken)
            .ConfigureAwait(false);
        if (!string.Equals(session.Status, "in_progress", StringComparison.Ordinal))
            throw new SkillAssessmentException(409, "session_closed", "That sitting is no longer open.");

        var attempt = await LoadAttemptAsync(connection, transaction, attemptId, sessionId, employeeId, cancellationToken)
            .ConfigureAwait(false);
        if (attempt.Outcome != "in_progress")
            throw new SkillAssessmentException(409, "attempt_closed", "That level test is already finished.");

        var weights = await LoadBlueprintWeightsAsync(connection, transaction, attempt.BlueprintId, cancellationToken)
            .ConfigureAwait(false);
        var exposures = await LoadExposuresAsync(connection, transaction, attemptId, cancellationToken).ConfigureAwait(false);
        var answerByExposure = answers?.ToDictionary(answer => answer.ExposureId) ?? new Dictionary<long, LevelTestAnswer>();

        var scoredRows = new List<ScoredExposureRow>();
        decimal total = 0;
        var scoredCount = 0;

        foreach (var row in exposures)
        {
            if (!row.IsScored)
                continue;

            IReadOnlyList<string> selected = row.SelectedOptionIds;
            string? justification = row.JustificationText;
            if (answerByExposure.TryGetValue(row.ExposureId, out var answer))
            {
                selected = answer.SelectedOptionIds;
                justification = answer.JustificationText;
            }

            await UpdateExposureAnswerAsync(
                connection,
                transaction,
                row.ExposureId,
                selected,
                justification,
                cancellationToken).ConfigureAwait(false);

            var options = await LoadOptionsAsync(connection, transaction, row.QuestionId, cancellationToken).ConfigureAwait(false);
            var rubricScore = 0m;
            var rubricCounts = false;
            var gradingStatus = row.GradingStatus;

            if (string.Equals(row.ScoringRule, "choice_plus_rubric", StringComparison.Ordinal))
            {
                var request = new L5JustificationGradeRequest(
                    row.ExposureId,
                    row.QuestionId,
                    employeeId,
                    selected,
                    justification);
                var grade = await grader.GradeAsync(request, cancellationToken).ConfigureAwait(false);
                rubricScore = grade.Score;
                if (grade.GradesAgree)
                {
                    rubricCounts = true;
                    gradingStatus = GradingStatus.Scored;
                }
                else if (string.IsNullOrWhiteSpace(justification))
                    gradingStatus = GradingStatus.NotApplicable;
                else
                    gradingStatus = GradingStatus.Pending;
            }

            var itemScore = QuestionItemScoring.ScoreItem(
                row.ScoringRule,
                options,
                selected,
                rubricScore,
                rubricCounts,
                weights.ChoiceWeight,
                weights.RubricWeight);

            await PersistExposureScoreAsync(
                connection,
                transaction,
                row.ExposureId,
                itemScore,
                gradingStatus,
                rubricCounts ? gradingStatus == GradingStatus.Scored : null,
                cancellationToken).ConfigureAwait(false);

            scoredRows.Add(new ScoredExposureRow(row.ExposureId, row.QuestionId, itemScore, gradingStatus));
            total += itemScore;
            scoredCount++;
        }

        if (scoredCount == 0)
            throw new SkillAssessmentException(409, "nothing_scored", "There were no scored questions on this attempt.");

        var scorePercent = Math.Round(total / scoredCount * 100m, 2, MidpointRounding.AwayFromZero);
        var passed = scorePercent >= weights.PassMarkPercent;
        var outcome = passed ? "passed" : "failed";

        await FinalizeAttemptAsync(
            connection,
            transaction,
            attemptId,
            scorePercent,
            outcome,
            cancellationToken).ConfigureAwait(false);

        await IncrementSessionLevelTestsAsync(connection, transaction, sessionId, cancellationToken).ConfigureAwait(false);
        var levelTests = await LoadSessionLevelTestsAsync(connection, transaction, sessionId, cancellationToken)
            .ConfigureAwait(false);
        var sessionKind = string.Equals(session.Kind, "retake", StringComparison.Ordinal)
            ? SessionKind.Retake
            : SessionKind.Initial;
        var previousVerified = await LoadProgressVerifiedAsync(
            connection,
            transaction,
            employeeId,
            session.SkillId,
            cancellationToken).ConfigureAwait(false);
        var sessionVerified = AdaptiveSittingRules.PreviewVerifiedLevel(levelTests, sessionKind, previousVerified);
        var (stop, stopReason) = AdaptiveSittingRules.ShouldStop(levelTests);
        if (sessionKind == SessionKind.Retake && levelTests.Count >= 1)
        {
            stop = true;
            stopReason = passed ? "retake_passed" : "retake_failed";
        }

        string sessionStatus;
        int? nextLevel;
        AssessmentResultNotice? resultNotice = null;
        if (stop)
        {
            sessionStatus = "completed";
            nextLevel = null;
            await CompleteSessionAsync(connection, transaction, sessionId, sessionVerified, cancellationToken)
                .ConfigureAwait(false);
            resultNotice = await sessionResults.WriteCompletedSessionAsync(
                connection,
                transaction,
                sessionId,
                employeeId,
                cancellationToken).ConfigureAwait(false);
        }
        else
        {
            sessionStatus = "in_progress";
            nextLevel = AdaptiveSittingRules.NextLevelAfter(attempt.LevelTested, passed);
        }

        LevelTestNextLevelPreview? nextPreview = null;
        if (nextLevel is int level)
        {
            nextPreview = await LoadNextLevelPreviewAsync(
                connection,
                transaction,
                session.SkillId,
                level,
                cancellationToken).ConfigureAwait(false);
        }

        var levelTestsCount = levelTests.Count;

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        return new LevelTestSubmitResult(
            attemptId,
            sessionId,
            attempt.LevelTested,
            scorePercent,
            weights.PassMarkPercent,
            passed,
            outcome,
            scoredRows,
            sessionStatus,
            levelTestsCount,
            nextLevel,
            stopReason,
            sessionVerified,
            resultNotice,
            nextPreview);
    }

    private static async Task<LevelTestNextLevelPreview> LoadNextLevelPreviewAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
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
            connection,
            transaction);
        command.Parameters.AddWithValue(skillId);
        command.Parameters.AddWithValue((short)level);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new SkillAssessmentException(409, "no_blueprint", "No active blueprint for the next level.");
        return new LevelTestNextLevelPreview(
            level,
            reader.GetInt16(0),
            (int)Math.Ceiling(reader.GetInt32(1) / 60.0));
    }

    private sealed record SessionContextRow(string SkillId, string Kind, string Status);

    private sealed record AttemptRow(long AttemptId, string BlueprintId, short LevelTested, string Outcome);

    private sealed record ExposureRow(
        long ExposureId,
        string QuestionId,
        string ScoringRule,
        bool IsScored,
        string GradingStatus,
        string[] SelectedOptionIds,
        string? JustificationText);

    private sealed record BlueprintWeights(int PassMarkPercent, decimal ChoiceWeight, decimal RubricWeight);

    private static async Task<SessionContextRow> LoadSessionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT skill_id, kind, status
            FROM skill_bank.assessment_session
            WHERE id = $1 AND employee_id = $2
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(sessionId);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new SkillAssessmentException(404, "session_not_found", "That sitting was not found.");
        return new SessionContextRow(reader.GetString(0), reader.GetString(1), reader.GetString(2));
    }

    private static async Task<AttemptRow> LoadAttemptAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long attemptId,
        long sessionId,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT id, blueprint_id, level_tested, outcome
            FROM skill_bank.assessment_attempt
            WHERE id = $1 AND session_id = $2 AND employee_id = $3
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(attemptId);
        command.Parameters.AddWithValue(sessionId);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new SkillAssessmentException(404, "attempt_not_found", "That level test was not found.");
        return new AttemptRow(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetInt16(2),
            reader.GetString(3));
    }

    private static async Task<BlueprintWeights> LoadBlueprintWeightsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string blueprintId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT pass_mark_percent, justify_choice_weight, justify_rubric_weight
            FROM skill_bank.test_blueprint
            WHERE id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(blueprintId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new SkillAssessmentException(500, "blueprint_missing", "Blueprint metadata is missing.");
        return new BlueprintWeights(reader.GetInt16(0), reader.GetDecimal(1), reader.GetDecimal(2));
    }

    private static async Task<List<ExposureRow>> LoadExposuresAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long attemptId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT e.id, e.question_id, q.scoring_rule, e.is_scored, e.grading_status,
                   e.selected_option_ids, e.justification_text
            FROM skill_bank.question_exposure e
            JOIN skill_bank.question q ON q.id = e.question_id
            WHERE e.attempt_id = $1
            ORDER BY e.slot_no NULLS LAST, e.id
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(attemptId);
        var rows = new List<ExposureRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new ExposureRow(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetBoolean(3),
                reader.GetString(4),
                reader.IsDBNull(5) ? [] : reader.GetFieldValue<string[]>(5),
                reader.IsDBNull(6) ? null : reader.GetString(6)));
        }

        return rows;
    }

    private static async Task<IReadOnlyList<ScoringOption>> LoadOptionsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string questionId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT id, is_correct, correct_rank
            FROM skill_bank.question_option
            WHERE question_id = $1
            ORDER BY label
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(questionId);
        var options = new List<ScoringOption>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            int? rank = reader.IsDBNull(2) ? null : reader.GetInt16(2);
            options.Add(new ScoringOption(reader.GetString(0), reader.GetBoolean(1), rank));
        }

        return options;
    }

    private static async Task UpdateExposureAnswerAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long exposureId,
        IReadOnlyList<string> selectedOptionIds,
        string? justificationText,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            UPDATE skill_bank.question_exposure
            SET selected_option_ids = $2,
                justification_text = $3,
                answered_at = COALESCE(answered_at, now())
            WHERE id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(exposureId);
        command.Parameters.AddWithValue(selectedOptionIds.ToArray());
        command.Parameters.AddWithValue((object?)justificationText ?? DBNull.Value);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task PersistExposureScoreAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long exposureId,
        decimal itemScore,
        string gradingStatus,
        bool? gradesAgree,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            UPDATE skill_bank.question_exposure
            SET score = $2,
                grading_status = $3,
                grades_agree = COALESCE($4, grades_agree)
            WHERE id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(exposureId);
        command.Parameters.AddWithValue(itemScore);
        command.Parameters.AddWithValue(gradingStatus);
        command.Parameters.AddWithValue(gradesAgree.HasValue ? gradesAgree.Value : DBNull.Value);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task FinalizeAttemptAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long attemptId,
        decimal scorePercent,
        string outcome,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            UPDATE skill_bank.assessment_attempt
            SET score_percent = $2,
                outcome = $3,
                submitted_at = now()
            WHERE id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(attemptId);
        command.Parameters.AddWithValue(scorePercent);
        command.Parameters.AddWithValue(outcome);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task IncrementSessionLevelTestsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            UPDATE skill_bank.assessment_session
            SET level_tests_count = level_tests_count + 1
            WHERE id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(sessionId);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<List<LevelTestResult>> LoadSessionLevelTestsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT level_tested, outcome
            FROM skill_bank.assessment_attempt
            WHERE session_id = $1 AND outcome IN ('passed', 'failed')
            ORDER BY started_at, id
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(sessionId);
        var tests = new List<LevelTestResult>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var level = reader.GetInt16(0);
            var outcome = reader.GetString(1);
            tests.Add(new LevelTestResult(level, string.Equals(outcome, "passed", StringComparison.Ordinal)));
        }

        return tests;
    }

    private static async Task<int> LoadProgressVerifiedAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        string skillId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT verified_level FROM skill_bank.employee_skill_progress
            WHERE employee_id = $1 AND skill_id = $2
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(skillId);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is short level ? level : 0;
    }

    private static async Task CompleteSessionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        int verifiedLevel,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            UPDATE skill_bank.assessment_session
            SET status = 'completed',
                ended_at = now(),
                verified_level = $2
            WHERE id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(sessionId);
        command.Parameters.AddWithValue((short)verifiedLevel);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}