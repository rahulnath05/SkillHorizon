using System.Text.Json;

namespace SkillHorizon.LearningPath;

internal static class LessonSectionContent
{
    public const string IntroSectionId = "intro";
    public const string RecapSectionId = "recap";

    public static LessonExtenderSectionContext ResolveSection(JsonElement lessonRoot, string sectionId)
    {
        if (string.Equals(sectionId, IntroSectionId, StringComparison.Ordinal))
            return new LessonExtenderSectionContext(IntroSectionId, "Introduction", null);

        if (string.Equals(sectionId, RecapSectionId, StringComparison.Ordinal))
            return new LessonExtenderSectionContext(RecapSectionId, "Recap", null);

        foreach (var section in lessonRoot.GetProperty("sub_topics").EnumerateArray())
        {
            var id = section.GetProperty("sub_topic_id").GetString() ?? "";
            if (!string.Equals(id, sectionId, StringComparison.Ordinal))
                continue;
            var title = section.TryGetProperty("title", out var titleProp) ? titleProp.GetString() ?? id : id;
            var description = section.TryGetProperty("description", out var desc) ? desc.GetString() : null;
            return new LessonExtenderSectionContext(id, title, description);
        }

        throw new InvalidOperationException($"Section '{sectionId}' was not found in this lesson.");
    }

    public static JsonElement ExtractSectionPayload(JsonElement lessonRoot, string sectionId)
    {
        if (string.Equals(sectionId, IntroSectionId, StringComparison.Ordinal))
        {
            var intro = lessonRoot.TryGetProperty("introduction", out var introProp)
                ? introProp
                : lessonRoot.TryGetProperty("intro", out var alt) ? alt : default;
            if (intro.ValueKind != JsonValueKind.Undefined)
                return intro.Clone();
            return JsonSerializer.SerializeToElement(new { summary = lessonRoot.TryGetProperty("title", out var t) ? t.GetString() : "Introduction" });
        }

        if (string.Equals(sectionId, RecapSectionId, StringComparison.Ordinal))
        {
            if (lessonRoot.TryGetProperty("recap", out var recap))
                return recap.Clone();
            return JsonSerializer.SerializeToElement(new { summary = "Recap of this level." });
        }

        foreach (var section in lessonRoot.GetProperty("sub_topics").EnumerateArray())
        {
            if (string.Equals(section.GetProperty("sub_topic_id").GetString(), sectionId, StringComparison.Ordinal))
                return section.Clone();
        }

        throw new InvalidOperationException($"Section '{sectionId}' was not found in this lesson.");
    }
}