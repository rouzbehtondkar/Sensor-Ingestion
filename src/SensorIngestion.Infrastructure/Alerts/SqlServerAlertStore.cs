using System.Data;
using Microsoft.EntityFrameworkCore;
using SensorIngestion.Application.Alerts;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Infrastructure.Persistence;

namespace SensorIngestion.Infrastructure.Alerts;

public sealed class SqlServerAlertStore(SensorIngestionDbContext dbContext) : IAlertStore
{
    public async Task<bool> TryAddAsync(
        Alert alert,
        TimeSpan cooldown,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);

        if (await dbContext.Alerts.AnyAsync(item => item.Id == alert.Id, cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        var previousAlertEnd = await dbContext.Alerts
            .Where(item => item.RuleId == alert.RuleId &&
                item.DeviceId == alert.DeviceId &&
                item.Metric == alert.Metric)
            .OrderByDescending(item => item.EndTimestamp)
            .Select(item => (DateTimeOffset?)item.EndTimestamp)
            .FirstOrDefaultAsync(cancellationToken);

        if (previousAlertEnd.HasValue &&
            alert.StartTimestamp - previousAlertEnd.Value <= cooldown)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        await dbContext.Alerts.AddAsync(alert, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
