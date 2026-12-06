using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Rules;

public sealed class SustainedAboveRuleOperator : IRuleOperator
{
    public string Name => "SustainedAbove";

    public IReadOnlyList<RuleEvaluation> Evaluate(
        Rule rule,
        IReadOnlyList<SensorReading> readings)
    {
        var threshold = rule.Threshold
            ?? throw new InvalidOperationException("SustainedAbove requires threshold.");
        var durationSeconds = rule.DurationSeconds
            ?? throw new InvalidOperationException("SustainedAbove requires durationSeconds.");

        if (durationSeconds <= 0)
        {
            throw new InvalidOperationException("SustainedAbove durationSeconds must be positive.");
        }

        var violations = new List<RuleEvaluation>();

        foreach (var deviceGroup in readings.GroupBy(
                     reading => new { reading.DeviceId, reading.Metric }))
        {
            var ordered = deviceGroup
                .OrderBy(reading => reading.Timestamp)
                .ThenBy(reading => reading.Sequence)
                .ToArray();

            var episode = new List<SensorReading>();

            foreach (var reading in ordered)
            {
                if (reading.Value > threshold)
                {
                    episode.Add(reading);
                    continue;
                }

                AddConfirmedEpisode(episode, rule, threshold, durationSeconds, violations);
                episode.Clear();
            }

            AddConfirmedEpisode(episode, rule, threshold, durationSeconds, violations);
        }

        return violations;
    }

    private static void AddConfirmedEpisode(
        IReadOnlyList<SensorReading> episode,
        Rule rule,
        double threshold,
        int durationSeconds,
        ICollection<RuleEvaluation> violations)
    {
        if (episode.Count == 0)
        {
            return;
        }

        var start = episode[0].Timestamp;
        var end = episode[^1].Timestamp;

        if ((end - start).TotalSeconds < durationSeconds)
        {
            return;
        }

        var reason =
            $"Value stayed above {threshold} from {start:O} through {end:O} " +
            $"for at least {durationSeconds} seconds.";

        foreach (var reading in episode)
        {
            violations.Add(new RuleEvaluation(reading.Key, rule.Id, true, reason));
        }
    }
}
