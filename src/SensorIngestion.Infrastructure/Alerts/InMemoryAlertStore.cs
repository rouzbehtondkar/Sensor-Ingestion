using SensorIngestion.Application.Alerts;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Infrastructure.Alerts;

// پیاده‌سازی حافظه‌ای مخزن هشدار؛ بیشتر برای اجراهای آزمایشی و محیط‌های بدون پایگاه داده کاربرد دارد.
public sealed class InMemoryAlertStore : IAlertStore
{
    // قفل برای جلوگیری از تغییر هم‌زمان مجموعه هشدارها توسط چند درخواست.
    private readonly object _sync = new();
    // شناسه هشدارهای ثبت‌شده را نگه می‌دارد تا یک هشدار دوباره درج نشود.
    private readonly HashSet<Guid> _knownAlertIds = [];
    // خود هشدارها برای بررسی محدودیت زمانی نگهداری می‌شوند.
    private readonly List<Alert> _alerts = [];

    public Task<bool> TryAddAsync(
        Alert alert,
        TimeSpan cooldown,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            // اگر شناسه قبلاً ثبت شده باشد، این هشدار تکراری است.
            if (_knownAlertIds.Contains(alert.Id))
                return Task.FromResult(false);

            // آخرین هشدار هم‌قانون، هم‌دستگاه و هم‌کمیت را پیدا می‌کنیم.
            var previousAlert = _alerts
                .Where(item => item.RuleId == alert.RuleId &&
                    item.DeviceId == alert.DeviceId &&
                    item.Metric == alert.Metric)
                .OrderByDescending(item => item.EndTimestamp)
                .FirstOrDefault();

            // اگر فاصله شروع هشدار جدید تا پایان قبلی از زمان انتظار کمتر باشد، آن را رد می‌کنیم.
            if (previousAlert is not null &&
                alert.StartTimestamp - previousAlert.EndTimestamp <= cooldown)
                return Task.FromResult(false);

            // شناسه و هشدار را با هم ثبت می‌کنیم.
            _knownAlertIds.Add(alert.Id);
            _alerts.Add(alert);
            return Task.FromResult(true);
        }
    }
}
