namespace SensorIngestion.Application.Aggregation;

public sealed record ReadingAggregationResult(
    string DeviceId,
    string Metric,
    DateTimeOffset From,
    DateTimeOffset To,
    int BucketSizeSeconds,
    IReadOnlyList<AggregationBucket> Buckets);
