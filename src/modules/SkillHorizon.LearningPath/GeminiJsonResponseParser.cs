using System.Text.Json;
using System.Text.RegularExpressions;

namespace SkillHorizon.LearningPath;

public static partial class GeminiJsonResponseParser
{
    public static JsonDocument ParseModelJson(string raw)
    {
        var trimmed = raw.Trim();
        trimmed = StripMarkdownFence(trimmed);
        var start = trimmed.IndexOf('{');
        var end = trimmed.LastIndexOf('}');
        if (start < 0 || end <= start)
            throw new InvalidOperationException("The model response did not contain a JSON object.");

        var json = trimmed[start..(end + 1)];
        return JsonDocument.Parse(json);
    }

    private static string StripMarkdownFence(string text)
    {
        var match = FencePattern().Match(text);
        if (!match.Success)
            return text;
        return match.Groups["body"].Value.Trim();
    }

    [GeneratedRegex(@"^```(?:json)?\s*(?<body>[\s\S]*?)\s*```\s*$", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex FencePattern();
}