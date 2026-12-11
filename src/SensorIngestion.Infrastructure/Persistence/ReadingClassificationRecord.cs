using SensorIngestion.Domain.Enums;

namespace SensorIngestion.Infrastructure.Persistence;

// مدل ذخیره‌سازی نتیجه طبقه‌بندی در پایگاه داده؛ داده اصلی حسگر در جدول جداگانه قرار دارد.
public sealed class ReadingClassificationRecord
{
    public string DeviceId { get; set; } = string.Empty; // شناسه دستگاه
    public string Metric { get; set; } = string.Empty; // نوع کمیت حسگر
    public DateTimeOffset Timestamp { get; set; } // زمان ثبت داده
    public int Sequence { get; set; } // شماره ترتیبی برای تشخیص داده یکتا
    public ReadingClassification Classification { get; set; } // نتیجه طبقه‌بندی داده
}
