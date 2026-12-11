using System.Security.Cryptography;
using System.Text;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Alerts;

// بر اساس تخلف‌های تأییدشده، هشدار می‌سازد و از تکرار هشدار جلوگیری می‌کند.
public sealed class AlertGenerationService(IAlertStore alertStore)
{
    // برای یک قانون و دستگاه، بین هشدارهای متوالی حداقل پنج دقیقه فاصله در نظر می‌گیریم.
    private static readonly TimeSpan DefaultCooldown = TimeSpan.FromMinutes(5);

    public async Task<IReadOnlyList<Alert>> GenerateAsync(
        IReadOnlyList<Rule> rules,
        IReadOnlyList<SensorReading> readings,
        IReadOnlyList<RuleEvaluation> evaluations,
        CancellationToken cancellationToken = default)
    {
        // فقط شناسه قانون‌هایی را نگه می‌داریم که فعال‌اند و از نوع تداوم بالاتر از حد هستند.
        var sustainedRuleIds = rules
            .Where(rule => rule.Enabled &&
                string.Equals(rule.Operator, "SustainedAbove", StringComparison.OrdinalIgnoreCase))
            .Select(rule => rule.Id)
            .ToHashSet(StringComparer.Ordinal);

        // برای دسترسی سریع به داده اصلی، هر داده را با کلید یکتایش نگاشت می‌کنیم.
        var readingByKey = readings.ToDictionary(reading => reading.Key);

        // تخلف‌های مربوط به یک قانون، دستگاه، کمیت و علت مشترک را در یک رخداد گروه‌بندی می‌کنیم.
        var episodes = evaluations
            .Where(evaluation => evaluation.IsViolation &&
                sustainedRuleIds.Contains(evaluation.RuleId) &&
                evaluation.Reason is not null &&
                readingByKey.ContainsKey(evaluation.ReadingKey))
            .GroupBy(evaluation =>
            {
                var reading = readingByKey[evaluation.ReadingKey];
                return new { evaluation.RuleId, reading.DeviceId, reading.Metric, evaluation.Reason };
            });

        var generated = new List<Alert>();
        foreach (var episode in episodes)
        {
            // اگر درخواست لغو شده باشد، ادامه پردازش متوقف می‌شود.
            cancellationToken.ThrowIfCancellationRequested();

            // داده‌های رخداد را بر اساس زمان مرتب می‌کنیم تا ابتدا و انتهای رخداد دقیق باشد.
            var episodeReadings = episode.Select(item => readingByKey[item.ReadingKey])
                .OrderBy(reading => reading.Timestamp).ToArray();
            var first = episodeReadings[0];
            var last = episodeReadings[^1];

            // شناسه هشدار از مشخصات رخداد ساخته می‌شود تا اجرای دوباره همان ورودی شناسه یکسانی بسازد.
            var alert = new Alert(
                CreateDeterministicId(episode.Key.RuleId, first.DeviceId, first.Metric,
                    first.Timestamp, last.Timestamp),
                episode.Key.RuleId, first.DeviceId, first.Metric,
                first.Timestamp, last.Timestamp,
                episodeReadings.Max(reading => reading.Value),
                DateTimeOffset.UtcNow);

            // محل ذخیره‌سازی هم شناسه تکراری و هم محدودیت فاصله زمانی را کنترل می‌کند.
            if (await alertStore.TryAddAsync(alert, DefaultCooldown, cancellationToken))
                generated.Add(alert);
        }

        return generated;
    }

    // شناسه پایدار هشدار را از مشخصات قانون و بازه زمانی رخداد تولید می‌کند.
    private static Guid CreateDeterministicId(
        string ruleId, string deviceId, string metric,
        DateTimeOffset start, DateTimeOffset end)
    {
        // کنار هم قرار دادن مقادیر باعث می‌شود یک رشته مشخص نماینده رخداد باشد.
        var fingerprint = string.Join("|", ruleId, deviceId, metric,
            start.ToUniversalTime().ToString("O"), end.ToUniversalTime().ToString("O"));
        // از اثر انگشت، هش رمزنگاری‌شده می‌سازیم.
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(fingerprint));
        // ۱۶ بایت نخست هش به شناسه راهنمای یکتا تبدیل می‌شود.
        return new Guid(hash[..16]);
    }
}
