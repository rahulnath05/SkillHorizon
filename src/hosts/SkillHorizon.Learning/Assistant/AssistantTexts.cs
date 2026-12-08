using System.Collections.Concurrent;
using System.Globalization;
using Npgsql;

namespace SkillHorizon.Learning.Assistant;

/// <summary>
/// Everything the assistant says in fixed wording, read from progress.assistant_text.
/// A body may hold {placeholders}; the code fills them. A key with no row shows as
/// [key], so a missing text is visible instead of silently blank.
/// </summary>
public sealed class AssistantTexts
{
    private readonly IReadOnlyDictionary<string, string> _rows;

    public AssistantTexts(IReadOnlyDictionary<string, string> rows) => _rows = rows;

    public static readonly AssistantTexts Empty = new(new Dictionary<string, string>());

    public string Say(string key, params (string Name, object? Value)[] values)
    {
        var body = _rows.TryGetValue(key, out var text) ? text : "[" + key + "]";
        foreach (var (name, value) in values)
            body = body.Replace("{" + name + "}", Convert.ToString(value, CultureInfo.InvariantCulture), StringComparison.Ordinal);
        return body;
    }

    /// <summary>"3 skills": the noun row holds "singular|plural".</summary>
    public string Count(int count, string noun)
    {
        var forms = Say("noun." + noun).Split('|');
        var word = count == 1 || forms.Length == 1 ? forms[0] : forms[1];
        return $"{count} {word}";
    }

    public string Date(DateOnly date) =>
        date.ToString(_rows.TryGetValue("format.date", out var format) && format.Length > 0 ? format : "d MMMM yyyy", CultureInfo.InvariantCulture);

    public string Date(DateTimeOffset time) => Date(DateOnly.FromDateTime(time.UtcDateTime));

    /// <summary>"L2 Working": the number and the name, so the scale reads at a glance.</summary>
    public string Level(int rank, string name) =>
        string.IsNullOrWhiteSpace(name) ? Say("level.not-measured") : Say("level.label", ("rank", rank), ("name", name));

    public string Gap(int levels) => levels == 1 ? Say("gap.one") : Say("gap.many", ("levels", levels));

    public IReadOnlyList<string> List(string key) =>
        Say(key).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

/// <summary>Reads the text table, cached briefly so an edit in Studio shows within a minute.</summary>
public sealed class AssistantTextStore
{
    private static readonly TimeSpan Fresh = TimeSpan.FromSeconds(30);
    private readonly NpgsqlDataSource _progress;
    private readonly ConcurrentDictionary<string, (AssistantTexts Texts, DateTimeOffset Until)> _cache = new();

    public AssistantTextStore(NpgsqlDataSource progress) => _progress = progress;

    public async Task<AssistantTexts> CurrentAsync(CancellationToken cancellationToken)
    {
        if (_cache.TryGetValue("all", out var cached) && cached.Until > DateTimeOffset.UtcNow)
            return cached.Texts;
        var rows = new Dictionary<string, string>(StringComparer.Ordinal);
        await using var connection = await _progress.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand("SELECT text_key, body FROM progress.assistant_text", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            rows[reader.GetString(0)] = reader.GetString(1);
        var texts = new AssistantTexts(rows);
        _cache["all"] = (texts, DateTimeOffset.UtcNow + Fresh);
        return texts;
    }

    public void Forget() => _cache.Clear();
}
