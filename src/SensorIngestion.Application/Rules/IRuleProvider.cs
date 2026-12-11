using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Rules;

// قرارداد تأمین قانون‌ها؛ منبع می‌تواند فایل، پایگاه داده یا سرویس دیگری باشد.
public interface IRuleProvider
{
    // قانون‌ها را به‌صورت ناهمگام بارگذاری می‌کند.
    Task<IReadOnlyList<Rule>> LoadAsync(CancellationToken cancellationToken = default);
}
