using Microsoft.Extensions.Options;
using Npgsql;
using SkillHorizon.Activation;
using SkillHorizon.Benchmark;
using SkillHorizon.Hosting;

namespace SkillHorizon.Api;

/// <summary>
/// Slice 20.5. Local and load-test zones only: creates people load-1 .. load-N
/// with the employee workspace and admits them to one wave on the data analyst
/// benchmark, so the load test signs in as real people and takes real sittings.
/// Off unless SkillHorizon:LoadTestPeople is above zero.
/// </summary>
public sealed class LoadPeopleFixture
{
    private readonly NpgsqlDataSource _domain;
    private readonly IWaveAdmission _waves;
    private readonly IBenchmarkAuthoring _benchmarks;
    private readonly SkillHorizonOptions _options;
    private readonly ILogger<LoadPeopleFixture> _logger;

    public LoadPeopleFixture(NpgsqlDataSource domain, IWaveAdmission waves, IBenchmarkAuthoring benchmarks, IOptions<SkillHorizonOptions> options, ILogger<LoadPeopleFixture> logger)
    {
        _domain = domain;
        _waves = waves;
        _benchmarks = benchmarks;
        _options = options.Value;
        _logger = logger;
    }

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var count = _options.LoadTestPeople;
        if (count <= 0)
            return;

        var people = Enumerable.Range(1, count).Select(number => $"load-{number}").ToArray();
        await using (var connection = await _domain.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
        {
            await using var grants = new NpgsqlCommand(
                """
                INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)
                SELECT gen_random_uuid(), subject, 'employee', now() FROM unnest($1::text[]) AS subject
                ON CONFLICT (subject_id, workspace) DO NOTHING
                """,
                connection);
            grants.Parameters.AddWithValue(people);
            await grants.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        var published = await _benchmarks.PublishedAsync(cancellationToken).ConfigureAwait(false);
        var current = published
            .Where(version => version.Status == "published" && version.ProfileCode == "data-analyst")
            .OrderByDescending(version => version.VersionNumber)
            .FirstOrDefault();
        if (current is null)
            return;

        var admitted = people.Where(person => _waves.CurrentWaveAsync(person, cancellationToken).GetAwaiter().GetResult() is null).ToArray();
        if (admitted.Length == 0)
            return;

        await _waves.EnsureBudgetAsync(_options.ZoneId, Math.Max(_options.ZoneSittingBudget, count + 100), cancellationToken).ConfigureAwait(false);
        foreach (var chunk in admitted.Chunk(5000))
            await _waves.AdmitAsync(_options.ZoneId, current.BenchmarkVersionId, chunk, "person-ld", "load-people-fixture", cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("load.people admitted={Count}", admitted.Length);
    }
}
