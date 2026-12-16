using System.Text.Json;

namespace SkillHorizon.LearningPath;

public static class LessonWriterOutputValidator
{
    public static void EnsureComplete(JsonElement root, IReadOnlyList<string> expectedSubTopicIds)
    {
        if (!root.TryGetProperty("intro", out var intro))
            throw new InvalidOperationException("Lesson is missing intro.");

        if (!intro.TryGetProperty("what_you_will_be_able_to_do", out _)
            || !intro.TryGetProperty("why_it_matters_at_work", out _))
        {
            throw new InvalidOperationException("Lesson intro is incomplete.");
        }

        if (!root.TryGetProperty("sub_topics", out var sections) || sections.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException("Lesson is missing sub_topics.");

        var found = new HashSet<string>(StringComparer.Ordinal);
        foreach (var section in sections.EnumerateArray())
        {
            if (!section.TryGetProperty("sub_topic_id", out var idProp))
                throw new InvalidOperationException("Lesson section is missing sub_topic_id.");
            var id = idProp.GetString() ?? "";
            found.Add(id);

            RequireNonEmptyString(section, "explanation");
            if (!section.TryGetProperty("worked_example", out var example) || example.ValueKind != JsonValueKind.Object)
                throw new InvalidOperationException($"Lesson section {id} is missing worked_example.");
            RequireNonEmptyString(example, "scenario");
            RequireNonEmptyString(example, "walkthrough");

            if (!section.TryGetProperty("exercise", out var exercise) || exercise.ValueKind != JsonValueKind.Object)
                throw new InvalidOperationException($"Lesson section {id} is missing exercise.");
            RequireNonEmptyString(exercise, "task");
            RequireNonEmptyString(exercise, "expected_outcome");
        }

        foreach (var expected in expectedSubTopicIds)
        {
            if (!found.Contains(expected))
                throw new InvalidOperationException($"Lesson is missing sub-topic section {expected}.");
        }
    }

    private static void RequireNonEmptyString(JsonElement parent, string property)
    {
        if (!parent.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.String
            || string.IsNullOrWhiteSpace(value.GetString()))
        {
            throw new InvalidOperationException($"Lesson field '{property}' is missing or empty.");
        }
    }

    public static string IntroPlainText(JsonElement root)
    {
        var intro = root.GetProperty("intro");
        var ability = intro.GetProperty("what_you_will_be_able_to_do").GetString() ?? "";
        var why = intro.GetProperty("why_it_matters_at_work").GetString() ?? "";
        return $"{ability.Trim()}\n\n{why.Trim()}";
    }
}