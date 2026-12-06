using SensorIngestion.Application.Alerts;
using SensorIngestion.Application.Ingestion;
using SensorIngestion.Application.Processing;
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
            var service = new SensorProcessingService(
                new JsonLinesIngestionService(new ReadingJsonLineParser()),
                new InMemoryRuleProvider([rule]),
                new RuleEngine(DefaultRuleOperators.Create()),
                new AlertGenerationService(new InMemoryAlertStore()));

            var result = await service.ProcessFileAsync(filePath);

            Assert.Equal(1, result.RulesLoaded);
            Assert.Equal(1, result.RuleEvaluations);
            Assert.Equal(1, result.RuleViolations);
            Assert.Single(result.UnacceptableReadings);
            Assert.Equal(2, result.AcceptableReadings.Count);
            Assert.Empty(result.Alerts);
            Assert.Equal("r1", Assert.Single(result.UnacceptableReadings[0].Violations).RuleId);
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
