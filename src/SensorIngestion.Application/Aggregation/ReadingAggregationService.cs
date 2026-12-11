using SensorIngestion.Application.Persistence;

namespace SensorIngestion.Application.Aggregation;

// مسئول تقسیم محدوده زمانی به بازه‌ها و محاسبه آمار هر بازه است.
public sealed class ReadingAggregationService(IReadingAggregationStore aggregationStore)
{
    // برای جلوگیری از درخواست‌هایی که خروجی بسیار بزرگی تولید می‌کنند.
    private const int MaximumBucketCount = 10_000;

    public async Task<ReadingAggregationResult> AggregateAsync(
        string deviceId,
        string metric,
        DateTimeOffset from,
        DateTimeOffset to,
        int bucketSizeSeconds,
        CancellationToken cancellationToken = default)
    {
        // شناسه دستگاه نباید خالی باشد.
        if (string.IsNullOrWhiteSpace(deviceId))
            throw new ArgumentException("deviceId is required.", nameof(deviceId));

        // نام کمیت را یکدست می‌کنیم تا مقایسه‌ها به بزرگی و کوچکی حروف وابسته نباشند.
        var normalizedMetric = metric.Trim().ToLowerInvariant();
        if (normalizedMetric is not ("temperature" or "pressure" or "vibration"))
            throw new ArgumentException(
                "metric must be temperature, pressure, or vibration.", nameof(metric));

        // تمام زمان‌های ورودی باید بر مبنای ساعت هماهنگ جهانی باشند.
        if (from.Offset != TimeSpan.Zero || to.Offset != TimeSpan.Zero)
            throw new ArgumentException("from and to must use UTC timestamps.");

        // زمان شروع باید قبل از زمان پایان باشد.
        if (from >= to)
            throw new ArgumentException("from must be earlier than to.");

        // طول بازه نمی‌تواند صفر یا منفی باشد.
        if (bucketSizeSeconds <= 0)
            throw new ArgumentException("bucketSizeSeconds must be greater than zero.");

        // طول هر بازه و کل محدوده را به واحد تیک محاسبه می‌کنیم.
        var bucketTicks = TimeSpan.FromSeconds(bucketSizeSeconds).Ticks;
        var durationTicks = to.UtcTicks - from.UtcTicks;

        // تعداد بازه‌ها را رو به بالا گرد می‌کنیم تا بازه ناقص انتهایی هم ساخته شود.
        var bucketCountLong = (durationTicks + bucketTicks - 1) / bucketTicks;

        // از ساخت تعداد بسیار زیاد بازه و مصرف حافظه بیش از حد جلوگیری می‌کنیم.
        if (bucketCountLong > MaximumBucketCount)
            throw new ArgumentException(
                $"The requested range creates more than {MaximumBucketCount} buckets.");

        var bucketCount = (int)bucketCountLong;

        // فقط داده‌های قابل قبول دستگاه و کمیت مورد نظر را از محل ذخیره‌سازی می‌گیریم.
        var readings = await aggregationStore.GetAcceptableReadingsAsync(
            deviceId.Trim(), normalizedMetric, from, to, cancellationToken);

        // برای هر بازه یک فهرست از مقدارهای حسگر نگه می‌داریم.
        var valuesByBucket = new List<double>[bucketCount];
        foreach (var reading in readings)
        {
            // با اختلاف زمان، شماره بازه‌ای را پیدا می‌کنیم که داده به آن تعلق دارد.
            var index = (int)((reading.Timestamp.UtcTicks - from.UtcTicks) / bucketTicks);
            if (index < 0 || index >= bucketCount)
                continue;

            valuesByBucket[index] ??= [];
            valuesByBucket[index].Add(reading.Value);
        }

        var buckets = new AggregationBucket[bucketCount];
        for (var index = 0; index < bucketCount; index++)
        {
            // زمان شروع هر بازه از زمان آغاز کل درخواست به دست می‌آید.
            var bucketStart = from.AddTicks((long)index * bucketTicks);
            var values = valuesByBucket[index];

            // بازه بدون داده هم در خروجی می‌ماند تا پیوستگی محور زمان حفظ شود.
            if (values is null || values.Count == 0)
            {
                buckets[index] = new AggregationBucket(bucketStart, 0, null, null, null);
                continue;
            }

            // برای بازه دارای داده، تعداد، میانگین، کمینه و بیشینه را محاسبه می‌کنیم.
            buckets[index] = new AggregationBucket(
                bucketStart,
                values.Count,
                values.Average(),
                values.Min(),
                values.Max());
        }

        // نتیجه نهایی همراه با مشخصات محدوده و فهرست بازه‌ها برگردانده می‌شود.
        return new ReadingAggregationResult(
            deviceId.Trim(),
            normalizedMetric,
            from,
            to,
            bucketSizeSeconds,
            buckets);
    }
}
