using System.Text.Json;
using Microsoft.Extensions.Options;

namespace SkillHorizon.LearningPath;

public sealed class FileBackedLearningPathAiCompletion(IOptions<LearningPathOptions> options) : ILearningPathAiCompletion
{
    private const string WriterFileName = "learning-path-lesson-writer.md";
    private const string ExampleFileName = "learning-path-lesson-example-sql-L3.json";

    public Task<JsonDocument> RunLessonWriterAsync(LessonWriterMaterial material, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        var packRoot = ResolvePackDirectory();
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

    private string ResolvePackDirectory()
    {
        var configured = options.Value.SkillPackDirectory;
        if (Path.IsPathRooted(configured) && Directory.Exists(configured))
            return configured;

        foreach (var root in RepoRootCandidates())
        {
            var candidate = Path.Combine(root, configured);
            if (Directory.Exists(candidate))
                return candidate;
        }

        return Path.Combine(Directory.GetCurrentDirectory(), configured);
    }

    private static IEnumerable<string> RepoRootCandidates()
    {
        var current = AppContext.BaseDirectory;
        for (var depth = 0; depth < 10 && !string.IsNullOrEmpty(current); depth++)
        {
            yield return current;
            current = Directory.GetParent(current)?.FullName ?? "";
        }

        yield return Directory.GetCurrentDirectory();
    }
}