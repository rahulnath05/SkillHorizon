using System.Text.Json;
using System.Text.RegularExpressions;

namespace SkillHorizon.LearningPath;

internal static partial class LessonExtenderOutputValidators
{
    private static readonly Regex UrlPattern = UrlRegex();

    public static void EnsureExtra(JsonElement root, string skillCode, short level, string sectionId, string extraType)
    {
        RequireProperty(root, "schema_version", "lesson-extra-1.0");
        RequireProperty(root, "job", "extra");
        RequireProperty(root, "skill_id", skillCode);
        RequireNumber(root, "level", level);
        RequireProperty(root, "section_id", sectionId);
        RequireProperty(root, "extra_type", extraType);
        if (!root.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Object)
            throw new InvalidOperationException("Extra content object is required.");

        switch (extraType)
        {
            case "more_examples":
                var examples = content.GetProperty("examples");
                if (examples.GetArrayLength() is < 1 or > 2)
                    throw new InvalidOperationException("more_examples requires 1 or 2 examples.");
                break;
            case "explain_simpler":
            case "go_deeper":
                EnsureParagraphCount(content, 2, 4);
                break;
            case "extra_exercise":
                if (!content.TryGetProperty("model_answer", out _))
                    throw new InvalidOperationException("extra_exercise requires model_answer.");
                break;
        }
    }

    public static void EnsureQuestion(JsonElement root, string skillCode, short level, string sectionId)
    {
        RequireProperty(root, "schema_version", "lesson-answer-1.0");
        RequireProperty(root, "job", "question");
        RequireProperty(root, "skill_id", skillCode);
        RequireNumber(root, "level", level);
        RequireProperty(root, "section_id", sectionId);
        if (!root.TryGetProperty("answer", out var answer) || answer.ValueKind != JsonValueKind.String)
            throw new InvalidOperationException("Question answer text is required.");
        _ = root.GetProperty("in_scope").GetBoolean();
    }

    public static void EnsureWhereNext(JsonElement root, string skillCode, short level)
    {
        RequireProperty(root, "schema_version", "lesson-where-next-1.0");
        RequireProperty(root, "job", "where_next");
        RequireProperty(root, "skill_id", skillCode);
        RequireNumber(root, "level", level);
        var topics = root.GetProperty("topics");
        var docs = root.GetProperty("docs");
        if (topics.GetArrayLength() is < 3 or > 5)
            throw new InvalidOperationException("where_next requires 3 to 5 topics.");
        if (docs.GetArrayLength() is < 2 or > 4)
            throw new InvalidOperationException("where_next requires 2 to 4 docs.");
        foreach (var item in topics.EnumerateArray().Concat(docs.EnumerateArray()))
        {
            var text = item.GetString() ?? "";
            if (UrlPattern.IsMatch(text))
                throw new InvalidOperationException("where_next must not contain URLs.");
        }
    }

    private static void EnsureParagraphCount(JsonElement content, int min, int max)
    {
        var paragraphs = content.GetProperty("paragraphs");
        var count = paragraphs.GetArrayLength();
        if (count < min || count > max)
            throw new InvalidOperationException($"Expected {min} to {max} paragraphs.");
    }

    private static void RequireProperty(JsonElement root, string name, string expected)
    {
        if (!root.TryGetProperty(name, out var prop) || prop.GetString() != expected)
            throw new InvalidOperationException($"Field '{name}' must be '{expected}'.");
    }

    private static void RequireNumber(JsonElement root, string name, short expected)
    {
        if (!root.TryGetProperty(name, out var prop) || !prop.TryGetInt32(out var value) || value != expected)
            throw new InvalidOperationException($"Field '{name}' must be {expected}.");
    }

    [GeneratedRegex(@"https?://|www\.", RegexOptions.IgnoreCase)]
    private static partial Regex UrlRegex();
}