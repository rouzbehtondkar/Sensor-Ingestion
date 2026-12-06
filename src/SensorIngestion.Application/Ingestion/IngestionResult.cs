using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Ingestion;

public sealed record IngestionResult(
    IReadOnlyList<SensorReading> Readings,
    IngestionReport Report);
