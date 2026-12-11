using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Alerts;

// قرارداد ذخیره هشدار؛ لایه کاربردی به جای وابستگی به نوع پایگاه داده از این قرارداد استفاده می‌کند.
public interface IAlertStore
{
    // اگر هشدار تکراری نباشد و محدودیت زمانی اجازه دهد ذخیره می‌شود؛ مقدار بازگشتی موفقیت را نشان می‌دهد.
    Task<bool> TryAddAsync(Alert alert, TimeSpan cooldown, CancellationToken cancellationToken = default);
}
