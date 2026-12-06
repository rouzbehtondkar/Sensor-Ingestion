using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Alerts;

public interface IAlertStore
{
    Task<bool> TryAddAsync(Alert alert, TimeSpan cooldown, CancellationToken cancellationToken = default);
}
