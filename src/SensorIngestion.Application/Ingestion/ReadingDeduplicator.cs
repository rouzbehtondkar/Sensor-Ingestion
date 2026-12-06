using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Application.Ingestion;

public sealed class ReadingDeduplicator
{
    private readonly HashSet<SensorReadingKey> _seenKeys = [];

    public bool TryAdd(SensorReading reading)
    {
        ArgumentNullException.ThrowIfNull(reading);
        return _seenKeys.Add(reading.Key);
    }

    public int UniqueReadingCount => _seenKeys.Count;
}
