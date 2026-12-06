using SensorIngestion.Domain.Enums;

namespace SensorIngestion.Infrastructure.Persistence;

public sealed class ReadingClassificationRecord
{
    public string DeviceId { get; set; } = string.Empty;
    public string Metric { get; set; } = string.Empty;
    public DateTimeOffset Timestamp { get; set; }
    public int Sequence { get; set; }
    public ReadingClassification Classification { get; set; }
}
