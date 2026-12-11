namespace SensorIngestion.Domain.Entities;

// هشدار ثبت‌شده برای یک بازه وقوع تخلف از قانون را نمایش می‌دهد.
public sealed record Alert(
    // شناسه یکتای هشدار برای جلوگیری از ثبت تکراری آن.
    Guid Id,
    // قانونی که باعث ایجاد این هشدار شده است.
    string RuleId,
    // دستگاهی که وضعیت غیرعادی در آن مشاهده شده است.
    string DeviceId,
    // شاخص اندازه‌گیری‌شده‌ای که تخلف مربوط به آن است.
    string Metric,
    // زمان شروع بازه‌ای که تخلف در آن تأیید شده است.
    DateTimeOffset StartTimestamp,
    // زمان پایان بازه تأییدشده تخلف.
    DateTimeOffset EndTimestamp,
    // بیشترین مقدار مشاهده‌شده در طول این بازه.
    double PeakValue,
    // زمان ساخت و ثبت هشدار در سامانه.
    DateTimeOffset CreatedAt);
