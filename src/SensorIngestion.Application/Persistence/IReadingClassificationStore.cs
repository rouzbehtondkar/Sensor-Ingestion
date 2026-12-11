using SensorIngestion.Application.Processing;

namespace SensorIngestion.Application.Persistence;

// قرارداد ذخیره نتیجه ارزیابی و طبقه‌بندی داده‌های حسگر.
public interface IReadingClassificationStore
{
    // طبقه‌بندی داده‌ها را ذخیره یا به‌روزرسانی می‌کند.
    Task SaveClassificationsAsync(
        IReadOnlyList<ClassifiedReading> readings,
        CancellationToken cancellationToken = default);
}
