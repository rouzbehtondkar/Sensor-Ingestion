using SensorIngestion.Application.Processing;

namespace SensorIngestion.Application.Persistence;

public interface IReadingClassificationStore
{
    Task SaveClassificationsAsync(
        IReadOnlyList<ClassifiedReading> readings,
        CancellationToken cancellationToken = default);
}
