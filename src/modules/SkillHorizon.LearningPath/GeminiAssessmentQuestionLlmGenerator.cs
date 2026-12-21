using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SkillHorizon.SkillAssessment;

namespace SkillHorizon.LearningPath;

public sealed class GeminiAssessmentQuestionLlmGenerator(
    GeminiApiKeyResolver apiKeyResolver,
    GeminiGenerateContentClient client,
    IOptions<GeminiLearningPathOptions> options,
    ILogger<GeminiAssessmentQuestionLlmGenerator> logger) : IAssessmentQuestionLlmGenerator
{
    private const string SystemInstruction = """
        You write scored assessment questions for SkillHorizon. Output JSON only.
        Rules:
        - Return exactly 10 questions for the requested level.
        - Every question must use one subTopicId from the provided list.
        - Use unique familyKey values F01–F10.
        - Match questionStyle and responseFormat to the level (L1 recall/single_choice, L2 apply/single_choice,
          L3 analyse_debug/single_choice, L4 mix tradeoff/scenario/ranking/multi_select, L5 includes at least 2
          choice_with_justification with 3+ rubric criteria each plus other allowed formats).
        - single_choice: 4 options, exactly 1 correct. multi_select: 5–6 options, 2+ correct.
        - ranking: 4–5 options with correctRank 1..n. Never use "all/none/both of the above".
        - Stems must be self-contained competency-free job skill checks at the target level, not easier than the descriptor.
        - estimated_seconds between 30 and 120; difficulty_estimate between 0.2 and 0.8.
        """;

    public async Task<GeneratedSkillLevelBank> GenerateAsync(
        AssessmentQuestionGenerationContext context,
        CancellationToken cancellationToken)
    {
        var apiKey = await apiKeyResolver.TryGetApiKeyAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new SkillAssessmentException(
                503,
                "question_bank_unavailable",
                "Assessment questions are not available right now. Please try again in a few minutes.");
        }

        var payload = BuildUserPayload(context);
        var userJson = JsonSerializer.Serialize(payload);
        var maxTokens = Math.Max(options.Value.MaxOutputTokensWriter, 12_288);

        try
        {
            using var document = await client
                .GenerateJsonAsync(apiKey, SystemInstruction, userJson, maxTokens, cancellationToken)
                .ConfigureAwait(false);
            return ParseResponse(document.RootElement);
        }
        catch (Exception ex) when (ex is not SkillAssessmentException)
        {
            logger.LogWarning(ex, "Gemini assessment bank generation failed for {Skill} L{Level}", context.SkillCode, context.Level);
            throw;
        }
    }

    private static object BuildUserPayload(AssessmentQuestionGenerationContext context) =>
        new
        {
            skillCode = context.SkillCode,
            skillName = context.SkillName,
            skillDefinition = context.SkillDefinition,
            level = context.Level,
            targetDescriptor = context.TargetDescriptor,
            previousLevelDescriptor = context.PreviousLevelDescriptor,
            subTopics = context.SubTopics,
            questionsRequired = SkillBankBlueprintDefaults.QuestionsPerLevel,
            expectedSchema = new
            {
                questions = new[]
                {
                    new
                    {
                        questionNumber = 1,
                        subTopicId = "SKILL-L1-ST1",
                        familyKey = "F01",
                        questionStyle = "recall",
                        responseFormat = "single_choice",
                        stem = "…",
                        codeSnippet = (string?)null,
                        snippetLanguage = (string?)null,
                        explanation = "…",
                        difficultyEstimate = 0.3,
                        estimatedSeconds = 45,
                        needsFactRecheck = false,
                        options = new[]
                        {
                            new
                            {
                                label = "A",
                                text = "…",
                                isCorrect = true,
                                correctRank = (int?)null,
                                explanation = "…",
                            },
                        },
                        rubrics = Array.Empty<object>(),
                    },
                },
            },
        };

    private static GeneratedSkillLevelBank ParseResponse(JsonElement root)
    {
        if (!root.TryGetProperty("questions", out var questions) || questions.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException("LLM JSON missing questions array.");

        var parsed = new List<GeneratedAssessmentQuestion>();
        foreach (var item in questions.EnumerateArray())
        {
            var options = new List<GeneratedQuestionOption>();
            if (item.TryGetProperty("options", out var optionsElement) && optionsElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var option in optionsElement.EnumerateArray())
                {
                    options.Add(new GeneratedQuestionOption(
                        option.GetProperty("label").GetString() ?? "",
                        option.GetProperty("text").GetString() ?? "",
                        option.TryGetProperty("isCorrect", out var correct) && correct.GetBoolean(),
                        option.TryGetProperty("correctRank", out var rank) && rank.ValueKind == JsonValueKind.Number
                            ? rank.GetInt16()
                            : null,
                        option.GetProperty("explanation").GetString() ?? ""));
                }
            }

            var rubrics = new List<GeneratedQuestionRubricCriterion>();
            if (item.TryGetProperty("rubrics", out var rubricsElement) && rubricsElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var rubric in rubricsElement.EnumerateArray())
                {
                    rubrics.Add(new GeneratedQuestionRubricCriterion(
                        rubric.TryGetProperty("criterionNo", out var noProp) ? noProp.GetInt16() : (short)(rubrics.Count + 1),
                        rubric.GetProperty("criterion").GetString() ?? "",
                        rubric.GetProperty("maxPoints").GetInt16(),
                        rubric.GetProperty("fullCredit").GetString() ?? "",
                        rubric.GetProperty("partialCredit").GetString() ?? "",
                        rubric.GetProperty("noCredit").GetString() ?? "",
                        rubric.TryGetProperty("exampleStrong", out var strong) ? strong.GetString() : null,
                        rubric.TryGetProperty("exampleWeak", out var weak) ? weak.GetString() : null));
                }
            }

            parsed.Add(new GeneratedAssessmentQuestion(
                item.GetProperty("questionNumber").GetInt32(),
                item.GetProperty("subTopicId").GetString() ?? "",
                item.GetProperty("familyKey").GetString() ?? "",
                item.GetProperty("questionStyle").GetString() ?? "",
                item.GetProperty("responseFormat").GetString() ?? "",
                item.GetProperty("stem").GetString() ?? "",
                item.TryGetProperty("codeSnippet", out var code) && code.ValueKind == JsonValueKind.String ? code.GetString() : null,
                item.TryGetProperty("snippetLanguage", out var lang) && lang.ValueKind == JsonValueKind.String ? lang.GetString() : null,
                item.GetProperty("explanation").GetString() ?? "",
                item.TryGetProperty("difficultyEstimate", out var diff) ? diff.GetDecimal() : 0.5m,
                item.GetProperty("estimatedSeconds").GetInt32(),
                item.TryGetProperty("needsFactRecheck", out var fact) && fact.GetBoolean(),
                options,
                rubrics));
        }

        return new GeneratedSkillLevelBank(parsed);
    }
}