using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using SkillHorizon.Activation;
using SkillHorizon.Hosting;
using SkillHorizon.Workforce;

namespace SkillHorizon.Worker;

public sealed class ProfileAssignmentExpiryWorker : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly SkillHorizonOptions _options;

    public ProfileAssignmentExpiryWorker(IServiceProvider services, IOptions<SkillHorizonOptions> options)
    {
        _services = services;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _services.CreateScope();
                var workflow = scope.ServiceProvider.GetRequiredService<IManagerProfileWorkflow>();
                var waves = scope.ServiceProvider.GetRequiredService<IWaveAdmission>();
                await workflow.ExpirePendingAssignmentsAsync(_options.ZoneId, "worker", stoppingToken).ConfigureAwait(false);
                await AutoAdmitExpired(scope, waves, stoppingToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // The next loop will retry.
            }

            await Task.Delay(TimeSpan.FromHours(6), stoppingToken).ConfigureAwait(false);
        }
    }

    private async Task AutoAdmitExpired(IServiceScope scope, IWaveAdmission waves, CancellationToken cancellationToken)
    {
        var dataSource = scope.ServiceProvider.GetRequiredService<Npgsql.NpgsqlDataSource>();
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT DISTINCT person.employee_id
            FROM workforce.person AS person
            JOIN workforce.profile_assignment AS assignment
                ON assignment.employee_id = person.employee_id
               AND assignment.status = 'auto_accepted'
               AND assignment.decided_at > now() - interval '1 day'
            WHERE person.job_profile_id IS NOT NULL
            """,
            connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var people = new List<string>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            people.Add(reader.GetString(0));
        await reader.CloseAsync().ConfigureAwait(false);

        foreach (var personId in people)
        {
            try
            {
                await waves.AdmitOnProfileAcceptedAsync(
                    _options.ZoneId,
                    personId,
                    "worker",
                    Guid.NewGuid().ToString(),
                    cancellationToken).ConfigureAwait(false);
            }
            catch (InvalidOperationException)
            {
                // Budget or wave missing; skip until the next cycle.
            }
        }
    }
}