using System.Data;
using Microsoft.EntityFrameworkCore;
using SensorIngestion.Application.Persistence;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Infrastructure.Persistence;

public sealed class SqlServerSensorReadingStore(SensorIngestionDbContext dbContext) : ISensorReadingStore
{
    public async Task<int> SaveNewReadingsAsync(
        IReadOnlyList<SensorReading> readings,
        CancellationToken cancellationToken = default)
    {
        if (readings.Count == 0) return 0;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);

        var deviceIds = readings.Select(reading => reading.DeviceId).Distinct().ToArray();
        var metrics = readings.Select(reading => reading.Metric).Distinct().ToArray();
        var minimumTimestamp = readings.Min(reading => reading.Timestamp);
        var maximumTimestamp = readings.Max(reading => reading.Timestamp);

        var existingReadings = await dbContext.SensorReadings.AsNoTracking()
            .Where(reading => deviceIds.Contains(reading.DeviceId) &&
                metrics.Contains(reading.Metric) &&
                reading.Timestamp >= minimumTimestamp &&
                reading.Timestamp <= maximumTimestamp)
            .Select(reading => new { reading.DeviceId, reading.Metric, reading.Timestamp, reading.Sequence })
            .ToListAsync(cancellationToken);

        var existingKeys = existingReadings.Select(reading => new SensorReadingKey(
            reading.DeviceId, reading.Metric, reading.Timestamp, reading.Sequence)).ToHashSet();

        var newReadings = readings.Where(reading => !existingKeys.Contains(reading.Key)).ToArray();
        if (newReadings.Length > 0)
        {
            await dbContext.SensorReadings.AddRangeAsync(newReadings, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return newReadings.Length;
    }
}
