namespace SensorIngestion.Application.Ingestion;

public sealed record IngestionReport(
    int TotalLines,
    int ParsedReadings,
    int StoredReadings,
    int DuplicateReadingsRemoved,
    int InvalidReadingsRejected,
    IReadOnlyList<string> InvalidLineErrors);
