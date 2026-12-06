using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Domain.Entities;

public sealed record RuleEvaluation(
    SensorReadingKey ReadingKey,
    string RuleId,
    bool IsViolation,
    string? Reason);
