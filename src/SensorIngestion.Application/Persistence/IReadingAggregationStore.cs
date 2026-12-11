using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Persistence;

// قرارداد خواندن داده‌های قابل قبول برای محاسبه آمار بازه‌ای.
public interface IReadingAggregationStore
{
    // داده‌های یک دستگاه و کمیت را در محدوده زمانی خواسته‌شده برمی‌گرداند.
    // بازه زمانی از from شامل می‌شود و to شامل نمی‌شود.
    Task<IReadOnlyList<SensorReading>> GetAcceptableReadingsAsync(
        string deviceId,
        string metric,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default);
}
