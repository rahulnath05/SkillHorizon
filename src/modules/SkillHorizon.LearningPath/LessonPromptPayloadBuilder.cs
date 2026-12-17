using System.Text.Json;
using System.Text.Json.Nodes;

namespace SkillHorizon.LearningPath;

public static class LessonPromptPayloadBuilder
{
    private static readonly JsonSerializerOptions SerializeOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false,
    };

    public static string BuildWriterUserJson(LessonWriterMaterial material, LessonRewriteContext? rewrite)
    {
        var root = new JsonObject
        {
            ["skill"] = SkillNode(material),
            ["target_level"] = LevelNode(material.TargetLevel, material.LevelName),
            ["target_descriptor"] = DescriptorNode(material.TargetDescriptor),
            ["previous_descriptor"] = material.PreviousDescriptor is null
                ? null
                : DescriptorNode(material.PreviousDescriptor),
            ["sub_topics"] = SubTopicsNode(material.SubTopics),
            ["emphasis_sub_topic_ids"] = new JsonArray(material.EmphasisSubTopicIds.Select(id => JsonValue.Create(id)).ToArray()),
        };
        if (rewrite is not null)
        {
            root["rewrite"] = new JsonObject
            {
                ["attempt"] = rewrite.Attempt,
                ["fix_instructions"] = new JsonArray(rewrite.FixInstructions.Select(i => JsonValue.Create(i)).ToArray()),
            };
        }

        return root.ToJsonString(SerializeOptions);
    }

    public static string BuildCheckerUserJson(JsonElement lesson, LessonWriterMaterial material, int attempt)
    {
        var root = new JsonObject
        {
            ["lesson"] = JsonNode.Parse(lesson.GetRawText()),
            ["skill"] = SkillNode(material),
            ["target_level"] = LevelNode(material.TargetLevel, material.LevelName),
            ["target_descriptor"] = DescriptorNode(material.TargetDescriptor),
            ["previous_descriptor"] = material.PreviousDescriptor is null
                ? null
                : DescriptorNode(material.PreviousDescriptor),
            ["sub_topics"] = SubTopicsNode(material.SubTopics),
            ["attempt"] = attempt,
        };
        return root.ToJsonString(SerializeOptions);
    }

    public static string BuildCheckerExtraUserJson(
        JsonElement extra,
        LessonWriterMaterial material,
        string extraType,
        string sectionId,
        int attempt)
    {
        var root = new JsonObject
        {
            ["extra"] = JsonNode.Parse(extra.GetRawText()),
            ["extra_type"] = extraType,
            ["section_id"] = sectionId,
            ["skill"] = SkillNode(material),
            ["target_level"] = LevelNode(material.TargetLevel, material.LevelName),
            ["attempt"] = attempt,
        };
        return root.ToJsonString(SerializeOptions);
    }

    public static string BuildExtenderUserJson(LessonExtenderRequest request, LessonExtenderRewriteContext? rewrite)
    {
        var root = new JsonObject
        {
            ["job"] = request.Job,
            ["skill"] = SkillNode(request.Material),
            ["level"] = LevelNode(request.Material.TargetLevel, request.Material.LevelName),
            ["target_descriptor"] = DescriptorNode(request.Material.TargetDescriptor),
            ["previous_descriptor"] = request.Material.PreviousDescriptor is null
                ? null
                : DescriptorNode(request.Material.PreviousDescriptor),
        };

        if (request.Job == "extra")
        {
            root["extra_type"] = request.ExtraType;
            root["section"] = new JsonObject
            {
                ["section_id"] = request.Section!.SectionId,
                ["title"] = request.Section.Title,
                ["description"] = request.Section.Description,
            };
            root["section_content"] = request.SectionContent is { } section
                ? JsonNode.Parse(section.GetRawText())
                : null;
        }
        else if (request.Job == "question")
        {
            root["section"] = new JsonObject
            {
                ["section_id"] = request.Section!.SectionId,
                ["title"] = request.Section.Title,
            };
            root["section_content"] = request.SectionContent is { } section
                ? JsonNode.Parse(section.GetRawText())
                : null;
            root["question"] = request.Question;
        }
        else if (request.Job == "where_next")
        {
            root["lesson"] = request.LessonContent is { } lesson
                ? JsonNode.Parse(lesson.GetRawText())
                : null;
        }

        if (rewrite is not null)
        {
            root["rewrite"] = new JsonObject
            {
                ["attempt"] = rewrite.Attempt,
                ["fix_instructions"] = new JsonArray(rewrite.FixInstructions.Select(i => JsonValue.Create(i)).ToArray()),
            };
        }

        return root.ToJsonString(SerializeOptions);
    }

    private static JsonObject SkillNode(LessonWriterMaterial material) =>
        new()
        {
            ["skill_id"] = material.SkillCode,
            ["name"] = material.SkillName,
            ["technology_area"] = material.TechnologyArea,
            ["skill_group"] = material.SkillGroup,
            ["definition"] = material.Definition,
        };

    private static JsonObject LevelNode(short level, string levelName) =>
        new()
        {
            ["level"] = level,
            ["level_name"] = levelName,
        };

    private static JsonObject DescriptorNode(DescriptorSnapshot descriptor) =>
        new()
        {
            ["id"] = descriptor.Id,
            ["level_name"] = descriptor.LevelName,
            ["what_they_know"] = descriptor.WhatTheyKnow,
            ["what_they_can_do"] = descriptor.WhatTheyCanDo,
            ["independence"] = descriptor.Independence,
            ["scope"] = descriptor.Scope,
            ["out_of_scope"] = descriptor.OutOfScope,
            ["common_mistakes"] = new JsonArray(descriptor.CommonMistakes.Select(m => JsonValue.Create(m)).ToArray()),
        };

    private static JsonArray SubTopicsNode(IReadOnlyList<SubTopicSnapshot> subTopics)
    {
        var array = new JsonArray();
        foreach (var topic in subTopics.OrderBy(t => t.SortOrder))
        {
            array.Add(new JsonObject
            {
                ["id"] = topic.Id,
                ["name"] = topic.Name,
                ["description"] = topic.Description,
                ["sort_order"] = topic.SortOrder,
            });
        }

        return array;
    }
}