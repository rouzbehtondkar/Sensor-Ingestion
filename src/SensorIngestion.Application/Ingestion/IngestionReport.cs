namespace SensorIngestion.Application.Ingestion;

// خلاصه آماری یک نوبت خواندن و ورود فایل داده را نگهداری می‌کند.
public sealed record IngestionReport(
    // تعداد کل خط‌هایی که از فایل خوانده شده‌اند.
    int TotalLines,
    // تعداد خط‌هایی که با موفقیت به قرائت معتبر تبدیل شده‌اند.
    int ParsedReadings,
    // تعداد قرائت‌هایی که پس از حذف تکراری‌ها برای ذخیره باقی مانده‌اند.
    int StoredReadings,
    // تعداد قرائت‌هایی که به دلیل تکراری بودن کنار گذاشته شده‌اند.
    int DuplicateReadingsRemoved,
    // تعداد خط‌هایی که به دلیل قالب یا داده نامعتبر رد شده‌اند.
    int InvalidReadingsRejected,
    // متن خطاهای مربوط به خط‌های نامعتبر برای عیب‌یابی.
    IReadOnlyList<string> InvalidLineErrors);
