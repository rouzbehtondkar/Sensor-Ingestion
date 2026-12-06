using SensorIngestion.Application.Ingestion;
using Xunit;

namespace SensorIngestion.Tests;

public sealed class JsonLinesIngestionServiceTests
{
    [Fact]
    public async Task ProcessFileAsync_CountsValidInvalidAndDuplicateLines()
    {
        var filePath = Path.GetTempFileName();

        try
        {
            var lines = new[]
            {
                """{"deviceId":"PUMP-01","metric":"temperature","ts":"2026-01-01T10:00:00Z","value":80,"seq":1}""",
                """{"deviceId":"PUMP-01","metric":"temperature","ts":"2026-01-01T10:00:00Z","value":85,"seq":1}""",
                """{"deviceId":"PUMP-02","metric":"pressure","ts":"2026-01-01T10:00:00Z","value":12,"seq":2}""",
                "{broken-json}",
                """{"deviceId":"PUMP-01","metric":"unknown","ts":"2026-01-01T10:00:00Z","value":20,"seq":3}"""
            };

            await File.WriteAllLinesAsync(filePath, lines);

            var service = new JsonLinesIngestionService(
                new ReadingJsonLineParser(),
                new ReadingDeduplicator());

            var result = await service.ProcessFileAsync(filePath);

            Assert.Equal(5, result.Report.TotalLines);
            Assert.Equal(3, result.Report.ParsedReadings);
            Assert.Equal(2, result.Report.StoredReadings);
            Assert.Equal(1, result.Report.DuplicateReadingsRemoved);
            Assert.Equal(2, result.Report.InvalidReadingsRejected);
            Assert.Equal(2, result.Readings.Count);
            Assert.Equal(2, result.Report.InvalidLineErrors.Count);
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    [Fact]
    public async Task ProcessFileAsync_EmptyFile_ReturnsZeroCounts()
    {
        var filePath = Path.GetTempFileName();

        try
        {
            var service = new JsonLinesIngestionService(
                new ReadingJsonLineParser(),
                new ReadingDeduplicator());

            var result = await service.ProcessFileAsync(filePath);

            Assert.Equal(0, result.Report.TotalLines);
            Assert.Empty(result.Readings);
            Assert.Equal(0, result.Report.InvalidReadingsRejected);
        }
        finally
        {
            File.Delete(filePath);
        }
    }
}
