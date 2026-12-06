using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Ingestion;

public sealed class JsonLinesIngestionService(
    ReadingJsonLineParser parser)
{
    public async Task<IngestionResult> ProcessFileAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var readings = new List<SensorReading>();
        var errors = new List<string>();
        var totalLines = 0;
        var parsedReadings = 0;
        var duplicatesRemoved = 0;
        var deduplicator = new ReadingDeduplicator();

        await using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 4096,
            useAsync: true);

        using var reader = new StreamReader(stream);

        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            cancellationToken.ThrowIfCancellationRequested();
            totalLines++;

            if (!parser.TryParse(line, out var reading, out var error))
            {
                errors.Add($"Line {totalLines}: {error}");
                continue;
            }

            parsedReadings++;

            if (!deduplicator.TryAdd(reading!))
            {
                duplicatesRemoved++;
                continue;
            }

            readings.Add(reading!);
        }

        var report = new IngestionReport(
            TotalLines: totalLines,
            ParsedReadings: parsedReadings,
            StoredReadings: readings.Count,
            DuplicateReadingsRemoved: duplicatesRemoved,
            InvalidReadingsRejected: errors.Count,
            InvalidLineErrors: errors);

        return new IngestionResult(readings, report);
    }
}
