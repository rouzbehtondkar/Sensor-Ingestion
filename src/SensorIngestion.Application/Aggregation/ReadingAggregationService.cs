using SensorIngestion.Application.Persistence;

namespace SensorIngestion.Application.Aggregation;

public sealed class ReadingAggregationService(IReadingAggregationStore aggregationStore)
{
    private const int MaximumBucketCount = 10_000;

    public async Task<ReadingAggregationResult> AggregateAsync(
        string deviceId,
        string metric,
        DateTimeOffset from,
        DateTimeOffset to,
        int bucketSizeSeconds,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
            throw new ArgumentException("deviceId is required.", nameof(deviceId));

        var normalizedMetric = metric.Trim().ToLowerInvariant();
        if (normalizedMetric is not ("temperature" or "pressure" or "vibration"))
            throw new ArgumentException(
                "metric must be temperature, pressure, or vibration.", nameof(metric));

        if (from.Offset != TimeSpan.Zero || to.Offset != TimeSpan.Zero)
            throw new ArgumentException("from and to must use UTC timestamps.");

        if (from >= to)
            throw new ArgumentException("from must be earlier than to.");

        if (bucketSizeSeconds <= 0)
            throw new ArgumentException("bucketSizeSeconds must be greater than zero.");

        var bucketTicks = TimeSpan.FromSeconds(bucketSizeSeconds).Ticks;
        var durationTicks = to.UtcTicks - from.UtcTicks;
        var bucketCountLong = (durationTicks + bucketTicks - 1) / bucketTicks;

        if (bucketCountLong > MaximumBucketCount)
            throw new ArgumentException(
                $"The requested range creates more than {MaximumBucketCount} buckets.");

        var bucketCount = (int)bucketCountLong;
        var readings = await aggregationStore.GetAcceptableReadingsAsync(
            deviceId.Trim(), normalizedMetric, from, to, cancellationToken);

        var valuesByBucket = new List<double>[bucketCount];
        foreach (var reading in readings)
        {
            var index = (int)((reading.Timestamp.UtcTicks - from.UtcTicks) / bucketTicks);
            if (index < 0 || index >= bucketCount)
                continue;

            valuesByBucket[index] ??= [];
            valuesByBucket[index].Add(reading.Value);
        }

        var buckets = new AggregationBucket[bucketCount];
        for (var index = 0; index < bucketCount; index++)
        {
            var bucketStart = from.AddTicks((long)index * bucketTicks);
            var values = valuesByBucket[index];

            if (values is null || values.Count == 0)
            {
                buckets[index] = new AggregationBucket(bucketStart, 0, null, null, null);
                continue;
            }

            buckets[index] = new AggregationBucket(
                bucketStart,
                values.Count,
                values.Average(),
                values.Min(),
                values.Max());
        }

        return new ReadingAggregationResult(
            deviceId.Trim(),
            normalizedMetric,
            from,
            to,
            bucketSizeSeconds,
            buckets);
    }
}
