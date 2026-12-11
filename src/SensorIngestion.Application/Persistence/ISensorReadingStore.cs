using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Persistence;

// قرارداد ذخیره داده‌های خام حسگر؛ جزئیات پایگاه داده در این لایه مشخص نمی‌شود.
public interface ISensorReadingStore
{
    // فقط داده‌هایی را ذخیره می‌کند که کلید یکتای آن‌ها از قبل وجود نداشته باشد.
    // عدد خروجی تعداد رکوردهای تازه ذخیره‌شده است.
    Task<int> SaveNewReadingsAsync(
        IReadOnlyList<SensorReading> readings,
        CancellationToken cancellationToken = default);
}
