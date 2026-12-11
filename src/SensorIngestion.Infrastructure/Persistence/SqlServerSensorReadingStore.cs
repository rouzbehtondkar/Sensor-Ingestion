using System.Data;
using Microsoft.EntityFrameworkCore;
using SensorIngestion.Application.Persistence;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Infrastructure.Persistence;

// داده‌های خام حسگر را در SQL Server ذخیره می‌کند و از درج دوباره داده‌های تکراری جلوگیری می‌کند.
public sealed class SqlServerSensorReadingStore(SensorIngestionDbContext dbContext) : ISensorReadingStore
{
    public async Task<int> SaveNewReadingsAsync(
        IReadOnlyList<SensorReading> readings,
        CancellationToken cancellationToken = default)
    {
        // فهرست خالی هیچ عملیات پایگاه داده‌ای لازم ندارد.
        if (readings.Count == 0) return 0;

        // سطح Serializable بررسی وجود رکورد و درج رکورد تازه را در برابر عملیات هم‌زمان ایمن‌تر می‌کند.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);

        // برای محدود کردن جست‌وجو، دستگاه‌ها، کمیت‌ها و بازه زمانی ورودی را استخراج می‌کنیم.
        var deviceIds = readings.Select(reading => reading.DeviceId).Distinct().ToArray();
        var metrics = readings.Select(reading => reading.Metric).Distinct().ToArray();
        var minimumTimestamp = readings.Min(reading => reading.Timestamp);
        var maximumTimestamp = readings.Max(reading => reading.Timestamp);

        // فقط کلید داده‌های موجود را می‌خوانیم؛ دریافت بقیه ستون‌ها لازم نیست.
        var existingReadings = await dbContext.SensorReadings.AsNoTracking()
            .Where(reading => deviceIds.Contains(reading.DeviceId) &&
                metrics.Contains(reading.Metric) &&
                reading.Timestamp >= minimumTimestamp &&
                reading.Timestamp <= maximumTimestamp)
            .Select(reading => new { reading.DeviceId, reading.Metric, reading.Timestamp, reading.Sequence })
            .ToListAsync(cancellationToken);

        // کلیدهای موجود به مجموعه تبدیل می‌شوند تا تشخیص تکراری بودن سریع باشد.
        var existingKeys = existingReadings.Select(reading => new SensorReadingKey(
            reading.DeviceId, reading.Metric, reading.Timestamp, reading.Sequence)).ToHashSet();

        // فقط داده‌هایی که کلیدشان در پایگاه داده نیست برای درج انتخاب می‌شوند.
        var newReadings = readings.Where(reading => !existingKeys.Contains(reading.Key)).ToArray();
        if (newReadings.Length > 0)
        {
            await dbContext.SensorReadings.AddRangeAsync(newReadings, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // تراکنش نهایی می‌شود و تعداد رکوردهای تازه ذخیره‌شده برمی‌گردد.
        await transaction.CommitAsync(cancellationToken);
        return newReadings.Length;
    }
}
