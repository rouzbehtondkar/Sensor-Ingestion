using SensorIngestion.Application.Aggregation;
using SensorIngestion.Application.Persistence;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Tests;

public sealed class ReadingAggregationServiceTests
{
    [Fact]
    public async Task AggregateAsync_CreatesBucketsAndIncludesOnlyReadingsInRange()
    {
        var from = DateTimeOffset.Parse("2026-01-01T10:00:00Z");
        var to = from.AddMinutes(3);
        var readings = new[]
        {
            Reading(from.AddSeconds(10), 10, 1),
            Reading(from.AddSeconds(40), 20, 2),
            Reading(from.AddMinutes(2).AddSeconds(5), 50, 3),
            Reading(to, 999, 4)
        };

        var service = new ReadingAggregationService(new InMemoryAggregationStore(readings));

        var result = await service.AggregateAsync(
            "PUMP-01", "TEMPERATURE", from, to, 60);

        Assert.Equal("temperature", result.Metric);
        Assert.Equal(3, result.Buckets.Count);

        Assert.Equal(2, result.Buckets[0].Count);
        Assert.Equal(15d, result.Buckets[0].Average!.Value);
        Assert.Equal(10d, result.Buckets[0].Min!.Value);
        Assert.Equal(20d, result.Buckets[0].Max!.Value);

        Assert.Equal(0, result.Buckets[1].Count);
        Assert.Null(result.Buckets[1].Average);
        Assert.Null(result.Buckets[1].Min);
        Assert.Null(result.Buckets[1].Max);

        Assert.Equal(1, result.Buckets[2].Count);
        Assert.Equal(50d, result.Buckets[2].Average!.Value);
        Assert.Equal(50d, result.Buckets[2].Min!.Value);
        Assert.Equal(50d, result.Buckets[2].Max!.Value);
    }

    [Fact]
    public async Task AggregateAsync_UsesPartialFinalBucketWhenRangeIsNotDivisible()
    {
        var from = DateTimeOffset.Parse("2026-01-01T10:00:00Z");
        var to = from.AddSeconds(130);
        var service = new ReadingAggregationService(new InMemoryAggregationStore([]));

        var result = await service.AggregateAsync(
            "PUMP-01", "temperature", from, to, 60);

        Assert.Equal(3, result.Buckets.Count);
        Assert.Equal(from.AddSeconds(120), result.Buckets[2].Start);
    }

    [Theory]
    [InlineData("", "temperature", 60)]
    [InlineData("PUMP-01", "humidity", 60)]
    [InlineData("PUMP-01", "temperature", 0)]
    public async Task AggregateAsync_RejectsInvalidParameters(
        string deviceId,
        string metric,
        int bucketSizeSeconds)
    {
        var from = DateTimeOffset.Parse("2026-01-01T10:00:00Z");
        var service = new ReadingAggregationService(new InMemoryAggregationStore([]));

        await Assert.ThrowsAsync<ArgumentException>(() => service.AggregateAsync(
            deviceId, metric, from, from.AddMinutes(1), bucketSizeSeconds));
    }

    [Fact]
    public async Task AggregateAsync_RejectsNonUtcTimestamps()
    {
        var from = DateTimeOffset.Parse("2026-01-01T10:00:00+02:00");
        var service = new ReadingAggregationService(new InMemoryAggregationStore([]));

        await Assert.ThrowsAsync<ArgumentException>(() => service.AggregateAsync(
            "PUMP-01", "temperature", from, from.AddMinutes(1), 60));
    }

    private static SensorReading Reading(DateTimeOffset timestamp, double value, int sequence) =>
        new("PUMP-01", "temperature", timestamp, value, sequence);

    private sealed class InMemoryAggregationStore(
        IReadOnlyList<SensorReading> readings) : IReadingAggregationStore
    {
        public Task<IReadOnlyList<SensorReading>> GetAcceptableReadingsAsync(
            string deviceId,
            string metric,
            DateTimeOffset from,
            DateTimeOffset to,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            IReadOnlyList<SensorReading> result = readings
                .Where(reading =>
                    reading.DeviceId == deviceId &&
                    reading.Metric == metric &&
                    reading.Timestamp >= from &&
                    reading.Timestamp < to)
                .ToArray();

            return Task.FromResult(result);
        }
    }
}
