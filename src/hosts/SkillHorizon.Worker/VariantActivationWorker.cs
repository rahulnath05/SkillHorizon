using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SkillHorizon.Hosting;
using SkillHorizon.JobRoles;

namespace SkillHorizon.Worker;

public sealed class VariantActivationWorker : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly SkillHorizonOptions _options;

    public VariantActivationWorker(IServiceProvider services, IOptions<SkillHorizonOptions> options)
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
                var roles = scope.ServiceProvider.GetRequiredService<IJobRoles>();
                _ = await roles.ProcessDueScheduledActivationsAsync("worker:" + _options.ZoneId, stoppingToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // The next loop will retry.
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken).ConfigureAwait(false);
        }
    }
}