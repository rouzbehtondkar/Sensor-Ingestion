using SensorIngestion.Application.Ingestion;

namespace SensorIngestion.Tests;

// این فایل رفتار مورد انتظار بخش مربوط را با آزمون خودکار بررسی می‌کند.

public sealed class ReadingJsonLineParserTests
{
    private readonly ReadingJsonLineParser _parser = new();

    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public void TryParse_ValidLine_ReturnsReading()
    {
        const string line = """
            {"deviceId":"PUMP-01","metric":"Temperature","ts":"2026-01-01T10:00:00Z","value":82.5,"seq":1}
            """;

        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var result = _parser.TryParse(line, out var reading, out var error);

        Assert.True(result);
        Assert.Null(error);
        Assert.NotNull(reading);
        Assert.Equal("PUMP-01", reading.DeviceId);
        Assert.Equal("temperature", reading.Metric);
        Assert.Equal(82.5, reading.Value);
        Assert.Equal(1, reading.Sequence);
        Assert.Equal(TimeSpan.Zero, reading.Timestamp.Offset);
    }

    // این آزمون یک منطق مشترک را با چند ورودی متفاوت بررسی می‌کند.
    [Theory]
    [InlineData("{not-json}")]
    [InlineData("")]
    [InlineData("""{"deviceId":"PUMP-01","metric":"temperature","ts":"2026-01-01T10:00:00Z","value":"hot","seq":1}""")]
    [InlineData("""{"deviceId":"PUMP-01","metric":"unknown","ts":"2026-01-01T10:00:00Z","value":20,"seq":1}""")]
    [InlineData("""{"deviceId":"PUMP-01","metric":"temperature","ts":"2026-01-01T10:00:00+03:30","value":20,"seq":1}""")]
    [InlineData("""{"deviceId":"PUMP-01","metric":"temperature","ts":"2026-01-01T10:00:00Z","value":20,"seq":-1}""")]
    public void TryParse_InvalidLine_ReturnsError(string line)
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var result = _parser.TryParse(line, out var reading, out var error);

        Assert.False(result);
        Assert.Null(reading);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }
}
