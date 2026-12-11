using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Rules;

// بررسی می‌کند آیا مقدار حسگر برای مدت مشخصی پیوسته بالاتر از آستانه مانده است.
public sealed class SustainedAboveRuleOperator : IRuleOperator
{
    public string Name => "SustainedAbove";

    public IReadOnlyList<RuleEvaluation> Evaluate(
        Rule rule,
        IReadOnlyList<SensorReading> readings)
    {
        // حد و مدت لازم باید در تعریف قانون وجود داشته باشند.
        var threshold = rule.Threshold
            ?? throw new InvalidOperationException("SustainedAbove requires threshold.");
        var durationSeconds = rule.DurationSeconds
            ?? throw new InvalidOperationException("SustainedAbove requires durationSeconds.");

        // مدت صفر یا منفی معتبر نیست.
        if (durationSeconds <= 0)
        {
            throw new InvalidOperationException("SustainedAbove durationSeconds must be positive.");
        }

        var violations = new List<RuleEvaluation>();

        // داده هر دستگاه و کمیت جدا بررسی می‌شود تا رخدادها با هم مخلوط نشوند.
        foreach (var deviceGroup in readings.GroupBy(
                     reading => new { reading.DeviceId, reading.Metric }))
        {
            // مرتب‌سازی زمانی برای تشخیص شروع و پایان رخداد ضروری است.
            var ordered = deviceGroup
                .OrderBy(reading => reading.Timestamp)
                .ThenBy(reading => reading.Sequence)
                .ToArray();

            var episode = new List<SensorReading>();
            foreach (var reading in ordered)
            {
                if (reading.Value > threshold)
                {
                    // تا وقتی مقدار بالاتر از حد است، داده به رخداد جاری اضافه می‌شود.
                    episode.Add(reading);
                    continue;
                }

                // رسیدن مقدار به حد یا پایین‌تر از آن، رخداد جاری را خاتمه می‌دهد.
                AddConfirmedEpisode(episode, rule, threshold, durationSeconds, violations);
                episode.Clear();
            }

            // آخرین رخداد ممکن است با پایان داده‌ها هنوز باز باشد؛ آن را هم بررسی می‌کنیم.
            AddConfirmedEpisode(episode, rule, threshold, durationSeconds, violations);
        }

        return violations;
    }

    // رخداد فقط وقتی تخلف است که فاصله ابتدا تا انتهای آن به مدت تعیین‌شده رسیده باشد.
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

        // رخداد کوتاه‌تر از مدت موردنیاز رد می‌شود.
        if ((end - start).TotalSeconds < durationSeconds)
        {
            return;
        }

        // یک توضیح مشترک برای تمام داده‌های رخداد تأییدشده می‌سازیم.
        var reason =
            $"Value stayed above {threshold} from {start:O} through {end:O} " +
            $"for at least {durationSeconds} seconds.";

        // تمام داده‌های متعلق به رخداد تأییدشده به‌عنوان تخلف ثبت می‌شوند.
        foreach (var reading in episode)
        {
            violations.Add(new RuleEvaluation(reading.Key, rule.Id, true, reason));
        }
    }
}
