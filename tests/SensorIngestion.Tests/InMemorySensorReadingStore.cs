using SensorIngestion.Application.Persistence;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Tests;

internal sealed class InMemorySensorReadingStore : ISensorReadingStore
{
    private readonly HashSet<SensorReadingKey> _keys = [];

    public Task<int> SaveNewReadingsAsync(
        IReadOnlyList<SensorReading> readings,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var added = 0;

        foreach (var reading in readings)
        {
            if (_keys.Add(reading.Key))
                added++;
        }

        return Task.FromResult(added);
    }
}
