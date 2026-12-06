using Microsoft.EntityFrameworkCore;
using SensorIngestion.Application.Persistence;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.Enums;

namespace SensorIngestion.Infrastructure.Persistence;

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
            where reading.DeviceId == deviceId &&
                reading.Metric == metric &&
                reading.Timestamp >= fromTimestamp &&
                reading.Timestamp < toTimestamp &&
                classification.Classification == ReadingClassification.Acceptable
            select reading;

        return await query.ToListAsync(cancellationToken);
    }
}
