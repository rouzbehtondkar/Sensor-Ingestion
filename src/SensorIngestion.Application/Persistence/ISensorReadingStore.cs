using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Persistence;

public interface ISensorReadingStore
{
    Task<int> SaveNewReadingsAsync(
        IReadOnlyList<SensorReading> readings,
        CancellationToken cancellationToken = default);
}
