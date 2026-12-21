using Npgsql;

namespace SkillHorizon.SkillAssessment;

public sealed class PostgresAssessmentQuestionBankEnsurer(
    NpgsqlDataSource dataSource,
    IAssessmentQuestionLlmGenerator questionGenerator) : IAssessmentQuestionBankEnsurer
{
    public async Task EnsureSkillLevelBankAsync(string skillId, int level, CancellationToken cancellationToken)
    {
        if (level is < 1 or > 5)
            throw new SkillAssessmentException(422, "validation", "Level must be between 1 and 5.");

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        if (await SkillBankAssessability.ActiveBlueprintExistsAsync(connection, null, skillId, level, cancellationToken)
                .ConfigureAwait(false))
        {
            return;
        }

        if (!await SkillBankAssessability.LevelHasDescriptorAndSubTopicsAsync(
                connection, null, skillId, level, cancellationToken).ConfigureAwait(false))
        {
            throw new SkillAssessmentException(
                409,
                "not_assessable",
                "This skill cannot be assessed at that level yet.");
        }

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using var lockCmd = new NpgsqlCommand(
            "SELECT pg_advisory_xact_lock(hashtext($1), $2)",
            connection,
            transaction);
        lockCmd.Parameters.AddWithValue(skillId);
        lockCmd.Parameters.AddWithValue(level);
        await lockCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        if (await SkillBankAssessability.ActiveBlueprintExistsAsync(connection, transaction, skillId, level, cancellationToken)
                .ConfigureAwait(false))
        {
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return;
        }

        try
        {
            var context = await LoadGenerationContextAsync(connection, transaction, skillId, level, cancellationToken)
                .ConfigureAwait(false);
            var generated = await questionGenerator.GenerateAsync(context, cancellationToken).ConfigureAwait(false);
            AssessmentQuestionBankValidator.EnsureValid(generated, context);
            var blueprint = AssessmentQuestionBankBlueprintBuilder.Build(skillId, level, generated.Questions);
            await PersistAsync(connection, transaction, skillId, level, generated, blueprint, cancellationToken)
                .ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (AssessmentQuestionBankValidationException)
        {
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            throw new SkillAssessmentException(
                502,
                "question_bank_generation_failed",
                "We could not prepare assessment questions for this skill. Please try again later.");
        }
        catch (SkillAssessmentException)
        {
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            throw;
        }
        catch (Exception)
        {
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            throw new SkillAssessmentException(
                503,
                "question_bank_unavailable",
                "Assessment questions are not available right now. Please try again in a few minutes.");
        }
    }

    private static async Task<AssessmentQuestionGenerationContext> LoadGenerationContextAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string skillId,
        int level,
        CancellationToken cancellationToken)
    {
        var (name, definition) = await LoadSkillLanguageAsync(connection, transaction, skillId, cancellationToken)
            .ConfigureAwait(false);
        var target = await LoadDescriptorAsync(connection, transaction, skillId, level, cancellationToken)
            .ConfigureAwait(false);
        DescriptorPromptContext? previous = null;
        if (level > 1)
        {
            previous = await LoadDescriptorAsync(connection, transaction, skillId, level - 1, cancellationToken)
                .ConfigureAwait(false);
        }

        var subTopics = await LoadSubTopicsAsync(connection, transaction, skillId, level, cancellationToken)
            .ConfigureAwait(false);
        if (subTopics.Count == 0)
        {
            throw new SkillAssessmentException(
                409,
                "not_assessable",
                "This skill cannot be assessed at that level yet.");
        }

        return new AssessmentQuestionGenerationContext(
            skillId,
            name,
            definition,
            level,
            target,
            previous,
            subTopics);
    }

    private static async Task<(string Name, string? Definition)> LoadSkillLanguageAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string skillId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT display_name, definition
            FROM skill_language.skill
            WHERE public_code = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(skillId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new SkillAssessmentException(404, "skill_not_found", "That skill was not found.");
        return (reader.GetString(0), reader.IsDBNull(1) ? null : reader.GetString(1));
    }

    private static async Task<DescriptorPromptContext> LoadDescriptorAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string skillId,
        int level,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT level, level_name, what_they_know, what_they_can_do, independence, scope, out_of_scope, common_mistakes
            FROM skill_bank.skill_level_descriptor
            WHERE skill_id = $1 AND level = $2
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(skillId);
        command.Parameters.AddWithValue((short)level);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            throw new SkillAssessmentException(
                409,
                "not_assessable",
                "This skill cannot be assessed at that level yet.");
        }

        return new DescriptorPromptContext(
            reader.GetInt16(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.GetString(5),
            reader.GetString(6),
            reader.GetFieldValue<string[]>(7));
    }

    private static async Task<List<SubTopicPromptContext>> LoadSubTopicsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string skillId,
        int level,
        CancellationToken cancellationToken)
    {
        var list = new List<SubTopicPromptContext>();
        await using var command = new NpgsqlCommand(
            """
            SELECT st.id, st.name, st.description, st.sort_order
            FROM skill_bank.sub_topic st
            INNER JOIN skill_bank.skill_level_descriptor d ON d.id = st.descriptor_id
            WHERE st.skill_id = $1 AND d.level = $2
            ORDER BY st.sort_order
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(skillId);
        command.Parameters.AddWithValue((short)level);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            list.Add(new SubTopicPromptContext(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt16(3)));
        }

        return list;
    }

    private static async Task PersistAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string skillId,
        int level,
        GeneratedSkillLevelBank generated,
        BuiltBlueprint blueprint,
        CancellationToken cancellationToken)
    {
        foreach (var question in generated.Questions)
        {
            var questionId = AssessmentQuestionBankBlueprintBuilder.QuestionId(skillId, level, question.QuestionNumber);
            var familyId = AssessmentQuestionBankBlueprintBuilder.FamilyId(skillId, level, question.FamilyKey);
            await InsertFamilyAsync(connection, transaction, familyId, skillId, level, question, cancellationToken)
                .ConfigureAwait(false);
            await InsertQuestionAsync(connection, transaction, questionId, skillId, level, question, familyId, cancellationToken)
                .ConfigureAwait(false);
            await InsertOptionsAsync(connection, transaction, questionId, question.Options, cancellationToken)
                .ConfigureAwait(false);
            if (question.ResponseFormat == "choice_with_justification")
            {
                await InsertRubricsAsync(connection, transaction, questionId, question.Rubrics, cancellationToken)
                    .ConfigureAwait(false);
            }
        }

        await InsertBlueprintAsync(connection, transaction, skillId, level, blueprint, cancellationToken).ConfigureAwait(false);
    }

    private static async Task InsertFamilyAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string familyId,
        string skillId,
        int level,
        GeneratedAssessmentQuestion question,
        CancellationToken cancellationToken)
    {
        var idea = question.Stem.Trim();
        if (idea.Length > 500)
            idea = idea[..500];

        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.question_family (id, skill_id, level, sub_topic_id, idea)
            VALUES ($1, $2, $3, $4, $5)
            ON CONFLICT (id) DO NOTHING
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(familyId);
        command.Parameters.AddWithValue(skillId);
        command.Parameters.AddWithValue((short)level);
        command.Parameters.AddWithValue(question.SubTopicId);
        command.Parameters.AddWithValue(idea);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task InsertQuestionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string questionId,
        string skillId,
        int level,
        GeneratedAssessmentQuestion question,
        string familyId,
        CancellationToken cancellationToken)
    {
        var scoring = question.ResponseFormat switch
        {
            "single_choice" => "exact",
            "multi_select" => "partial_credit",
            "ranking" => "pairwise_order",
            "choice_with_justification" => "choice_plus_rubric",
            _ => throw new AssessmentQuestionBankValidationException($"Unknown format {question.ResponseFormat}."),
        };

        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.question (
                id, skill_id, level, sub_topic_id, question_family_id, question_style, response_format,
                stem, code_snippet, snippet_language, explanation, difficulty_estimate, estimated_seconds,
                scoring_rule, status, is_scored, needs_fact_recheck, source, ai_skill_version_id,
                blind_check_result, answer_key_check_result, version)
            VALUES (
                $1, $2, $3, $4, $5, $6, $7,
                $8, $9, $10, $11, $12, $13,
                $14, 'active', true, $15, 'ai_generated', $16,
                'pending', 'pending', 1)
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(questionId);
        command.Parameters.AddWithValue(skillId);
        command.Parameters.AddWithValue((short)level);
        command.Parameters.AddWithValue(question.SubTopicId);
        command.Parameters.AddWithValue(familyId);
        command.Parameters.AddWithValue(question.QuestionStyle);
        command.Parameters.AddWithValue(question.ResponseFormat);
        command.Parameters.AddWithValue(question.Stem.Trim());
        command.Parameters.AddWithValue(question.CodeSnippet is null ? DBNull.Value : question.CodeSnippet);
        command.Parameters.AddWithValue(question.SnippetLanguage is null ? DBNull.Value : question.SnippetLanguage);
        command.Parameters.AddWithValue(question.Explanation.Trim());
        command.Parameters.AddWithValue(question.DifficultyEstimate);
        command.Parameters.AddWithValue(question.EstimatedSeconds);
        command.Parameters.AddWithValue(scoring);
        command.Parameters.AddWithValue(question.NeedsFactRecheck);
        command.Parameters.AddWithValue(SkillBankBlueprintDefaults.QuestionWriterAiVersionId);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task InsertOptionsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string questionId,
        IReadOnlyList<GeneratedQuestionOption> options,
        CancellationToken cancellationToken)
    {
        foreach (var option in options)
        {
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO skill_bank.question_option (
                    id, question_id, label, option_text, is_correct, correct_rank, explanation)
                VALUES ($1, $2, $3, $4, $5, $6, $7)
                """,
                connection,
                transaction);
            command.Parameters.AddWithValue($"{questionId}-{option.Label}");
            command.Parameters.AddWithValue(questionId);
            command.Parameters.AddWithValue(option.Label);
            command.Parameters.AddWithValue(option.OptionText.Trim());
            command.Parameters.AddWithValue(option.IsCorrect);
            command.Parameters.AddWithValue(option.CorrectRank is short rank ? rank : DBNull.Value);
            command.Parameters.AddWithValue(option.Explanation.Trim());
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task InsertRubricsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string questionId,
        IReadOnlyList<GeneratedQuestionRubricCriterion> rubrics,
        CancellationToken cancellationToken)
    {
        foreach (var rubric in rubrics)
        {
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO skill_bank.question_rubric (
                    id, question_id, criterion_no, criterion, max_points, full_credit, partial_credit, no_credit,
                    example_strong, example_weak)
                VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10)
                """,
                connection,
                transaction);
            command.Parameters.AddWithValue($"{questionId}-R{rubric.CriterionNo}");
            command.Parameters.AddWithValue(questionId);
            command.Parameters.AddWithValue(rubric.CriterionNo);
            command.Parameters.AddWithValue(rubric.Criterion.Trim());
            command.Parameters.AddWithValue(rubric.MaxPoints);
            command.Parameters.AddWithValue(rubric.FullCredit.Trim());
            command.Parameters.AddWithValue(rubric.PartialCredit.Trim());
            command.Parameters.AddWithValue(rubric.NoCredit.Trim());
            command.Parameters.AddWithValue(rubric.ExampleStrong is null ? DBNull.Value : rubric.ExampleStrong);
            command.Parameters.AddWithValue(rubric.ExampleWeak is null ? DBNull.Value : rubric.ExampleWeak);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task InsertBlueprintAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string skillId,
        int level,
        BuiltBlueprint blueprint,
        CancellationToken cancellationToken)
    {
        await using var bp = new NpgsqlCommand(
            """
            INSERT INTO skill_bank.test_blueprint (
                id, skill_id, level, version, question_count, time_limit_seconds, pass_mark_percent,
                max_per_family, pilot_items_per_test, justify_choice_weight, justify_rubric_weight,
                step_down_on_fail, is_active)
            VALUES ($1, $2, $3, 1, $4, $5, $6, 1, 0, 0.40, 0.60, $7, true)
            """,
            connection,
            transaction);
        bp.Parameters.AddWithValue(blueprint.BlueprintId);
        bp.Parameters.AddWithValue(skillId);
        bp.Parameters.AddWithValue((short)level);
        bp.Parameters.AddWithValue((short)blueprint.QuestionCount);
        bp.Parameters.AddWithValue(blueprint.TimeLimitSeconds);
        bp.Parameters.AddWithValue((short)blueprint.PassMarkPercent);
        bp.Parameters.AddWithValue(level > 1);
        await bp.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        foreach (var slot in blueprint.Slots)
        {
            await using var slotCmd = new NpgsqlCommand(
                """
                INSERT INTO skill_bank.test_blueprint_slot (blueprint_id, slot_no, sub_topic_id, response_format, weight)
                VALUES ($1, $2, $3, $4, 1)
                """,
                connection,
                transaction);
            slotCmd.Parameters.AddWithValue(blueprint.BlueprintId);
            slotCmd.Parameters.AddWithValue(slot.SlotNo);
            slotCmd.Parameters.AddWithValue(slot.SubTopicId);
            slotCmd.Parameters.AddWithValue(slot.ResponseFormat is null ? DBNull.Value : slot.ResponseFormat);
            await slotCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}