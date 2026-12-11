using SensorIngestion.Application.Alerts;
using SensorIngestion.Application.Ingestion;
using SensorIngestion.Application.Processing;
using SensorIngestion.Application.Persistence;
using SensorIngestion.Application.Rules;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Infrastructure.Alerts;

namespace SensorIngestion.Tests;

// این فایل رفتار مورد انتظار بخش مربوط را با آزمون خودکار بررسی می‌کند.

public sealed class SensorProcessingServiceTests
{
    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public async Task ProcessFileAsync_ClassifiesReadingsAndCountsRuleEvaluations()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var filePath = Path.GetTempFileName();

        try
        {
            // آماده‌سازی ورودی‌های سناریو.
            var lines = new[]
            {
                """{"deviceId":"PUMP-01","metric":"temperature","ts":"2026-01-01T10:00:00Z","value":90,"seq":1}""",
                """{"deviceId":"PUMP-02","metric":"temperature","ts":"2026-01-01T10:00:00Z","value":70,"seq":2}""",
                """{"deviceId":"PUMP-01","metric":"pressure","ts":"2026-01-01T10:00:00Z","value":90,"seq":3}"""
            };

            await File.WriteAllLinesAsync(filePath, lines);

            // آماده‌سازی ورودی‌های سناریو.
            var rule = new Rule("r1", "High temperature", true, "temperature",
                "PUMP-01", "GreaterThan", Threshold: 80);
            // آماده‌سازی ورودی‌های سناریو.
            var readingStore = new InMemorySensorReadingStore();
            // آماده‌سازی ورودی‌های سناریو.
            var classificationStore = new InMemoryReadingClassificationStore();
            // آماده‌سازی ورودی‌های سناریو.
            var service = new SensorProcessingService(
                new JsonLinesIngestionService(new ReadingJsonLineParser()),
                readingStore,
                classificationStore,
                new InMemoryRuleProvider([rule]),
                new RuleEngine(DefaultRuleOperators.Create()),
                new AlertGenerationService(new InMemoryAlertStore()));

            // آماده‌سازی ورودی‌های سناریو.
            var result = await service.ProcessFileAsync(filePath);

            Assert.Equal(3, result.PersistedReadings);
            Assert.Equal(1, result.RulesLoaded);
            Assert.Equal(1, result.RuleEvaluations);
            Assert.Equal(1, result.RuleViolations);
            Assert.Single(result.UnacceptableReadings);
            Assert.Equal(2, result.AcceptableReadings.Count);
            Assert.Empty(result.Alerts);
            Assert.Equal("r1", Assert.Single(result.UnacceptableReadings[0].Violations).RuleId);
            Assert.Equal(3, classificationStore.Classifications.Count);
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public async Task ProcessFileAsync_GeneratesAlertForConfirmedSustainedEpisode_AndIsIdempotent()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var filePath = Path.GetTempFileName();

        try
        {
            // آماده‌سازی ورودی‌های سناریو.
            var lines = new[]
            {
                """{"deviceId":"PUMP-01","metric":"temperature","ts":"2026-01-01T10:00:00Z","value":85,"seq":1}""",
                """{"deviceId":"PUMP-01","metric":"temperature","ts":"2026-01-01T10:00:20Z","value":87,"seq":2}""",
                """{"deviceId":"PUMP-01","metric":"temperature","ts":"2026-01-01T10:00:40Z","value":91,"seq":3}"""
            };

            await File.WriteAllLinesAsync(filePath, lines);

            // آماده‌سازی ورودی‌های سناریو.
            var rule = new Rule("sustained-temp", "Sustained temperature", true,
                "temperature", "PUMP-01", "SustainedAbove",
                Threshold: 80, DurationSeconds: 30);
            // آماده‌سازی ورودی‌های سناریو.
            var alertGenerationService = new AlertGenerationService(new InMemoryAlertStore());
            // آماده‌سازی ورودی‌های سناریو.
            var readingStore = new InMemorySensorReadingStore();
            // آماده‌سازی ورودی‌های سناریو.
            var classificationStore = new InMemoryReadingClassificationStore();
            // آماده‌سازی ورودی‌های سناریو.
            var service = new SensorProcessingService(
                new JsonLinesIngestionService(new ReadingJsonLineParser()),
                readingStore,
                classificationStore,
                new InMemoryRuleProvider([rule]),
                new RuleEngine(DefaultRuleOperators.Create()),
                alertGenerationService);

            // آماده‌سازی ورودی‌های سناریو.
            var firstRun = await service.ProcessFileAsync(filePath);
            // آماده‌سازی ورودی‌های سناریو.
            var secondRun = await service.ProcessFileAsync(filePath);

            // آماده‌سازی ورودی‌های سناریو.
            var alert = Assert.Single(firstRun.Alerts);
            Assert.Equal(91, alert.PeakValue);
            Assert.Equal(3, firstRun.PersistedReadings);
            Assert.Equal(0, secondRun.PersistedReadings);
            Assert.Empty(secondRun.Alerts);
            Assert.Equal(3, firstRun.UnacceptableReadings.Count);
            Assert.Equal(3, classificationStore.Classifications.Count);
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    private sealed class InMemoryRuleProvider(IReadOnlyList<Rule> rules) : IRuleProvider
    {
        public Task<IReadOnlyList<Rule>> LoadAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(rules);
    }
}
