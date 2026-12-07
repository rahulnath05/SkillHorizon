namespace SkillHorizon.Hosting;

public static class DevelopmentIdentityParser
{
    public static IReadOnlyList<DevelopmentIdentity> Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return [];

        var identities = new List<DevelopmentIdentity>();
        foreach (var entry in raw.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = entry.Split('|');
            if (parts.Length != 3 || parts.Any(part => string.IsNullOrWhiteSpace(part)))
            {
                throw new InvalidOperationException(
                    $"Development identity '{entry}' must be subject|legalEntity|displayName.");
            }

            // "load-{1..1000}|LE-LOCAL|Load person" expands to load-1 .. load-1000,
            // the people the local load test signs in as.
            var subject = parts[0].Trim();
            var range = System.Text.RegularExpressions.Regex.Match(subject, @"\{(\d+)\.\.(\d+)\}");
            if (range.Success)
            {
                var from = int.Parse(range.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                var to = int.Parse(range.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
                if (to < from || to - from > 100_000)
                    throw new InvalidOperationException($"Development identity range '{entry}' is not a usable range.");
                for (var number = from; number <= to; number++)
                {
                    var expanded = subject.Replace(range.Value, number.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);
                    identities.Add(new DevelopmentIdentity(expanded, parts[1].Trim(), $"{parts[2].Trim()} {number}"));
                }

                continue;
            }

            identities.Add(new DevelopmentIdentity(subject, parts[1].Trim(), parts[2].Trim()));
        }

        return identities;
    }
}
