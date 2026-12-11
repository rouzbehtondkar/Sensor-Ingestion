using SensorIngestion.Application.Ingestion;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.Enums;

namespace SensorIngestion.Application.Processing;

// داده حسگر را همراه با نتیجه طبقه‌بندی و تخلف‌های مربوط به آن نگه می‌دارد.
public sealed record ClassifiedReading(
    SensorReading Reading, // داده اصلی حسگر
    ReadingClassification Classification, // قابل قبول یا غیرقابل قبول بودن داده
    IReadOnlyList<RuleEvaluation> Violations); // قانون‌هایی که این داده نقض کرده است

// خلاصه نتیجه اجرای کل فرایند پردازش فایل.
public sealed record SensorProcessingResult(
    IngestionReport IngestionReport, // آمار خواندن و اعتبارسنجی فایل
    int PersistedReadings, // تعداد داده‌های تازه ذخیره‌شده در پایگاه داده
    int RulesLoaded, // تعداد قانون‌های بارگذاری‌شده
    int RuleEvaluations, // تعداد دفعات بررسی قانون‌ها روی داده‌های مرتبط
    int RuleViolations, // تعداد نتیجه‌های نقض قانون
    IReadOnlyList<ClassifiedReading> Readings, // تمام داده‌های طبقه‌بندی‌شده
    IReadOnlyList<Alert> Alerts) // هشدارهایی که در این اجرا ساخته شده‌اند
{
    // فقط داده‌هایی را برمی‌گرداند که هیچ قانونی را نقض نکرده‌اند.
    public IReadOnlyList<ClassifiedReading> AcceptableReadings =>
        Readings.Where(item => item.Classification == ReadingClassification.Acceptable).ToArray();

    // فقط داده‌هایی را برمی‌گرداند که دست‌کم یک قانون را نقض کرده‌اند.
    public IReadOnlyList<ClassifiedReading> UnacceptableReadings =>
        Readings.Where(item => item.Classification == ReadingClassification.Unacceptable).ToArray();
}
