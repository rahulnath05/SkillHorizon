using Microsoft.Extensions.Options;

namespace SkillHorizon.LearningPath;

public sealed class LearningPathSkillPackPrompts(IOptions<LearningPathOptions> options)
{
    private string? _writer;
    private string? _checker;
    private string? _extender;

    public string WriterInstruction => _writer ??= Load(LearningPathSkillPack.WriterFileName);

    public string CheckerInstruction => _checker ??= Load(LearningPathSkillPack.CheckerFileName);

    public string ExtenderInstruction => _extender ??= Load(LearningPathSkillPack.ExtenderFileName);

    private string Load(string fileName)
    {
        var path = Path.Combine(LearningPathSkillPack.PackRoot(options), fileName);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException(
                $"Skill pack file was not found at '{path}'. Set {LearningPathOptions.SectionName}:SkillPackDirectory.");
        }

        var text = File.ReadAllText(path);
        return StripYamlFrontMatter(text);
    }

    public static string StripYamlFrontMatter(string markdown)
    {
        if (!markdown.StartsWith("---", StringComparison.Ordinal))
            return markdown.Trim();

        var end = markdown.IndexOf("\n---", 3, StringComparison.Ordinal);
        if (end < 0)
            return markdown.Trim();
        return markdown[(end + 4)..].TrimStart();
    }
}