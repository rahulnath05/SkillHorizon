using System.Text.Json;

namespace SkillHorizon.LearningPath;

/// <summary>Non-AI lesson skeleton used when no canned example exists (step 6 stub path).</summary>
internal static class StructuredLessonDraftWriter
{
    public const string AiSkillVersion = "lesson-writer@1.0.0";

    public static JsonDocument Write(LessonWriterMaterial material)
    {
        var subTopicNodes = new List<object>();
        foreach (var topic in material.SubTopics.OrderBy(t => t.SortOrder))
        {
            subTopicNodes.Add(new
            {
                sub_topic_id = topic.Id,
                title = topic.Name,
                explanation = topic.Description,
                worked_example = new
                {
                    scenario = $"Workplace scenario for {topic.Name}.",
                    setup = (string?)null,
                    language = (string?)null,
                    code = (string?)null,
                    walkthrough = "Walk through the idea in plain language using the setup above.",
                },
                exercise = new
                {
                    task = $"Practice {topic.Name} in a sandbox or reporting copy.",
                    expected_outcome = "You can explain your result and check it against the model answer.",
                    model_answer = new
                    {
                        language = (string?)null,
                        code = (string?)null,
                        explanation = "Compare your work to the descriptor for this level.",
                    },
                    solution_hints = new[] { "Re-read the explanation.", "Check your result against the task wording." },
                },
                common_mistakes = material.TargetDescriptor.CommonMistakes.Take(2).ToArray(),
                estimated_minutes = 10,
                needs_fact_recheck = false,
                fact_recheck_note = (string?)null,
            });
        }

        var introAbility =
            $"After this lesson you will be able to: {material.TargetDescriptor.WhatTheyCanDo}";
        var introWhy =
            $"This matters at work because {material.SkillName} at {material.LevelName} level supports {material.TargetDescriptor.Scope}.";
        var wordCount = CountWords(introAbility) + CountWords(introWhy);

        var payload = new
        {
            schema_version = "lesson-1.0",
            skill_id = material.SkillCode,
            level = material.TargetLevel,
            title = $"{material.SkillName} L{material.TargetLevel}: {material.LevelName}",
            intro = new
            {
                what_you_will_be_able_to_do = introAbility,
                why_it_matters_at_work = introWhy,
                word_count = wordCount,
            },
            sub_topics = subTopicNodes,
            recap = new[] { $"You covered all sub-topics for {material.SkillName} L{material.TargetLevel}." },
            estimated_minutes = Math.Max(20, subTopicNodes.Count * 10),
            emphasis_order_hint = material.EmphasisSubTopicIds.ToArray(),
            needs_fact_recheck = false,
            ai_skill_version = AiSkillVersion,
        };

        return JsonDocument.Parse(JsonSerializer.Serialize(payload));
    }

    private static int CountWords(string text) =>
        text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
}