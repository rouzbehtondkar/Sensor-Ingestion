namespace SensorIngestion.Application.Aggregation;

// خروجی کامل درخواست تجمیع داده‌های یک حسگر را نمایش می‌دهد.
public sealed record ReadingAggregationResult(
    string DeviceId, // شناسه دستگاه مورد بررسی
    string Metric, // نوع کمیت اندازه‌گیری‌شده
    DateTimeOffset From, // ابتدای محدوده زمانی درخواست
    DateTimeOffset To, // انتهای محدوده زمانی درخواست
    int BucketSizeSeconds, // طول هر بازه بر حسب ثانیه
    IReadOnlyList<AggregationBucket> Buckets); // آمار محاسبه‌شده برای تمام بازه‌ها
