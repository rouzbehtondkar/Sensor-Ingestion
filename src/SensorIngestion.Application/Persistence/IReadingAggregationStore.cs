using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Persistence;

public interface IReadingAggregationStore
{
    Task<IReadOnlyList<SensorReading>> GetAcceptableReadingsAsync(
        string deviceId,
        string metric,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default);
}
