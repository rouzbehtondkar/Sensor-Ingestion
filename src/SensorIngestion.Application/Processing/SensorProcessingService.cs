using SensorIngestion.Application.Alerts;
using SensorIngestion.Application.Ingestion;
using SensorIngestion.Application.Persistence;
using SensorIngestion.Application.Rules;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.Enums;

namespace SensorIngestion.Application.Processing;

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
        var ingestion = await ingestionService.ProcessFileAsync(filePath, cancellationToken);
        var persistedReadings = await readingStore.SaveNewReadingsAsync(
            ingestion.Readings, cancellationToken);
        var rules = await ruleProvider.LoadAsync(cancellationToken);
        var evaluations = ruleEngine.Evaluate(rules, ingestion.Readings);
        var alerts = await alertGenerationService.GenerateAsync(
            rules, ingestion.Readings, evaluations, cancellationToken);

        var violationsByReading = evaluations
            .Where(item => item.IsViolation)
            .GroupBy(item => item.ReadingKey)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<RuleEvaluation>)group.ToArray());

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

        await classificationStore.SaveClassificationsAsync(classified, cancellationToken);

        var evaluationCount = rules.Where(rule => rule.Enabled)
            .Sum(rule => ingestion.Readings.Count(reading =>
                string.Equals(reading.Metric, rule.Metric, StringComparison.OrdinalIgnoreCase) &&
                (rule.DeviceId is null ||
                 string.Equals(reading.DeviceId, rule.DeviceId, StringComparison.OrdinalIgnoreCase))));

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
