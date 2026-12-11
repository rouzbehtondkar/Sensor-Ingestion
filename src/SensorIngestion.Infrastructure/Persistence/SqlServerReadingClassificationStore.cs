using System.Data;
using Microsoft.EntityFrameworkCore;
using SensorIngestion.Application.Persistence;
using SensorIngestion.Application.Processing;
using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Infrastructure.Persistence;

// نتیجه ارزیابی داده‌های حسگر را در SQL Server ذخیره یا به‌روزرسانی می‌کند.
public sealed class SqlServerReadingClassificationStore(
    SensorIngestionDbContext dbContext) : IReadingClassificationStore
{
    public async Task SaveClassificationsAsync(
        IReadOnlyList<ClassifiedReading> readings,
        CancellationToken cancellationToken = default)
    {
        // ورودی خالی نیازی به مراجعه به پایگاه داده ندارد.
        if (readings.Count == 0)
            return;

        // تراکنش با سطح Serializable برای کاهش تداخل عملیات هم‌زمان استفاده می‌شود.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);

        // شناسه دستگاه‌ها، کمیت‌ها و محدوده زمانی ورودی را برای محدود کردن جست‌وجو استخراج می‌کنیم.
        var deviceIds = readings.Select(item => item.Reading.DeviceId).Distinct().ToArray();
        var metrics = readings.Select(item => item.Reading.Metric).Distinct().ToArray();
        var minimumTimestamp = readings.Min(item => item.Reading.Timestamp);
        var maximumTimestamp = readings.Max(item => item.Reading.Timestamp);

        // نتیجه‌های طبقه‌بندی موجود در محدوده احتمالی داده‌های ورودی را می‌خوانیم.
        var existingRecords = await dbContext.ReadingClassifications
            .Where(item => deviceIds.Contains(item.DeviceId) &&
                metrics.Contains(item.Metric) &&
                item.Timestamp >= minimumTimestamp &&
                item.Timestamp <= maximumTimestamp)
            .ToListAsync(cancellationToken);

        // رکوردهای موجود با کلید یکتای داده نگاشت می‌شوند تا پیدا کردن هرکدام سریع باشد.
        var existingByKey = existingRecords.ToDictionary(item => new SensorReadingKey(
            item.DeviceId, item.Metric, item.Timestamp, item.Sequence));

        foreach (var item in readings)
        {
            // اگر نتیجه قبلی وجود داشته باشد، فقط نوع طبقه‌بندی آن به‌روز می‌شود.
            if (existingByKey.TryGetValue(item.Reading.Key, out var existing))
            {
                existing.Classification = item.Classification;
                continue;
            }

            // در نبود رکورد قبلی، نتیجه طبقه‌بندی تازه ساخته می‌شود.
            dbContext.ReadingClassifications.Add(new ReadingClassificationRecord
            {
                DeviceId = item.Reading.DeviceId,
                Metric = item.Reading.Metric,
                Timestamp = item.Reading.Timestamp,
                Sequence = item.Reading.Sequence,
                Classification = item.Classification
            });
        }

        // تغییرات ذخیره و تراکنش تأیید می‌شود.
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
