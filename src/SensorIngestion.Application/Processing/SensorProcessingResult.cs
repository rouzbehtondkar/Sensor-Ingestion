using SensorIngestion.Application.Ingestion;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.Enums;

namespace SensorIngestion.Application.Processing;

public sealed record ClassifiedReading(
    SensorReading Reading,
    ReadingClassification Classification,
    IReadOnlyList<RuleEvaluation> Violations);

public sealed record SensorProcessingResult(
    IngestionReport IngestionReport,
    int PersistedReadings,
    int RulesLoaded,
    int RuleEvaluations,
    int RuleViolations,
    IReadOnlyList<ClassifiedReading> Readings,
    IReadOnlyList<Alert> Alerts)
{
    public IReadOnlyList<ClassifiedReading> AcceptableReadings =>
        Readings.Where(item => item.Classification == ReadingClassification.Acceptable).ToArray();

    public IReadOnlyList<ClassifiedReading> UnacceptableReadings =>
        Readings.Where(item => item.Classification == ReadingClassification.Unacceptable).ToArray();
}
