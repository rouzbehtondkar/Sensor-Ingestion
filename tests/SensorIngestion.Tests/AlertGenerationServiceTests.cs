using SensorIngestion.Application.Alerts;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Tests;

public sealed class AlertGenerationServiceTests
{
    [Fact]
    public void Generate_CreatesOneAlertForSustainedEpisode()
    {
        var store = new InMemoryAlertStoreForTests();
        var service = new AlertGenerationService(store);
        var rule = SustainedRule();
        var readings = new[]
        {
            Reading(85, 0, 1),
            Reading(87, 20, 2),
            Reading(91, 40, 3)
        };
        var evaluations = readings.Select(reading =>
            new RuleEvaluation(reading.Key, rule.Id, true, "same sustained episode")).ToArray();

        var alerts = service.Generate([rule], readings, evaluations);

        var alert = Assert.Single(alerts);
        Assert.Equal("PUMP-01", alert.DeviceId);
        Assert.Equal(91, alert.PeakValue);
        Assert.Equal(readings[0].Timestamp, alert.StartTimestamp);
        Assert.Equal(readings[2].Timestamp, alert.EndTimestamp);
    }

    [Fact]
    public void Generate_RepeatedInput_DoesNotCreateDuplicateAlert()
    {
        var store = new InMemoryAlertStoreForTests();
        var service = new AlertGenerationService(store);
        var rule = SustainedRule();
        var readings = new[] { Reading(85, 0, 1), Reading(87, 40, 2) };
        var evaluations = readings.Select(reading =>
            new RuleEvaluation(reading.Key, rule.Id, true, "same episode")).ToArray();

        var firstRun = service.Generate([rule], readings, evaluations);
        var secondRun = service.Generate([rule], readings, evaluations);

        Assert.Single(firstRun);
        Assert.Empty(secondRun);
    }

    [Fact]
    public void Generate_SuppressesDifferentEpisodeWithinFiveMinuteCooldown()
    {
        var store = new InMemoryAlertStoreForTests();
        var service = new AlertGenerationService(store);
        var rule = SustainedRule();
        var firstReadings = new[] { Reading(85, 0, 1), Reading(87, 40, 2) };
        var firstEvaluations = firstReadings.Select(reading =>
            new RuleEvaluation(reading.Key, rule.Id, true, "episode one")).ToArray();

        var secondReadings = new[] { Reading(86, 100, 3), Reading(88, 140, 4) };
        var secondEvaluations = secondReadings.Select(reading =>
            new RuleEvaluation(reading.Key, rule.Id, true, "episode two")).ToArray();

        Assert.Single(service.Generate([rule], firstReadings, firstEvaluations));
        Assert.Empty(service.Generate([rule], secondReadings, secondEvaluations));
    }

    [Fact]
    public void Generate_AllowsNewEpisodeAfterFiveMinutes()
    {
        var store = new InMemoryAlertStoreForTests();
        var service = new AlertGenerationService(store);
        var rule = SustainedRule();
        var firstReadings = new[] { Reading(85, 0, 1), Reading(87, 40, 2) };
        var firstEvaluations = firstReadings.Select(reading =>
            new RuleEvaluation(reading.Key, rule.Id, true, "episode one")).ToArray();

        var secondReadings = new[] { Reading(86, 400, 3), Reading(88, 440, 4) };
        var secondEvaluations = secondReadings.Select(reading =>
            new RuleEvaluation(reading.Key, rule.Id, true, "episode two")).ToArray();

        Assert.Single(service.Generate([rule], firstReadings, firstEvaluations));
        Assert.Single(service.Generate([rule], secondReadings, secondEvaluations));
    }

    private static Rule SustainedRule() =>
        new("sustained-temp", "Sustained temperature", true, "temperature",
            "PUMP-01", "SustainedAbove", Threshold: 80, DurationSeconds: 30);

    private static SensorReading Reading(double value, int seconds, int sequence) =>
        new("PUMP-01", "temperature",
            DateTimeOffset.Parse("2026-01-01T10:00:00Z").AddSeconds(seconds),
            value, sequence);

    private sealed class InMemoryAlertStoreForTests : IAlertStore
    {
        private readonly HashSet<Guid> _ids = [];
        private readonly List<Alert> _alerts = [];

        public bool TryAdd(Alert alert, TimeSpan cooldown)
        {
            if (!_ids.Add(alert.Id))
            {
                return false;
            }

            var previous = _alerts
                .Where(item => item.RuleId == alert.RuleId &&
                    item.DeviceId == alert.DeviceId && item.Metric == alert.Metric)
                .OrderByDescending(item => item.EndTimestamp)
                .FirstOrDefault();

            if (previous is not null &&
                alert.StartTimestamp - previous.EndTimestamp <= cooldown)
            {
                _ids.Remove(alert.Id);
                return false;
            }

            _alerts.Add(alert);
            return true;
        }
    }
}
