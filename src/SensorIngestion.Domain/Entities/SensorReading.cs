using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Domain.Entities;

public sealed record SensorReading(
    string DeviceId,
    string Metric,
    DateTimeOffset Timestamp,
    double Value,
    int Sequence)
{
    public SensorReadingKey Key => new(DeviceId, Metric, Timestamp, Sequence);
}
