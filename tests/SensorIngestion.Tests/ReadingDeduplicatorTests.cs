using SensorIngestion.Application.Ingestion;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Tests;

public sealed class ReadingDeduplicatorTests
{
    [Fact]
    public void TryAdd_SameKeyTwice_KeepsFirstReadingOnly()
    {
        var deduplicator = new ReadingDeduplicator();
        var timestamp = DateTimeOffset.Parse("2026-01-01T10:00:00Z");
        var first = new SensorReading("PUMP-01", "temperature", timestamp, 80, 1);
        var duplicate = new SensorReading("PUMP-01", "temperature", timestamp, 85, 1);

        Assert.True(deduplicator.TryAdd(first));
        Assert.False(deduplicator.TryAdd(duplicate));
        Assert.Equal(1, deduplicator.UniqueReadingCount);
    }

    [Fact]
    public void TryAdd_DifferentSequence_AcceptsBothReadings()
    {
        var deduplicator = new ReadingDeduplicator();
        var timestamp = DateTimeOffset.Parse("2026-01-01T10:00:00Z");
        var first = new SensorReading("PUMP-01", "temperature", timestamp, 80, 1);
        var second = new SensorReading("PUMP-01", "temperature", timestamp, 85, 2);

        Assert.True(deduplicator.TryAdd(first));
        Assert.True(deduplicator.TryAdd(second));
        Assert.Equal(2, deduplicator.UniqueReadingCount);
    }
}
