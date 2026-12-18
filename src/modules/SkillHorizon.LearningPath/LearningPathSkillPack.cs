using Microsoft.Extensions.Options;

namespace SkillHorizon.LearningPath;

public static class LearningPathSkillPack
{
    public const string WriterFileName = "learning-path-lesson-writer.md";
    public const string CheckerFileName = "learning-path-lesson-checker.md";
    public const string ExtenderFileName = "learning-path-lesson-extender.md";

    public static string PackRoot(IOptions<LearningPathOptions> options) =>
        SkillPackPathResolver.Resolve(options.Value.SkillPackDirectory);

    public static string ExtenderPath(IOptions<LearningPathOptions> options) =>
        Path.Combine(PackRoot(options), ExtenderFileName);

    public static void EnsureExtenderPresent(IOptions<LearningPathOptions> options)
    {
        var path = ExtenderPath(options);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException(
                $"Lesson extender skill file was not found at '{path}'. Set {LearningPathOptions.SectionName}:SkillPackDirectory.");
        }
    }
}