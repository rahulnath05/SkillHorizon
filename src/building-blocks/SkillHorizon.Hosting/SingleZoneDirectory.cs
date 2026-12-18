using Microsoft.Extensions.Options;

namespace SkillHorizon.Hosting;

/// <summary>
/// One deployment, one zone. Routing and connector status come from configuration, not a separate registry service.
/// </summary>
public sealed class SingleZoneDirectory : IZoneDirectory
{
    private readonly SkillHorizonOptions _options;

    public SingleZoneDirectory(IOptions<SkillHorizonOptions> options)
    {
        _options = options.Value;
    }

    public Task<ZoneRoute?> FindByLegalEntityAsync(string legalEntityId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(legalEntityId))
            return Task.FromResult<ZoneRoute?>(null);

        var zoneId = _options.ZoneId;
        return Task.FromResult<ZoneRoute?>(new ZoneRoute(legalEntityId, zoneId, "active"));
    }

    public Task<bool> HrFeedEnabledAsync(string zoneId, CancellationToken cancellationToken) =>
        Task.FromResult(string.Equals(zoneId, _options.ZoneId, StringComparison.Ordinal));

    public Task<IReadOnlyList<ReferenceSubscription>> ReferenceSubscribersAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReferenceSubscription>>([]);

    public Task<ZoneResidency?> ReadResidencyAsync(string zoneId, CancellationToken cancellationToken)
    {
        if (!string.Equals(zoneId, _options.ZoneId, StringComparison.Ordinal))
            return Task.FromResult<ZoneResidency?>(null);

        var residency = new ZoneResidency(
            zoneId,
            "Local zone",
            "active",
            [new ResidencyEntity("LE-LOCAL", "Local employing entity")]);
        return Task.FromResult<ZoneResidency?>(residency);
    }

    public Task<IReadOnlyList<ConnectorStatus>> ListConnectorsAsync(string zoneId, CancellationToken cancellationToken)
    {
        if (!string.Equals(zoneId, _options.ZoneId, StringComparison.Ordinal))
            return Task.FromResult<IReadOnlyList<ConnectorStatus>>([]);

        IReadOnlyList<ConnectorStatus> connectors =
        [
            new ConnectorStatus(zoneId + "-hr", "hr", true, null)
        ];
        return Task.FromResult(connectors);
    }
}