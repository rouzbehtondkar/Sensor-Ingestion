using Microsoft.EntityFrameworkCore;
using SensorIngestion.Application.Persistence;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.Enums;

namespace SensorIngestion.Infrastructure.Persistence;

// داده‌های قابل قبول را از SQL Server برای سرویس محاسبه آمار بازه‌ای دریافت می‌کند.
public sealed class SqlServerReadingAggregationStore(
    SensorIngestionDbContext dbContext) : IReadingAggregationStore
{
    public async Task<IReadOnlyList<SensorReading>> GetAcceptableReadingsAsync(
        string deviceId,
        string metric,
        DateTimeOffset fromTimestamp,
        DateTimeOffset toTimestamp,
        CancellationToken cancellationToken = default)
    {
        // داده خام و نتیجه طبقه‌بندی با کلید مرکب مشترک به هم متصل می‌شوند.
        var query =
            from reading in dbContext.SensorReadings.AsNoTracking()
            join classification in dbContext.ReadingClassifications.AsNoTracking()
                on new
                {
                    reading.DeviceId,
                    reading.Metric,
                    reading.Timestamp,
                    reading.Sequence
                }
                equals new
                {
                    classification.DeviceId,
                    classification.Metric,
                    classification.Timestamp,
                    classification.Sequence
                }
            // فقط دستگاه، کمیت، محدوده زمانی و داده‌های قابل قبول انتخاب می‌شوند.
            // زمان پایان در این محدوده قرار نمی‌گیرد؛ بنابراین بازه به شکل [from,to) است.
            where reading.DeviceId == deviceId &&
                reading.Metric == metric &&
                reading.Timestamp >= fromTimestamp &&
                reading.Timestamp < toTimestamp &&
                classification.Classification == ReadingClassification.Acceptable
            select reading;

        // چون عملیات فقط خواندن است، رهگیری موجودیت‌ها غیرفعال شده است.
        return await query.ToListAsync(cancellationToken);
    }
}
