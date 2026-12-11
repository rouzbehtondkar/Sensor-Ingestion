using SensorIngestion.Application.Rules;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Tests;

// این فایل رفتار مورد انتظار بخش مربوط را با آزمون خودکار بررسی می‌کند.

public sealed class RuleEngineTests
{
    private readonly RuleEngine _engine = new(DefaultRuleOperators.Create());

    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public void Evaluate_GreaterThan_FlagsOnlyValuesAboveThreshold()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var rule = new Rule("r1", "High temperature", true, "temperature", null, "GreaterThan", Threshold: 80);
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var readings = new[]
        {
            Reading("PUMP-01", "temperature", 79, 1),
            Reading("PUMP-01", "temperature", 81, 2),
            Reading("PUMP-02", "temperature", 80, 3)
        };

        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var result = _engine.Evaluate([rule], readings);

        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var violation = Assert.Single(result);
        Assert.Equal(2, violation.ReadingKey.Sequence);
        Assert.Contains("greater than 80", violation.Reason!);
    }

    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public void Evaluate_Between_FlagsValuesOutsideInclusiveRange()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var rule = new Rule("r1", "Pressure range", true, "pressure", null, "Between",
            LowerBound: 10, UpperBound: 20);
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var readings = new[]
        {
            Reading("PUMP-01", "pressure", 10, 1),
            Reading("PUMP-01", "pressure", 15, 2),
            Reading("PUMP-01", "pressure", 21, 3)
        };

        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var result = _engine.Evaluate([rule], readings);

        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var violation = Assert.Single(result);
        Assert.Equal(3, violation.ReadingKey.Sequence);
    }

    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public void Evaluate_DisabledRule_DoesNotEvaluateReadings()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var rule = new Rule("r1", "Disabled", false, "temperature", null, "GreaterThan", Threshold: 10);

        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var result = _engine.Evaluate([rule], [Reading("PUMP-01", "temperature", 20, 1)]);

        Assert.Empty(result);
    }

    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public void Evaluate_DeviceSpecificRule_IgnoresOtherDevices()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var rule = new Rule("r1", "Pump one only", true, "temperature", "PUMP-01",
            "GreaterThan", Threshold: 80);
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var readings = new[]
        {
            Reading("PUMP-01", "temperature", 90, 1),
            Reading("PUMP-02", "temperature", 90, 2)
        };

        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var result = _engine.Evaluate([rule], readings);

        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var violation = Assert.Single(result);
        Assert.Equal("PUMP-01", violation.ReadingKey.DeviceId);
    }

    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public void Evaluate_SustainedAbove_SortsOutOfOrderReadingsAndConfirmsDuration()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var rule = new Rule("r1", "Sustained heat", true, "temperature", "PUMP-01",
            "SustainedAbove", Threshold: 80, DurationSeconds: 30);
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var readings = new[]
        {
            Reading("PUMP-01", "temperature", 85, 3, 40),
            Reading("PUMP-01", "temperature", 82, 1, 0),
            Reading("PUMP-01", "temperature", 84, 2, 20)
        };

        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var result = _engine.Evaluate([rule], readings);

        Assert.Equal(3, result.Count);
        Assert.All(result, item => Assert.True(item.IsViolation));
    }

    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public void Evaluate_SustainedAbove_DoesNotFlagShortEpisode()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var rule = new Rule("r1", "Sustained heat", true, "temperature", "PUMP-01",
            "SustainedAbove", Threshold: 80, DurationSeconds: 30);
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var readings = new[]
        {
            Reading("PUMP-01", "temperature", 85, 1, 0),
            Reading("PUMP-01", "temperature", 84, 2, 20),
            Reading("PUMP-01", "temperature", 80, 3, 40)
        };

        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var result = _engine.Evaluate([rule], readings);

        Assert.Empty(result);
    }

    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public void Evaluate_SustainedAbove_EndsEpisodeWhenValueReturnsToThreshold()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var rule = new Rule("r1", "Sustained heat", true, "temperature", "PUMP-01",
            "SustainedAbove", Threshold: 80, DurationSeconds: 30);
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var readings = new[]
        {
            Reading("PUMP-01", "temperature", 82, 1, 0),
            Reading("PUMP-01", "temperature", 83, 2, 30),
            Reading("PUMP-01", "temperature", 80, 3, 40),
            Reading("PUMP-01", "temperature", 85, 4, 50)
        };

        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var result = _engine.Evaluate([rule], readings);

        Assert.Equal(2, result.Count);
        Assert.DoesNotContain(result, item => item.ReadingKey.Sequence == 4);
    }

    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public void Evaluate_UnknownOperator_ThrowsHelpfulError()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var rule = new Rule("r1", "Unknown", true, "temperature", null, "NotRegistered");

        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var exception = Assert.Throws<InvalidOperationException>(
            () => _engine.Evaluate([rule], []));

        Assert.Contains("NotRegistered", exception.Message);
    }

    private static SensorReading Reading(
        string deviceId,
        string metric,
        double value,
        int sequence,
        int seconds = 0) =>
        new(deviceId, metric, DateTimeOffset.Parse("2026-01-01T10:00:00Z").AddSeconds(seconds),
            value, sequence);
}
