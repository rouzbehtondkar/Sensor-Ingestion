using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Ingestion;

// فایل خط‌به‌خط را می‌خواند، داده‌ها را اعتبارسنجی می‌کند و موارد تکراری را کنار می‌گذارد.
public sealed class JsonLinesIngestionService(
    ReadingJsonLineParser parser)
{
    public async Task<IngestionResult> ProcessFileAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        // مسیر فایل باید مشخص شده باشد.
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var readings = new List<SensorReading>(); // داده‌های معتبر و غیرتکراری
        var errors = new List<string>(); // خطاهای مربوط به سطرهای نامعتبر
        var totalLines = 0; // تعداد کل سطرهای خوانده‌شده
        var parsedReadings = 0; // تعداد سطرهایی که با موفقیت به داده تبدیل شده‌اند
        var duplicatesRemoved = 0; // تعداد داده‌های تکراری حذف‌شده
        var deduplicator = new ReadingDeduplicator(); // ابزار تشخیص کلیدهای تکراری

        // فایل را به شکل ناهمگام و فقط برای خواندن باز می‌کنیم.
        await using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 4096,
            useAsync: true);

        using var reader = new StreamReader(stream);

        // هر بار فقط یک سطر خوانده می‌شود تا لازم نباشد کل فایل در حافظه قرار بگیرد.
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            cancellationToken.ThrowIfCancellationRequested();
            totalLines++;

            // سطر نامعتبر در گزارش ثبت می‌شود و پردازش سطرهای بعدی ادامه پیدا می‌کند.
            if (!parser.TryParse(line, out var reading, out var error))
            {
                errors.Add($"Line {totalLines}: {error}");
                continue;
            }

            parsedReadings++;

            // اگر کلید این داده قبلاً دیده شده باشد، نسخه تکراری را نگه نمی‌داریم.
            if (!deduplicator.TryAdd(reading!))
            {
                duplicatesRemoved++;
                continue;
            }

            readings.Add(reading!);
        }

        // آمار پردازش فایل را در یک گزارش جمع می‌کنیم.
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
