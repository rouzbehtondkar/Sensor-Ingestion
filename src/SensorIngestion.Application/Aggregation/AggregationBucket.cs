namespace SensorIngestion.Application.Aggregation;

// این رکورد خلاصه آماری یک بازه زمانی کوچک از داده‌های حسگر را نگه می‌دارد.
public sealed record AggregationBucket(
    DateTimeOffset Start, // زمان شروع این بازه
    int Count, // تعداد داده‌هایی که در این بازه قرار گرفته‌اند
    double? Average, // میانگین مقدارها؛ اگر داده‌ای نباشد تهی است
    double? Min, // کمترین مقدار ثبت‌شده در بازه
    double? Max); // بیشترین مقدار ثبت‌شده در بازه
