using System.Globalization;
using System.Text.RegularExpressions;

namespace SkillHorizon.Learning.Assistant;

public sealed record CheckOutcome(bool Passed, IReadOnlyList<string> Unknown);

// ADR-019. A model reply may word the record; it may not add to it.
// Every number in the reply must appear in the fact sheet or in the person's own question,
// and every level name it uses must be one the record holds for this person.
public static partial class ReplyCheck
{
    public static CheckOutcome Check(string reply, FactSheet facts, string question, IReadOnlyList<string> levelWords)
    {
        var allowed = AllowedNumbers(facts, question);
        var unknown = new List<string>();
        foreach (Match match in NumberPattern().Matches(reply))
        {
            var token = match.Value;
            if (!decimal.TryParse(token, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
                continue;
            if (!allowed.Contains(value))
                unknown.Add(token);
        }

        var levelNames = facts.Skills.SelectMany(skill => new[] { skill.CurrentName, skill.TargetName })
            .Concat(facts.Result?.Skills.Select(skill => skill.LevelName) ?? [])
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var name in levelWords)
        {
            if (levelNames.Contains(name))
                continue;
            if (Regex.IsMatch(reply, $@"\b{Regex.Escape(name)}\b", RegexOptions.IgnoreCase))
                unknown.Add(name);
        }

        return new CheckOutcome(unknown.Count == 0, unknown);
    }

    // levelWords: level names a model tends to invent, from the text table (check.level-words).
    // A name the record holds for this person is allowed.

    private static HashSet<decimal> AllowedNumbers(FactSheet facts, string question)
    {
        var allowed = new HashSet<decimal>();
        void Add(string text)
        {
            foreach (Match match in NumberPattern().Matches(text))
            {
                if (decimal.TryParse(match.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
                    allowed.Add(value);
            }
        }

        // Field by field, so digits inside ids never widen what is allowed.
        foreach (var skill in facts.Skills)
        {
            Add(skill.SkillName);
            Add(skill.CurrentName);
            Add(skill.TargetName);
            allowed.Add(skill.CurrentRank);
            allowed.Add(skill.TargetRank);
        }

        if (facts.Sitting is { } open)
        {
            allowed.Add(open.AreasDone);
            allowed.Add(open.AreaCount);
            allowed.Add(open.AreaCount - open.AreasDone);
        }

        foreach (var skill in facts.Result?.Skills ?? [])
        {
            Add(skill.SkillName);
            Add(skill.LevelName);
            allowed.Add(skill.Rank);
            // A count of 0 comes from results sealed before counts were kept; it is not a fact to repeat.
            if (skill.QuestionsUsed > 0)
                allowed.Add(skill.QuestionsUsed);
        }

        foreach (var step in facts.Path?.Steps ?? [])
            Add(step.Title);
        Add(question);
        // Dates in the record may be written in words; their parts are allowed.
        foreach (var date in Dates(facts))
        {
            allowed.Add(date.Day);
            allowed.Add(date.Month);
            allowed.Add(date.Year);
        }

        // Counts the server computed for the briefing.
        allowed.Add(facts.Skills.Count);
        if (facts.Result is { } result)
        {
            allowed.Add(result.Skills.Count);
            allowed.Add(result.Skills.Count(skill => skill.Measured));
            allowed.Add(result.Skills.Count(skill => !skill.Measured));
        }

        if (facts.Path is { } path)
        {
            allowed.Add(path.Steps.Count);
            allowed.Add(path.Steps.Count(step => step.Status == "assigned"));
            allowed.Add(path.Steps.Count(step => step.Status != "assigned"));
        }

        return allowed;
    }

    private static IEnumerable<DateOnly> Dates(FactSheet facts)
    {
        yield return facts.Today;
        if (facts.Sitting is { } sitting)
            yield return DateOnly.FromDateTime(sitting.OpenedAt.UtcDateTime);
        if (facts.Result is { } result)
            yield return DateOnly.FromDateTime(result.SealedAt.UtcDateTime);
        if (facts.Path is { } path)
        {
            yield return DateOnly.FromDateTime(path.CreatedAt.UtcDateTime);
            foreach (var step in path.Steps)
            {
                if (step.DueOn is { } due)
                    yield return due;
            }
        }
    }

    [GeneratedRegex(@"(?<![\w.])\d+(?:\.\d+)?(?![\w])")]
    private static partial Regex NumberPattern();
}
