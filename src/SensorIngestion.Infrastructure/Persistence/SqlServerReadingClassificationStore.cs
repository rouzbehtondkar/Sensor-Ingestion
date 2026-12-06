using System.Data;
using Microsoft.EntityFrameworkCore;
using SensorIngestion.Application.Persistence;
using SensorIngestion.Application.Processing;
using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Infrastructure.Persistence;

public sealed class SqlServerReadingClassificationStore(
    SensorIngestionDbContext dbContext) : IReadingClassificationStore
{
    public async Task SaveClassificationsAsync(
        IReadOnlyList<ClassifiedReading> readings,
        CancellationToken cancellationToken = default)
    {
        if (readings.Count == 0)
            return;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);

        var deviceIds = readings.Select(item => item.Reading.DeviceId).Distinct().ToArray();
        var metrics = readings.Select(item => item.Reading.Metric).Distinct().ToArray();
        var minimumTimestamp = readings.Min(item => item.Reading.Timestamp);
        var maximumTimestamp = readings.Max(item => item.Reading.Timestamp);

        var existingRecords = await dbContext.ReadingClassifications
            .Where(item => deviceIds.Contains(item.DeviceId) &&
                metrics.Contains(item.Metric) &&
                item.Timestamp >= minimumTimestamp &&
                item.Timestamp <= maximumTimestamp)
            .ToListAsync(cancellationToken);

        var existingByKey = existingRecords.ToDictionary(item => new SensorReadingKey(
            item.DeviceId, item.Metric, item.Timestamp, item.Sequence));

        foreach (var item in readings)
        {
            if (existingByKey.TryGetValue(item.Reading.Key, out var existing))
            {
                existing.Classification = item.Classification;
                continue;
            }

            dbContext.ReadingClassifications.Add(new ReadingClassificationRecord
            {
                DeviceId = item.Reading.DeviceId,
                Metric = item.Reading.Metric,
                Timestamp = item.Reading.Timestamp,
                Sequence = item.Reading.Sequence,
                Classification = item.Classification
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
