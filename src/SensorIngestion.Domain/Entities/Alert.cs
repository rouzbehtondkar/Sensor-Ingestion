namespace SensorIngestion.Domain.Entities;

public sealed record Alert(
    Guid Id,
    string RuleId,
    string DeviceId,
    string Metric,
    DateTimeOffset StartTimestamp,
    DateTimeOffset EndTimestamp,
    double PeakValue,
    DateTimeOffset CreatedAt);
