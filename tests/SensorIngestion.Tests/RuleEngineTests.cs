using SensorIngestion.Application.Rules;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Tests;

public sealed class RuleEngineTests
{
    private readonly RuleEngine _engine = new(DefaultRuleOperators.Create());

    [Fact]
    public void Evaluate_GreaterThan_FlagsOnlyValuesAboveThreshold()
    {
        var rule = new Rule("r1", "High temperature", true, "temperature", null, "GreaterThan", Threshold: 80);
        var readings = new[]
        {
            Reading("PUMP-01", "temperature", 79, 1),
            Reading("PUMP-01", "temperature", 81, 2),
            Reading("PUMP-02", "temperature", 80, 3)
        };

        var result = _engine.Evaluate([rule], readings);

        var violation = Assert.Single(result);
        Assert.Equal(2, violation.ReadingKey.Sequence);
        Assert.Contains("greater than 80", violation.Reason!);
    }

    [Fact]
    public void Evaluate_Between_FlagsValuesOutsideInclusiveRange()
    {
        var rule = new Rule("r1", "Pressure range", true, "pressure", null, "Between",
            LowerBound: 10, UpperBound: 20);
        var readings = new[]
        {
            Reading("PUMP-01", "pressure", 10, 1),
            Reading("PUMP-01", "pressure", 15, 2),
            Reading("PUMP-01", "pressure", 21, 3)
        };

        var result = _engine.Evaluate([rule], readings);

        var violation = Assert.Single(result);
        Assert.Equal(3, violation.ReadingKey.Sequence);
    }

    [Fact]
    public void Evaluate_DisabledRule_DoesNotEvaluateReadings()
    {
        var rule = new Rule("r1", "Disabled", false, "temperature", null, "GreaterThan", Threshold: 10);

        var result = _engine.Evaluate([rule], [Reading("PUMP-01", "temperature", 20, 1)]);

        Assert.Empty(result);
    }

    [Fact]
    public void Evaluate_DeviceSpecificRule_IgnoresOtherDevices()
    {
        var rule = new Rule("r1", "Pump one only", true, "temperature", "PUMP-01",
            "GreaterThan", Threshold: 80);
        var readings = new[]
        {
            Reading("PUMP-01", "temperature", 90, 1),
            Reading("PUMP-02", "temperature", 90, 2)
        };

        var result = _engine.Evaluate([rule], readings);

        var violation = Assert.Single(result);
        Assert.Equal("PUMP-01", violation.ReadingKey.DeviceId);
    }

    [Fact]
    public void Evaluate_SustainedAbove_SortsOutOfOrderReadingsAndConfirmsDuration()
    {
        var rule = new Rule("r1", "Sustained heat", true, "temperature", "PUMP-01",
            "SustainedAbove", Threshold: 80, DurationSeconds: 30);
        var readings = new[]
        {
            Reading("PUMP-01", "temperature", 85, 3, 40),
            Reading("PUMP-01", "temperature", 82, 1, 0),
            Reading("PUMP-01", "temperature", 84, 2, 20)
        };

        var result = _engine.Evaluate([rule], readings);

        Assert.Equal(3, result.Count);
        Assert.All(result, item => Assert.True(item.IsViolation));
    }

    [Fact]
    public void Evaluate_SustainedAbove_DoesNotFlagShortEpisode()
    {
        var rule = new Rule("r1", "Sustained heat", true, "temperature", "PUMP-01",
            "SustainedAbove", Threshold: 80, DurationSeconds: 30);
        var readings = new[]
        {
            Reading("PUMP-01", "temperature", 85, 1, 0),
            Reading("PUMP-01", "temperature", 84, 2, 20),
            Reading("PUMP-01", "temperature", 80, 3, 40)
        };

        var result = _engine.Evaluate([rule], readings);

        Assert.Empty(result);
    }

    [Fact]
    public void Evaluate_SustainedAbove_EndsEpisodeWhenValueReturnsToThreshold()
    {
        var rule = new Rule("r1", "Sustained heat", true, "temperature", "PUMP-01",
            "SustainedAbove", Threshold: 80, DurationSeconds: 30);
        var readings = new[]
        {
            Reading("PUMP-01", "temperature", 82, 1, 0),
            Reading("PUMP-01", "temperature", 83, 2, 30),
            Reading("PUMP-01", "temperature", 80, 3, 40),
            Reading("PUMP-01", "temperature", 85, 4, 50)
        };

        var result = _engine.Evaluate([rule], readings);

        Assert.Equal(2, result.Count);
        Assert.DoesNotContain(result, item => item.ReadingKey.Sequence == 4);
    }

    [Fact]
    public void Evaluate_UnknownOperator_ThrowsHelpfulError()
    {
        var rule = new Rule("r1", "Unknown", true, "temperature", null, "NotRegistered");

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
