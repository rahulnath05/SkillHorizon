using Npgsql;

namespace SkillHorizon.SkillAssessment;

public sealed class PostgresLevelTestDraw(
    NpgsqlDataSource dataSource,
    IAssessmentQuestionBankEnsurer bankEnsurer) : ILevelTestDraw
{
    public async Task<LevelTestDrawResult> DrawAsync(
        long sessionId,
        string employeeId,
        int level,
        CancellationToken cancellationToken)
    {
        if (level is < 1 or > 5)
            throw new SkillAssessmentException(422, "validation", "Level must be between 1 and 5.");

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);

        var sessionPreview = await LoadSessionPreviewAsync(connection, sessionId, employeeId, cancellationToken)
            .ConfigureAwait(false);
        await bankEnsurer.EnsureSkillLevelBankAsync(sessionPreview.SkillId, level, cancellationToken).ConfigureAwait(false);

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var session = await LoadSessionAsync(connection, transaction, sessionId, employeeId, cancellationToken).ConfigureAwait(false);
        var openAttempt = await LoadOpenAttemptAsync(connection, transaction, sessionId, cancellationToken).ConfigureAwait(false);
        if (openAttempt is not null)
        {
            if (openAttempt.LevelTested != level)
                throw new SkillAssessmentException(409, "attempt_open", "A level test is already open for this sitting.");
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            return await ReloadDrawResultAsync(connection, openAttempt.AttemptId, sessionId, openAttempt.LevelTested, cancellationToken)
                .ConfigureAwait(false);
        }

        var blueprint = await LoadBlueprintAsync(connection, transaction, session.SkillId, level, cancellationToken).ConfigureAwait(false);
        var slots = await LoadSlotsAsync(connection, transaction, blueprint.Id, cancellationToken).ConfigureAwait(false);

        var usedFamilies = await LoadFamiliesUsedInSessionAsync(connection, transaction, sessionId, cancellationToken).ConfigureAwait(false);
        var usedQuestions = await LoadQuestionsUsedInSessionAsync(connection, transaction, sessionId, cancellationToken).ConfigureAwait(false);

        var attemptId = await InsertAttemptAsync(
            connection,
            transaction,
            employeeId,
            session,
            blueprint.Id,
            level,
            sessionId,
            cancellationToken).ConfigureAwait(false);

        var drawn = new List<DrawnQuestionSlot>(slots.Count);
        var limitedPool = false;

        foreach (var slot in slots)
        {
            var (questionId, responseFormat, widened) = await PickQuestionAsync(
                connection,
                transaction,
                session.SkillId,
                level,
                slot,
                employeeId,
                usedFamilies,
                usedQuestions,
                cancellationToken).ConfigureAwait(false);
            if (widened)
                limitedPool = true;

            usedQuestions.Add(questionId);
            usedFamilies.Add(await FamilyOfAsync(connection, transaction, questionId, cancellationToken).ConfigureAwait(false));

            await InsertExposureAsync(
                connection,
                transaction,
                attemptId,
                employeeId,
                questionId,
                slot.SlotNo,
                responseFormat,
                cancellationToken).ConfigureAwait(false);

            drawn.Add(new DrawnQuestionSlot(slot.SlotNo, questionId, slot.SubTopicId, responseFormat));
        }

        if (limitedPool)
        {
            await using var flag = new NpgsqlCommand(
                "UPDATE skill_bank.assessment_session SET limited_pool = true WHERE id = $1",
                connection,
                transaction);
            flag.Parameters.AddWithValue(sessionId);
            await flag.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new LevelTestDrawResult(attemptId, sessionId, blueprint.Id, level, limitedPool, drawn);
    }

    private static async Task<(string SkillId, Guid? AssignmentId)> LoadSessionPreviewAsync(
        NpgsqlConnection connection,
        long sessionId,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT skill_id, status
            FROM skill_bank.assessment_session
            WHERE id = $1 AND employee_id = $2
            """,
            connection);
        command.Parameters.AddWithValue(sessionId);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new SkillAssessmentException(404, "session_not_found", "That sitting was not found.");
        if (!string.Equals(reader.GetString(1), "in_progress", StringComparison.Ordinal))
            throw new SkillAssessmentException(409, "session_closed", "That sitting is no longer open.");
        return (reader.GetString(0), null);
    }

    private static async Task<(string SkillId, Guid? AssignmentId)> LoadSessionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT skill_id, assignment_id, status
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
        if (!string.Equals(reader.GetString(2), "in_progress", StringComparison.Ordinal))
            throw new SkillAssessmentException(409, "session_closed", "That sitting is no longer open.");
        var skillId = reader.GetString(0);
        Guid? assignmentId = reader.IsDBNull(1) ? null : reader.GetGuid(1);
        return (skillId, assignmentId);
    }

    private sealed record BlueprintRow(string Id, short QuestionCount);

    private static async Task<BlueprintRow> LoadBlueprintAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string skillId,
        int level,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT id, question_count FROM skill_bank.test_blueprint
            WHERE skill_id = $1 AND level = $2 AND is_active
            LIMIT 1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(skillId);
        command.Parameters.AddWithValue((short)level);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new SkillAssessmentException(409, "no_blueprint", "No active blueprint exists for that skill and level.");
        return new BlueprintRow(reader.GetString(0), reader.GetInt16(1));
    }

    private sealed record SlotRow(short SlotNo, string SubTopicId, string? ResponseFormat);

    private static async Task<List<SlotRow>> LoadSlotsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string blueprintId,
        CancellationToken cancellationToken)
    {
        var slots = new List<SlotRow>();
        await using var command = new NpgsqlCommand(
            """
            SELECT slot_no, sub_topic_id, response_format
            FROM skill_bank.test_blueprint_slot
            WHERE blueprint_id = $1
            ORDER BY slot_no
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(blueprintId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            slots.Add(new SlotRow(reader.GetInt16(0), reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetString(2)));
        return slots;
    }

    private static async Task<HashSet<string>> LoadFamiliesUsedInSessionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT DISTINCT q.question_family_id
            FROM skill_bank.question_exposure e
            JOIN skill_bank.question q ON q.id = e.question_id
            JOIN skill_bank.assessment_attempt a ON a.id = e.attempt_id
            WHERE a.session_id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(sessionId);
        var set = new HashSet<string>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            set.Add(reader.GetString(0));
        return set;
    }

    private static async Task<HashSet<string>> LoadQuestionsUsedInSessionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT e.question_id
            FROM skill_bank.question_exposure e
            JOIN skill_bank.assessment_attempt a ON a.id = e.attempt_id
            WHERE a.session_id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(sessionId);
        var set = new HashSet<string>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            set.Add(reader.GetString(0));
        return set;
    }

    private static async Task<long> InsertAttemptAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        (string SkillId, Guid? AssignmentId) session,
        string blueprintId,
        int level,
        long sessionId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.assessment_attempt (
                employee_id, skill_id, assignment_id, blueprint_id, level_tested, session_id, outcome)
            VALUES ($1, $2, $3, $4, $5, $6, 'in_progress')
            RETURNING id
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(session.SkillId);
        command.Parameters.AddWithValue(session.AssignmentId is Guid id ? id : DBNull.Value);
        command.Parameters.AddWithValue(blueprintId);
        command.Parameters.AddWithValue((short)level);
        command.Parameters.AddWithValue(sessionId);
        return (long)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
    }

    private static async Task<(string QuestionId, string ResponseFormat, bool Widened)> PickQuestionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string skillId,
        int level,
        SlotRow slot,
        string employeeId,
        HashSet<string> usedFamilies,
        HashSet<string> usedQuestions,
        CancellationToken cancellationToken)
    {
        var phases = new List<(bool RequireSubTopic, bool AvoidExposure, bool PreferNoRecheck)>
        {
            (true, true, true),
            (true, true, false),
            (true, false, false),
            (false, false, false),
        };

        for (var index = 0; index < phases.Count; index++)
        {
            var phase = phases[index];
            var pick = await TryPickAsync(
                connection,
                transaction,
                skillId,
                level,
                slot,
                employeeId,
                usedFamilies,
                usedQuestions,
                phase.RequireSubTopic,
                phase.AvoidExposure,
                phase.PreferNoRecheck,
                cancellationToken).ConfigureAwait(false);
            if (pick is not null)
            {
                var widened = index > 0;
                return (pick, await ResponseFormatAsync(connection, transaction, pick, cancellationToken).ConfigureAwait(false), widened);
            }
        }

        throw new SkillAssessmentException(409, "pool_exhausted", "No question could be drawn for slot " + slot.SlotNo + ".");
    }

    private static async Task<string?> TryPickAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string skillId,
        int level,
        SlotRow slot,
        string employeeId,
        HashSet<string> usedFamilies,
        HashSet<string> usedQuestions,
        bool requireSubTopic,
        bool avoidExposure,
        bool preferNoRecheck,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            $"""
            SELECT q.id
            FROM skill_bank.question q
            WHERE q.skill_id = $1
              AND q.level = $2
              AND q.status = 'active'
              AND q.is_scored = true
              AND ($3::boolean = false OR q.sub_topic_id = $4)
              AND ($5::text IS NULL OR q.response_format = $5)
              AND NOT (q.id = ANY($6))
              AND NOT (q.question_family_id = ANY($7))
              AND NOT EXISTS (
                  SELECT 1 FROM skill_bank.question_exposure pe
                  JOIN skill_bank.question twin ON twin.id = pe.question_id
                  WHERE pe.employee_id = $8
                    AND pe.shown_at > now() - interval '30 days'
                    AND twin.stem = q.stem
                    AND coalesce(twin.code_snippet, '') = coalesce(q.code_snippet, '')
                    AND twin.skill_id <> q.skill_id)
              AND ($9::boolean = false OR NOT EXISTS (
                  SELECT 1 FROM skill_bank.question_exposure prior
                  WHERE prior.employee_id = $8 AND prior.question_id = q.id))
            ORDER BY
              CASE WHEN $10::boolean AND q.needs_fact_recheck THEN 1 ELSE 0 END,
              CASE WHEN $9::boolean THEN coalesce((
                  SELECT max(prior.shown_at) FROM skill_bank.question_exposure prior
                  WHERE prior.employee_id = $8 AND prior.question_id = q.id), '-infinity'::timestamptz) END,
              random()
            LIMIT 1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(skillId);
        command.Parameters.AddWithValue((short)level);
        command.Parameters.AddWithValue(requireSubTopic);
        command.Parameters.AddWithValue(slot.SubTopicId);
        command.Parameters.AddWithValue(slot.ResponseFormat is null ? DBNull.Value : slot.ResponseFormat);
        command.Parameters.AddWithValue(usedQuestions.Count == 0 ? [] : usedQuestions.ToArray());
        command.Parameters.AddWithValue(usedFamilies.Count == 0 ? [] : usedFamilies.ToArray());
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(avoidExposure);
        command.Parameters.AddWithValue(preferNoRecheck);
        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return result as string;
    }

    private static async Task<string> ResponseFormatAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string questionId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("SELECT response_format FROM skill_bank.question WHERE id = $1", connection, transaction);
        command.Parameters.AddWithValue(questionId);
        return (string)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
    }

    private static async Task<string> FamilyOfAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string questionId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("SELECT question_family_id FROM skill_bank.question WHERE id = $1", connection, transaction);
        command.Parameters.AddWithValue(questionId);
        return (string)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
    }

    private static async Task InsertExposureAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long attemptId,
        string employeeId,
        string questionId,
        short slotNo,
        string responseFormat,
        CancellationToken cancellationToken)
    {
        var grading = string.Equals(responseFormat, "choice_with_justification", StringComparison.Ordinal)
            ? GradingStatus.Pending
            : GradingStatus.NotApplicable;
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.question_exposure (
                attempt_id, employee_id, question_id, slot_no, is_scored, grading_status)
            VALUES ($1, $2, $3, $4, true, $5)
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(attemptId);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(questionId);
        command.Parameters.AddWithValue(slotNo);
        command.Parameters.AddWithValue(grading);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private sealed record OpenAttemptRow(long AttemptId, short LevelTested, string BlueprintId, bool LimitedPool);

    private static async Task<OpenAttemptRow?> LoadOpenAttemptAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT a.id, a.level_tested, a.blueprint_id, COALESCE(s.limited_pool, false)
            FROM skill_bank.assessment_attempt a
            INNER JOIN skill_bank.assessment_session s ON s.id = a.session_id
            WHERE a.session_id = $1 AND a.outcome = 'in_progress'
            ORDER BY a.started_at DESC
            LIMIT 1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(sessionId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new OpenAttemptRow(reader.GetInt64(0), reader.GetInt16(1), reader.GetString(2), reader.GetBoolean(3));
    }

    private async Task<LevelTestDrawResult> ReloadDrawResultAsync(
        NpgsqlConnection connection,
        long attemptId,
        long sessionId,
        int level,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT e.slot_no, e.question_id, q.response_format
            FROM skill_bank.question_exposure e
            JOIN skill_bank.question q ON q.id = e.question_id
            WHERE e.attempt_id = $1 AND e.slot_no IS NOT NULL
            ORDER BY e.slot_no
            """,
            connection);
        command.Parameters.AddWithValue(attemptId);
        var slots = new List<DrawnQuestionSlot>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            slots.Add(new DrawnQuestionSlot(reader.GetInt16(0), reader.GetString(1), "", reader.GetString(2)));
        }

        await using var blueprint = new NpgsqlCommand("SELECT blueprint_id FROM skill_bank.assessment_attempt WHERE id = $1", connection);
        blueprint.Parameters.AddWithValue(attemptId);
        var blueprintId = (string)(await blueprint.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
        return new LevelTestDrawResult(attemptId, sessionId, blueprintId, level, false, slots);
    }
}