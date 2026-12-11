using SensorIngestion.Application.Alerts;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Infrastructure.Alerts;

namespace SensorIngestion.Tests;

// این فایل رفتار مورد انتظار بخش مربوط را با آزمون خودکار بررسی می‌کند.

public sealed class AlertGenerationServiceTests
{
    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public async Task Generate_CreatesOneAlertForSustainedEpisode()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var service = new AlertGenerationService(new InMemoryAlertStore());
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var rule = SustainedRule();
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var readings = new[] { Reading(85, 0, 1), Reading(87, 20, 2), Reading(91, 40, 3) };
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var evaluations = readings.Select(reading =>
            new RuleEvaluation(reading.Key, rule.Id, true, "same sustained episode")).ToArray();

        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var alerts = await service.GenerateAsync([rule], readings, evaluations);
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var alert = Assert.Single(alerts);
        Assert.Equal("PUMP-01", alert.DeviceId);
        Assert.Equal(91, alert.PeakValue);
        Assert.Equal(readings[0].Timestamp, alert.StartTimestamp);
        Assert.Equal(readings[2].Timestamp, alert.EndTimestamp);
    }

    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public async Task Generate_RepeatedInput_DoesNotCreateDuplicateAlert()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var service = new AlertGenerationService(new InMemoryAlertStore());
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var rule = SustainedRule();
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var readings = new[] { Reading(85, 0, 1), Reading(87, 40, 2) };
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var evaluations = readings.Select(reading =>
            new RuleEvaluation(reading.Key, rule.Id, true, "same episode")).ToArray();

        Assert.Single(await service.GenerateAsync([rule], readings, evaluations));
        Assert.Empty(await service.GenerateAsync([rule], readings, evaluations));
    }

    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public async Task Generate_SuppressesDifferentEpisodeWithinFiveMinuteCooldown()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var service = new AlertGenerationService(new InMemoryAlertStore());
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var rule = SustainedRule();
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var firstReadings = new[] { Reading(85, 0, 1), Reading(87, 40, 2) };
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var firstEvaluations = firstReadings.Select(reading =>
            new RuleEvaluation(reading.Key, rule.Id, true, "episode one")).ToArray();
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var secondReadings = new[] { Reading(86, 100, 3), Reading(88, 140, 4) };
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var secondEvaluations = secondReadings.Select(reading =>
            new RuleEvaluation(reading.Key, rule.Id, true, "episode two")).ToArray();

        Assert.Single(await service.GenerateAsync([rule], firstReadings, firstEvaluations));
        Assert.Empty(await service.GenerateAsync([rule], secondReadings, secondEvaluations));
    }

    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public async Task Generate_AllowsNewEpisodeAfterFiveMinutes()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var service = new AlertGenerationService(new InMemoryAlertStore());
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var rule = SustainedRule();
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var firstReadings = new[] { Reading(85, 0, 1), Reading(87, 40, 2) };
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var firstEvaluations = firstReadings.Select(reading =>
            new RuleEvaluation(reading.Key, rule.Id, true, "episode one")).ToArray();
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var secondReadings = new[] { Reading(86, 400, 3), Reading(88, 440, 4) };
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var secondEvaluations = secondReadings.Select(reading =>
            new RuleEvaluation(reading.Key, rule.Id, true, "episode two")).ToArray();

        Assert.Single(await service.GenerateAsync([rule], firstReadings, firstEvaluations));
        Assert.Single(await service.GenerateAsync([rule], secondReadings, secondEvaluations));
    }

    private static Rule SustainedRule() =>
        new("sustained-temp", "Sustained temperature", true, "temperature",
            "PUMP-01", "SustainedAbove", Threshold: 80, DurationSeconds: 30);

    private static SensorReading Reading(double value, int seconds, int sequence) =>
        new("PUMP-01", "temperature",
            DateTimeOffset.Parse("2026-01-01T10:00:00Z").AddSeconds(seconds),
            value, sequence);
}
