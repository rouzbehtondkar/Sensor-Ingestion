using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Alerts;

public interface IAlertStore
{
    bool TryAdd(Alert alert, TimeSpan cooldown);
}
