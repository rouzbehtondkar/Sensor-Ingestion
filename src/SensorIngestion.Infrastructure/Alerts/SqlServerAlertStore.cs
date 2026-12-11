using System.Data;
using Microsoft.EntityFrameworkCore;
using SensorIngestion.Application.Alerts;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Infrastructure.Persistence;

namespace SensorIngestion.Infrastructure.Alerts;

// پیاده‌سازی پایدار مخزن هشدار با استفاده از SQL Server و چارچوب نگاشت شیء به داده.
public sealed class SqlServerAlertStore(SensorIngestionDbContext dbContext) : IAlertStore
{
    public async Task<bool> TryAddAsync(
        Alert alert,
        TimeSpan cooldown,
        CancellationToken cancellationToken = default)
    {
        // سطح Serializable برای جلوگیری از درج هم‌زمان هشدارهای ناسازگار استفاده می‌شود.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);

        // اگر شناسه هشدار از قبل وجود داشته باشد، عملیات بدون درج پایان می‌یابد.
        if (await dbContext.Alerts.AnyAsync(item => item.Id == alert.Id, cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        // زمان پایان آخرین هشدار مربوط به همین قانون، دستگاه و کمیت را می‌خوانیم.
        var previousAlertEnd = await dbContext.Alerts
            .Where(item => item.RuleId == alert.RuleId &&
                item.DeviceId == alert.DeviceId &&
                item.Metric == alert.Metric)
            .OrderByDescending(item => item.EndTimestamp)
            .Select(item => (DateTimeOffset?)item.EndTimestamp)
            .FirstOrDefaultAsync(cancellationToken);

        // اگر هنوز زمان انتظار از هشدار قبلی نگذشته باشد، هشدار جدید ذخیره نمی‌شود.
        if (previousAlertEnd.HasValue &&
            alert.StartTimestamp - previousAlertEnd.Value <= cooldown)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        // هشدار جدید به مجموعه افزوده و در پایگاه داده ذخیره می‌شود.
        await dbContext.Alerts.AddAsync(alert, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        // با تأیید تراکنش، تغییرات نهایی می‌شوند.
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
