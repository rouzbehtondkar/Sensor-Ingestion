using SensorIngestion.Application.Ingestion;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Tests;

// این فایل رفتار مورد انتظار بخش مربوط را با آزمون خودکار بررسی می‌کند.

public sealed class ReadingDeduplicatorTests
{
    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public void TryAdd_SameKeyTwice_KeepsFirstReadingOnly()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var deduplicator = new ReadingDeduplicator();
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var timestamp = DateTimeOffset.Parse("2026-01-01T10:00:00Z");
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var first = new SensorReading("PUMP-01", "temperature", timestamp, 80, 1);
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var duplicate = new SensorReading("PUMP-01", "temperature", timestamp, 85, 1);

        Assert.True(deduplicator.TryAdd(first));
        Assert.False(deduplicator.TryAdd(duplicate));
        Assert.Equal(1, deduplicator.UniqueReadingCount);
    }

    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public void TryAdd_DifferentSequence_AcceptsBothReadings()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var deduplicator = new ReadingDeduplicator();
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var timestamp = DateTimeOffset.Parse("2026-01-01T10:00:00Z");
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var first = new SensorReading("PUMP-01", "temperature", timestamp, 80, 1);
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var second = new SensorReading("PUMP-01", "temperature", timestamp, 85, 2);

        Assert.True(deduplicator.TryAdd(first));
        Assert.True(deduplicator.TryAdd(second));
        Assert.Equal(2, deduplicator.UniqueReadingCount);
    }
}
