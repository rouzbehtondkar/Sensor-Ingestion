using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Domain.Entities;

// این رکورد یک اندازه‌گیری واقعی ثبت‌شده توسط یک حسگر را نمایش می‌دهد.
public sealed record SensorReading(
    // شناسه یکتای دستگاهی که داده را فرستاده است.
    string DeviceId,
    // نام شاخص اندازه‌گیری‌شده؛ مانند دما، فشار یا لرزش.
    string Metric,
    // زمان رخ دادن اندازه‌گیری، همراه با منطقه زمانی.
    DateTimeOffset Timestamp,
    // مقدار عددی اندازه‌گیری‌شده توسط حسگر.
    double Value,
    // شماره توالی برای تشخیص چند داده متعلق به یک زمان یکسان.
    int Sequence)
{
    // کلید یکتای قرائت را از چهار مشخصه هویتی آن می‌سازیم.
    // این کلید برای جلوگیری از ذخیره دوباره یک قرائت استفاده می‌شود.
    public SensorReadingKey Key => new(DeviceId, Metric, Timestamp, Sequence);
}
