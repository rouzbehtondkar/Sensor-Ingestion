using SensorIngestion.Application.Persistence;
using SensorIngestion.Application.Processing;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Tests;

// این فایل رفتار مورد انتظار بخش مربوط را با آزمون خودکار بررسی می‌کند.

internal sealed class InMemorySensorReadingStore : ISensorReadingStore
{
    private readonly HashSet<SensorReadingKey> _keys = [];

    public Task<int> SaveNewReadingsAsync(
        IReadOnlyList<SensorReading> readings,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var added = 0;

        foreach (var reading in readings)
        {
            if (_keys.Add(reading.Key))
                added++;
        }

        return Task.FromResult(added);
    }
}

internal sealed class InMemoryReadingClassificationStore : IReadingClassificationStore
{
    private readonly Dictionary<SensorReadingKey, ClassifiedReading> _classifications = [];

    public IReadOnlyCollection<ClassifiedReading> Classifications => _classifications.Values;

    public Task SaveClassificationsAsync(
        IReadOnlyList<ClassifiedReading> readings,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        foreach (var reading in readings)
            _classifications[reading.Reading.Key] = reading;

        return Task.CompletedTask;
    }
}
