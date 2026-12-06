using System.Security.Cryptography;
using System.Text;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Alerts;

public sealed class AlertGenerationService(IAlertStore alertStore)
{
    private static readonly TimeSpan DefaultCooldown = TimeSpan.FromMinutes(5);

    public IReadOnlyList<Alert> Generate(
        IReadOnlyList<Rule> rules,
        IReadOnlyList<SensorReading> readings,
        IReadOnlyList<RuleEvaluation> evaluations)
    {
        var sustainedRuleIds = rules
            .Where(rule => rule.Enabled &&
                string.Equals(rule.Operator, "SustainedAbove", StringComparison.OrdinalIgnoreCase))
            .Select(rule => rule.Id)
            .ToHashSet(StringComparer.Ordinal);

        var readingByKey = readings.ToDictionary(reading => reading.Key);

        var episodes = evaluations
            .Where(evaluation => evaluation.IsViolation &&
                sustainedRuleIds.Contains(evaluation.RuleId) &&
                evaluation.Reason is not null &&
                readingByKey.ContainsKey(evaluation.ReadingKey))
            .GroupBy(evaluation =>
            {
                var reading = readingByKey[evaluation.ReadingKey];
                return new
                {
                    evaluation.RuleId,
                    reading.DeviceId,
                    reading.Metric,
                    evaluation.Reason
                };
            });

        var generated = new List<Alert>();

        foreach (var episode in episodes)
        {
            var episodeReadings = episode
                .Select(item => readingByKey[item.ReadingKey])
                .OrderBy(reading => reading.Timestamp)
                .ToArray();

            var first = episodeReadings[0];
            var last = episodeReadings[^1];

            var alert = new Alert(
                CreateDeterministicId(
                    episode.Key.RuleId,
                    first.DeviceId,
                    first.Metric,
                    first.Timestamp,
                    last.Timestamp),
                episode.Key.RuleId,
                first.DeviceId,
                first.Metric,
                first.Timestamp,
                last.Timestamp,
                episodeReadings.Max(reading => reading.Value),
                DateTimeOffset.UtcNow);

            if (alertStore.TryAdd(alert, DefaultCooldown))
            {
                generated.Add(alert);
            }
        }

        return generated;
    }

    private static Guid CreateDeterministicId(
        string ruleId,
        string deviceId,
        string metric,
        DateTimeOffset start,
        DateTimeOffset end)
    {
        var fingerprint = string.Join("|",
            ruleId,
            deviceId,
            metric,
            start.ToUniversalTime().ToString("O"),
            end.ToUniversalTime().ToString("O"));

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(fingerprint));
        return new Guid(hash[..16]);
    }
}
