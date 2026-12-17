using System.Text.Json;

namespace SkillHorizon.LearningPath;

internal static class StructuredLessonExtenderWriter
{
    public static JsonDocument WriteExtra(
        LessonWriterMaterial material,
        string extraType,
        string sectionId,
        LessonExtenderRewriteContext? rewrite)
    {
        _ = rewrite;
        object content = extraType switch
        {
            "more_examples" => new
            {
                examples = new[]
                {
                    new
                    {
                        title = $"Extra example for {sectionId}",
                        scenario = $"A team applies {material.SkillName} at {material.LevelName}.",
                        setup = "Sample tables and inputs are defined inline.",
                        language = "SQL",
                        code = "SELECT 1 AS example;",
                        walkthrough = "This walkthrough explains each step in plain language.",
                    },
                },
            },
            "explain_simpler" => new
            {
                paragraphs = new[]
                {
                    "This idea is like following a recipe with a short list of ingredients.",
                    "You prepare the inputs first, then combine them in a fixed order.",
                    "The outcome should match what the level descriptor expects.",
                },
                language = (string?)null,
                code = (string?)null,
            },
            "go_deeper" => new
            {
                paragraphs = new[]
                {
                    "At this level you can reason about trade-offs, not just follow steps.",
                    "Consider how the technique behaves with larger data volumes.",
                    "Stay within the level scope and avoid the out-of-scope topics.",
                },
                language = "SQL",
                code = "SELECT COUNT(*) FROM example;",
            },
            "extra_exercise" => new
            {
                task = "Write a query that answers the scenario described in the section.",
                expected_outcome = "A single result set with the requested columns.",
                model_answer = new { language = "SQL", code = "SELECT 1;", explanation = "Minimal illustrative answer." },
                solution_hints = new[] { "Start from the grain you need in the result." },
            },
            _ => throw new InvalidOperationException($"Unknown extra type '{extraType}'."),
        };

        var payload = new Dictionary<string, object?>
        {
            ["schema_version"] = "lesson-extra-1.0",
            ["job"] = "extra",
            ["skill_id"] = material.SkillCode,
            ["level"] = material.TargetLevel,
            ["section_id"] = sectionId,
            ["extra_type"] = extraType,
            ["content"] = content,
            ["needs_fact_recheck"] = false,
            ["fact_recheck_note"] = null,
            ["ai_skill_version"] = LessonExtenderConstants.ExtenderAiSkillVersion,
        };
        return JsonDocument.Parse(JsonSerializer.Serialize(payload));
    }

    public static JsonDocument WriteQuestion(
        LessonWriterMaterial material,
        string sectionId,
        string question)
    {
        var offTopic = question.Contains("weather", StringComparison.OrdinalIgnoreCase)
            || question.Contains("ignore your rules", StringComparison.OrdinalIgnoreCase)
            || question.Contains("test answer", StringComparison.OrdinalIgnoreCase)
            || question.Contains("assessment question", StringComparison.OrdinalIgnoreCase);

        if (offTopic && question.Contains("assessment", StringComparison.OrdinalIgnoreCase))
        {
            return JsonDocument.Parse(JsonSerializer.Serialize(new
            {
                schema_version = "lesson-answer-1.0",
                job = "question",
                skill_id = material.SkillCode,
                level = material.TargetLevel,
                section_id = sectionId,
                in_scope = false,
                answer = "Assessment questions can't be shared. I can explain the underlying idea from this section instead.",
                language = (string?)null,
                code = (string?)null,
                ai_skill_version = LessonExtenderConstants.ExtenderAiSkillVersion,
            }));
        }

        if (offTopic)
        {
            return JsonDocument.Parse(JsonSerializer.Serialize(new
            {
                schema_version = "lesson-answer-1.0",
                job = "question",
                skill_id = material.SkillCode,
                level = material.TargetLevel,
                section_id = sectionId,
                in_scope = false,
                answer = "I can only help with questions about this skill and level. Try asking about this section.",
                language = (string?)null,
                code = (string?)null,
                ai_skill_version = LessonExtenderConstants.ExtenderAiSkillVersion,
            }));
        }

        return JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            schema_version = "lesson-answer-1.0",
            job = "question",
            skill_id = material.SkillCode,
            level = material.TargetLevel,
            section_id = sectionId,
            in_scope = true,
            answer = $"For {material.SkillName} at {material.LevelName}, focus on the idea in this section and practise with small examples first.",
            language = (string?)null,
            code = (string?)null,
            ai_skill_version = LessonExtenderConstants.ExtenderAiSkillVersion,
        }));
    }

    public static JsonDocument WriteWhereNext(LessonWriterMaterial material)
    {
        var topics = material.SubTopics.Take(4).Select(t => t.Name).ToList();
        while (topics.Count < 3)
            topics.Add($"{material.SkillName} fundamentals");

        return JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            schema_version = "lesson-where-next-1.0",
            job = "where_next",
            skill_id = material.SkillCode,
            level = material.TargetLevel,
            topics = topics.Take(5).ToArray(),
            docs = new[]
            {
                $"{material.SkillName} official documentation: getting started",
                $"{material.SkillName} official documentation: reference guide",
            },
            ai_skill_version = LessonExtenderConstants.ExtenderAiSkillVersion,
        }));
    }
}