using SensorIngestion.Application.Alerts;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Infrastructure.Alerts;

public sealed class InMemoryAlertStore : IAlertStore
{
    private readonly object _sync = new();
    private readonly HashSet<Guid> _knownAlertIds = [];
    private readonly List<Alert> _alerts = [];

    public Task<bool> TryAddAsync(
        Alert alert,
        TimeSpan cooldown,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            if (_knownAlertIds.Contains(alert.Id))
                return Task.FromResult(false);

            var previousAlert = _alerts
                .Where(item => item.RuleId == alert.RuleId &&
                    item.DeviceId == alert.DeviceId &&
                    item.Metric == alert.Metric)
                .OrderByDescending(item => item.EndTimestamp)
                .FirstOrDefault();

            if (previousAlert is not null &&
                alert.StartTimestamp - previousAlert.EndTimestamp <= cooldown)
                return Task.FromResult(false);

            _knownAlertIds.Add(alert.Id);
            _alerts.Add(alert);
            return Task.FromResult(true);
        }
    }
}
