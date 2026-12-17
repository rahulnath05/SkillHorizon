using System.Text.Json;
using Microsoft.Extensions.Options;

namespace SkillHorizon.LearningPath;

public sealed class FileBackedLearningPathAiCompletion(
    IOptions<LearningPathOptions> options,
    LessonWriterInvocationCounter writerInvocations) : ILearningPathAiCompletion
{
    private const string WriterFileName = LearningPathSkillPack.WriterFileName;
    private const string ExampleFileName = "learning-path-lesson-example-sql-L3.json";

    public Task<JsonDocument> RunLessonWriterAsync(
        LessonWriterMaterial material,
        LessonRewriteContext? rewrite,
        CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        _ = rewrite;
        writerInvocations.Count++;
        var packRoot = SkillPackPathResolver.Resolve(options.Value.SkillPackDirectory);
        var writerPath = Path.Combine(packRoot, WriterFileName);
        if (!File.Exists(writerPath))
        {
            throw new InvalidOperationException(
                $"Lesson writer skill file was not found at '{writerPath}'. Set {LearningPathOptions.SectionName}:SkillPackDirectory.");
        }

        var example = TryLoadExampleLesson(packRoot, material);
        if (example is not null)
            return Task.FromResult(example);

        return Task.FromResult(StructuredLessonDraftWriter.Write(material));
    }

    private JsonDocument? TryLoadExampleLesson(string packRoot, LessonWriterMaterial material)
    {
        if (!string.Equals(material.SkillCode, "PRG-015", StringComparison.Ordinal) || material.TargetLevel != 3)
            return null;

        var examplePath = Path.Combine(packRoot, ExampleFileName);
        if (!File.Exists(examplePath))
            return null;

        using var stream = File.OpenRead(examplePath);
        using var doc = JsonDocument.Parse(stream);
        var expectedIds = material.SubTopics.Select(t => t.Id).ToHashSet(StringComparer.Ordinal);
        var sections = doc.RootElement.GetProperty("sub_topics");
        var filtered = new List<JsonElement>();
        foreach (var section in sections.EnumerateArray())
        {
            var id = section.GetProperty("sub_topic_id").GetString() ?? "";
            if (expectedIds.Contains(id))
                filtered.Add(section.Clone());
        }

        if (filtered.Count != expectedIds.Count)
            return null;

        var ordered = material.SubTopics
            .OrderBy(t => t.SortOrder)
            .Select(t => filtered.First(s => s.GetProperty("sub_topic_id").GetString() == t.Id))
            .ToList();

        var builder = new Dictionary<string, object?>();
        foreach (var property in doc.RootElement.EnumerateObject())
        {
            if (property.NameEquals("sub_topics"))
                builder["sub_topics"] = ordered.Select(CloneToObject).ToArray();
            else if (property.NameEquals("emphasis_order_hint"))
                builder["emphasis_order_hint"] = material.EmphasisSubTopicIds.ToArray();
            else
                builder[property.Name] = CloneToObject(property.Value);
        }

        return JsonDocument.Parse(JsonSerializer.Serialize(builder));
    }

    private static object? CloneToObject(JsonElement element) =>
        JsonSerializer.Deserialize<object>(element.GetRawText());

}