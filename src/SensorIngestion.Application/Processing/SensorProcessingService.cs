using SensorIngestion.Application.Alerts;
using SensorIngestion.Application.Ingestion;
using SensorIngestion.Application.Persistence;
using SensorIngestion.Application.Rules;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.Enums;

namespace SensorIngestion.Application.Processing;

// هماهنگ‌کننده اصلی مراحل ورود داده، ذخیره، ارزیابی قانون‌ها، طبقه‌بندی و تولید هشدار است.
public sealed class SensorProcessingService(
    JsonLinesIngestionService ingestionService,
    ISensorReadingStore readingStore,
    IReadingClassificationStore classificationStore,
    IRuleProvider ruleProvider,
    RuleEngine ruleEngine,
    AlertGenerationService alertGenerationService)
{
    public async Task<SensorProcessingResult> ProcessFileAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        // فایل خوانده می‌شود و داده‌های نامعتبر و تکراری حذف می‌شوند.
        var ingestion = await ingestionService.ProcessFileAsync(filePath, cancellationToken);
        // داده‌های تازه در مخزن ذخیره می‌شوند؛ داده تکراری دوباره درج نمی‌شود.
        var persistedReadings = await readingStore.SaveNewReadingsAsync(
            ingestion.Readings, cancellationToken);
        // قانون‌های تعریف‌شده بارگذاری می‌شوند.
        var rules = await ruleProvider.LoadAsync(cancellationToken);
        // موتور قانون، داده‌ها را با قانون‌های فعال مقایسه می‌کند.
        var evaluations = ruleEngine.Evaluate(rules, ingestion.Readings);
        // از تخلف‌های تأییدشده هشدار ساخته می‌شود.
        var alerts = await alertGenerationService.GenerateAsync(
            rules, ingestion.Readings, evaluations, cancellationToken);

        // تخلف‌ها را بر اساس کلید داده گروه‌بندی می‌کنیم تا به داده مربوط متصل شوند.
        var violationsByReading = evaluations
            .Where(item => item.IsViolation)
            .GroupBy(item => item.ReadingKey)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<RuleEvaluation>)group.ToArray());

        // برای هر داده، وجود تخلف را بررسی و وضعیت قابل قبول بودن آن را تعیین می‌کنیم.
        var classified = ingestion.Readings.Select(reading =>
        {
            var violations = violationsByReading.TryGetValue(reading.Key, out var found)
                ? found
                : Array.Empty<RuleEvaluation>();

            return new ClassifiedReading(
                reading,
                violations.Count == 0 ? ReadingClassification.Acceptable : ReadingClassification.Unacceptable,
                violations);
        }).ToArray();

        // نتیجه طبقه‌بندی در مخزن جداگانه ثبت می‌شود.
        await classificationStore.SaveClassificationsAsync(classified, cancellationToken);

        // تعداد بررسی‌های واقعی را با شمارش داده‌های منطبق با هر قانون فعال محاسبه می‌کنیم.
        var evaluationCount = rules.Where(rule => rule.Enabled)
            .Sum(rule => ingestion.Readings.Count(reading =>
                string.Equals(reading.Metric, rule.Metric, StringComparison.OrdinalIgnoreCase) &&
                (rule.DeviceId is null ||
                 string.Equals(reading.DeviceId, rule.DeviceId, StringComparison.OrdinalIgnoreCase))));

        // آمار و خروجی مراحل مختلف در یک شیء نتیجه جمع می‌شوند.
        return new SensorProcessingResult(
            ingestion.Report,
            persistedReadings,
            rules.Count,
            evaluationCount,
            evaluations.Count(item => item.IsViolation),
            classified,
            alerts);
    }
}
