using Npgsql;
using SkillHorizon.Taxonomy;

namespace SkillHorizon.Api;

internal static class TaxonomyLearningGuard
{
    public static async Task EnsureSkillsOnlyAsync(
        NpgsqlDataSource dataSource,
        TaxonomyDraft draft,
        CancellationToken cancellationToken)
    {
        var proposed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var practice in draft.Practices)
        {
            foreach (var competency in practice.Competencies)
            {
                var code = competency.Code.Trim();
                if (code.Length > 0)
                    proposed.Add(code);
            }
        }

        if (proposed.Count == 0)
            return;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            "SELECT code FROM taxonomy.competency",
            connection);
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            known.Add(reader.GetString(0));

        foreach (var code in proposed)
        {
            if (!known.Contains(code))
                throw new InvalidOperationException($"Competency '{code}' is not in the catalogue. Ask platform admin to create it first.");
        }
    }
}