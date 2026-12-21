using System.Text.RegularExpressions;

namespace SkillHorizon.SkillAssessment;

public static partial class AssessmentQuestionBankValidator
{
    private static readonly HashSet<string> AllowedStyles =
    [
        "recall", "apply", "analyse_debug", "tradeoff_scenario", "spot_the_flaw", "ranking", "multi_select",
        "case_study", "strategy_standards"
    ];

    private static readonly HashSet<string> AllowedFormats =
    [
        "single_choice", "multi_select", "ranking", "choice_with_justification"
    ];

    private static readonly IReadOnlyDictionary<int, HashSet<string>> StylesByLevel =
        new Dictionary<int, HashSet<string>>
        {
            [1] = ["recall"],
            [2] = ["apply"],
            [3] = ["analyse_debug"],
            [4] = ["tradeoff_scenario", "spot_the_flaw", "ranking", "multi_select"],
            [5] = ["case_study", "tradeoff_scenario", "strategy_standards", "multi_select", "ranking", "choice_with_justification"],
        };

    public static void EnsureValid(
        GeneratedSkillLevelBank bank,
        AssessmentQuestionGenerationContext context)
    {
        if (bank.Questions.Count != SkillBankBlueprintDefaults.QuestionsPerLevel)
        {
            throw new AssessmentQuestionBankValidationException(
                $"Expected {SkillBankBlueprintDefaults.QuestionsPerLevel} questions; received {bank.Questions.Count}.");
        }

        var allowedSubTopics = context.SubTopics.Select(row => row.Id).ToHashSet(StringComparer.Ordinal);
        var stems = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var familyKeys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var question in bank.Questions.OrderBy(row => row.QuestionNumber))
        {
            ValidateQuestion(question, context.Level, allowedSubTopics, stems, familyKeys);
        }

        EnsureLevelFiveWrittenMix(bank, context.Level);
    }

    private static void ValidateQuestion(
        GeneratedAssessmentQuestion question,
        int level,
        HashSet<string> allowedSubTopics,
        HashSet<string> stems,
        HashSet<string> familyKeys)
    {
        if (string.IsNullOrWhiteSpace(question.Stem))
            throw new AssessmentQuestionBankValidationException("A question stem is empty.");
        if (!allowedSubTopics.Contains(question.SubTopicId))
            throw new AssessmentQuestionBankValidationException($"Invalid sub_topic_id {question.SubTopicId}.");
        if (string.IsNullOrWhiteSpace(question.FamilyKey) || !FamilyKeyPattern().IsMatch(question.FamilyKey))
            throw new AssessmentQuestionBankValidationException("Each question needs a family key such as F01.");
        if (!familyKeys.Add(question.FamilyKey))
            throw new AssessmentQuestionBankValidationException($"Duplicate family key {question.FamilyKey}.");
        if (!AllowedStyles.Contains(question.QuestionStyle))
            throw new AssessmentQuestionBankValidationException($"Invalid question_style {question.QuestionStyle}.");
        if (!StylesByLevel[level].Contains(question.QuestionStyle))
            throw new AssessmentQuestionBankValidationException(
                $"Style {question.QuestionStyle} is not allowed at L{level}.");
        if (!AllowedFormats.Contains(question.ResponseFormat))
            throw new AssessmentQuestionBankValidationException($"Invalid response_format {question.ResponseFormat}.");
        if (question.EstimatedSeconds is < 15 or > 600)
            throw new AssessmentQuestionBankValidationException("estimated_seconds must be between 15 and 600.");
        if (question.DifficultyEstimate is < 0 or > 1)
            throw new AssessmentQuestionBankValidationException("difficulty_estimate must be between 0 and 1.");
        if (!stems.Add(question.Stem.Trim()))
            throw new AssessmentQuestionBankValidationException("Duplicate question stems in the batch.");
        if (BannedOptionPattern().IsMatch(question.Stem))
            throw new AssessmentQuestionBankValidationException("Stems must not use 'of the above' options.");

        if (question.CodeSnippet is not null && string.IsNullOrWhiteSpace(question.SnippetLanguage))
            throw new AssessmentQuestionBankValidationException("snippet_language is required when code_snippet is set.");

        ValidateOptions(question);
        ValidateRubrics(question);
    }

    private static void ValidateOptions(GeneratedAssessmentQuestion question)
    {
        if (question.Options.Count == 0)
            throw new AssessmentQuestionBankValidationException("Each question needs options.");

        var labels = question.Options.Select(row => row.Label).ToList();
        if (labels.Distinct(StringComparer.Ordinal).Count() != labels.Count)
            throw new AssessmentQuestionBankValidationException("Duplicate option labels.");
        if (question.Options.Any(row => string.IsNullOrWhiteSpace(row.OptionText)))
            throw new AssessmentQuestionBankValidationException("Option text is required.");

        var texts = question.Options.Select(row => NormalizeOption(row.OptionText)).ToList();
        if (texts.Distinct(StringComparer.Ordinal).Count() != texts.Count)
            throw new AssessmentQuestionBankValidationException("Duplicate option text within a question.");

        foreach (var option in question.Options)
        {
            if (BannedOptionPattern().IsMatch(option.OptionText))
                throw new AssessmentQuestionBankValidationException("Options must not use 'of the above'.");
        }

        switch (question.ResponseFormat)
        {
            case "single_choice":
            case "choice_with_justification":
                if (question.Options.Count != 4)
                    throw new AssessmentQuestionBankValidationException("Single-choice items need exactly 4 options.");
                if (question.Options.Count(row => row.IsCorrect) != 1)
                    throw new AssessmentQuestionBankValidationException("Single-choice items need exactly one correct option.");
                break;
            case "multi_select":
                if (question.Options.Count is < 5 or > 6)
                    throw new AssessmentQuestionBankValidationException("Multi-select items need 5–6 options.");
                var correct = question.Options.Count(row => row.IsCorrect);
                if (correct < 2 || correct >= question.Options.Count)
                    throw new AssessmentQuestionBankValidationException("Multi-select needs 2+ correct and at least one wrong option.");
                break;
            case "ranking":
                if (question.Options.Count is < 4 or > 5)
                    throw new AssessmentQuestionBankValidationException("Ranking items need 4–5 options.");
                if (question.Options.Any(row => row.CorrectRank is null))
                    throw new AssessmentQuestionBankValidationException("Ranking items need correct_rank on every option.");
                break;
        }
    }

    private static void ValidateRubrics(GeneratedAssessmentQuestion question)
    {
        if (question.ResponseFormat != "choice_with_justification")
        {
            if (question.Rubrics.Count > 0)
                throw new AssessmentQuestionBankValidationException("Rubrics are only for choice_with_justification items.");
            return;
        }

        if (question.Rubrics.Count < 3)
            throw new AssessmentQuestionBankValidationException("Written items need at least 3 rubric criteria.");

        var numbers = question.Rubrics.Select(row => row.CriterionNo).ToList();
        if (numbers.Distinct().Count() != numbers.Count)
            throw new AssessmentQuestionBankValidationException("Rubric criterion numbers must be unique.");

        foreach (var rubric in question.Rubrics)
        {
            if (rubric.MaxPoints is < 1 or > 5)
                throw new AssessmentQuestionBankValidationException("Rubric max_points must be 1–5.");
            if (string.IsNullOrWhiteSpace(rubric.Criterion)
                || string.IsNullOrWhiteSpace(rubric.FullCredit)
                || string.IsNullOrWhiteSpace(rubric.PartialCredit)
                || string.IsNullOrWhiteSpace(rubric.NoCredit))
            {
                throw new AssessmentQuestionBankValidationException("Rubric criterion text is required.");
            }
        }
    }

    private static void EnsureLevelFiveWrittenMix(GeneratedSkillLevelBank bank, int level)
    {
        if (level != 5)
            return;

        var written = bank.Questions.Count(row => row.ResponseFormat == "choice_with_justification");
        if (written < SkillBankBlueprintDefaults.L5JustificationSlotCount)
        {
            throw new AssessmentQuestionBankValidationException(
                $"L5 bank needs at least {SkillBankBlueprintDefaults.L5JustificationSlotCount} choice_with_justification questions.");
        }
    }

    private static string NormalizeOption(string text) =>
        Regex.Replace(text.Trim().ToLowerInvariant(), "\\s+", " ");

    [GeneratedRegex(@"^F\d{2}$", RegexOptions.CultureInvariant)]
    private static partial Regex FamilyKeyPattern();

    [GeneratedRegex(@"\b(all|none|both) of the above\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BannedOptionPattern();
}

public sealed class AssessmentQuestionBankValidationException(string message) : Exception(message);