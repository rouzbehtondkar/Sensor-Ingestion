using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Application.Ingestion;

// مسئول تشخیص قرائت‌های تکراری در طول یک عملیات ورود اطلاعات است.
public sealed class ReadingDeduplicator
{
    // کلید قرائت‌هایی که قبلاً دیده‌ایم در این مجموعه نگهداری می‌شود.
    private readonly HashSet<SensorReadingKey> _seenKeys = [];

    // قرائت را بررسی می‌کند؛ اگر کلید آن جدید باشد true و اگر قبلاً دیده شده باشد false برمی‌گرداند.
    public bool TryAdd(SensorReading reading)
    {
        // ورودی null مجاز نیست؛ در صورت دریافت آن خطای مشخص ایجاد می‌کنیم.
        ArgumentNullException.ThrowIfNull(reading);
        // HashSet خودش بررسی می‌کند کلید قبلاً وجود داشته یا نه و در صورت جدید بودن آن را اضافه می‌کند.
        return _seenKeys.Add(reading.Key);
    }

    // تعداد کل قرائت‌های یکتایی که تا این لحظه دیده شده‌اند.
    public int UniqueReadingCount => _seenKeys.Count;
}
