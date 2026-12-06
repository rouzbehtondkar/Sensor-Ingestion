namespace SensorIngestion.Domain.Entities;

public sealed record Rule(
    string Id,
    string Name,
    bool Enabled,
    string Metric,
    string? DeviceId,
    string Operator,
    double? Threshold = null,
    double? LowerBound = null,
    double? UpperBound = null,
    int? DurationSeconds = null);
