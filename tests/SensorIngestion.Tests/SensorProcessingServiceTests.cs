using SensorIngestion.Application.Alerts;
using SensorIngestion.Application.Ingestion;
using SensorIngestion.Application.Processing;
using SensorIngestion.Application.Persistence;
using SensorIngestion.Application.Rules;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Infrastructure.Alerts;

namespace SensorIngestion.Tests;

public sealed class SensorProcessingServiceTests
{
    [Fact]
    public async Task ProcessFileAsync_ClassifiesReadingsAndCountsRuleEvaluations()
    {
        var filePath = Path.GetTempFileName();

        try
        {
            var lines = new[]
            {
                """{"deviceId":"PUMP-01","metric":"temperature","ts":"2026-01-01T10:00:00Z","value":90,"seq":1}""",
                """{"deviceId":"PUMP-02","metric":"temperature","ts":"2026-01-01T10:00:00Z","value":70,"seq":2}""",
                """{"deviceId":"PUMP-01","metric":"pressure","ts":"2026-01-01T10:00:00Z","value":90,"seq":3}"""
            };

            await File.WriteAllLinesAsync(filePath, lines);

            var rule = new Rule("r1", "High temperature", true, "temperature",
                "PUMP-01", "GreaterThan", Threshold: 80);
            var readingStore = new InMemorySensorReadingStore();
            var classificationStore = new InMemoryReadingClassificationStore();
            var service = new SensorProcessingService(
                new JsonLinesIngestionService(new ReadingJsonLineParser()),
                readingStore,
                classificationStore,
                new InMemoryRuleProvider([rule]),
                new RuleEngine(DefaultRuleOperators.Create()),
                new AlertGenerationService(new InMemoryAlertStore()));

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

    [Fact]
    public async Task ProcessFileAsync_GeneratesAlertForConfirmedSustainedEpisode_AndIsIdempotent()
    {
        var filePath = Path.GetTempFileName();

        try
        {
            var lines = new[]
            {
                """{"deviceId":"PUMP-01","metric":"temperature","ts":"2026-01-01T10:00:00Z","value":85,"seq":1}""",
                """{"deviceId":"PUMP-01","metric":"temperature","ts":"2026-01-01T10:00:20Z","value":87,"seq":2}""",
                """{"deviceId":"PUMP-01","metric":"temperature","ts":"2026-01-01T10:00:40Z","value":91,"seq":3}"""
            };

            await File.WriteAllLinesAsync(filePath, lines);

            var rule = new Rule("sustained-temp", "Sustained temperature", true,
                "temperature", "PUMP-01", "SustainedAbove",
                Threshold: 80, DurationSeconds: 30);
            var alertGenerationService = new AlertGenerationService(new InMemoryAlertStore());
            var readingStore = new InMemorySensorReadingStore();
            var classificationStore = new InMemoryReadingClassificationStore();
            var service = new SensorProcessingService(
                new JsonLinesIngestionService(new ReadingJsonLineParser()),
                readingStore,
                classificationStore,
                new InMemoryRuleProvider([rule]),
                new RuleEngine(DefaultRuleOperators.Create()),
                alertGenerationService);

            var firstRun = await service.ProcessFileAsync(filePath);
            var secondRun = await service.ProcessFileAsync(filePath);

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
