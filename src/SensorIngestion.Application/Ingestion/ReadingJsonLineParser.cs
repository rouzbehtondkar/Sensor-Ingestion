using System.Globalization;
using System.Text.Json;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Ingestion;

// مسئول تبدیل یک خط از فایل JSONL به شیء SensorReading و اعتبارسنجی محتوای آن است.
public sealed class ReadingJsonLineParser
{
    // فقط این سه نوع شاخص در ورودی‌های پروژه پذیرفته می‌شوند.
    // مقایسه بدون حساسیت به حروف بزرگ و کوچک انجام می‌شود.
    private static readonly HashSet<string> SupportedMetrics =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "temperature",
            "pressure",
            "vibration"
        };

    // یک خط ورودی را تجزیه می‌کند و نتیجه را از طریق پارامترهای خروجی تحویل می‌دهد.
    public bool TryParse(
        // متن خام یک خط از فایل؛ ممکن است null یا خالی باشد.
        string? line,
        // در صورت موفقیت، شیء قرائت ساخته‌شده در این متغیر قرار می‌گیرد.
        out SensorReading? reading,
        // در صورت شکست، علت نامعتبر بودن خط در این متغیر قرار می‌گیرد.
        out string? error)
    {
        // مقدارهای خروجی را از ابتدا خالی می‌کنیم تا نتیجه قبلی باقی نماند.
        reading = null;
        error = null;

        // خط خالی یا فقط شامل فاصله قابل پردازش نیست.
        if (string.IsNullOrWhiteSpace(line))
        {
            error = "Line is empty.";
            return false;
        }

        try
        {
            // متن را به ساختار JSON تبدیل می‌کنیم؛ using منابع سند را پس از پایان کار آزاد می‌کند.
            using var document = JsonDocument.Parse(line);
            // عنصر ریشه سند را می‌گیریم تا فیلدهای آن را بررسی کنیم.
            var root = document.RootElement;

            // ساختار ریشه باید یک شیء JSON باشد، نه آرایه یا مقدار ساده.
            if (root.ValueKind != JsonValueKind.Object)
            {
                error = "JSON root must be an object.";
                return false;
            }

            // شناسه دستگاه باید وجود داشته باشد، رشته باشد و پس از حذف فاصله خالی نماند.
            if (!TryGetRequiredString(root, "deviceId", out var deviceId) ||
                string.IsNullOrWhiteSpace(deviceId))
            {
                error = "deviceId is required and must be a non-empty string.";
                return false;
            }

            // شاخص باید رشته باشد و یکی از انواع پشتیبانی‌شده را داشته باشد.
            if (!TryGetRequiredString(root, "metric", out var metric) ||
                !SupportedMetrics.Contains(metric))
            {
                error = "metric must be temperature, pressure, or vibration.";
                return false;
            }

            // زمان باید رشته‌ای با قالب قابل تشخیص ISO-8601 باشد.
            if (!TryGetRequiredString(root, "ts", out var timestampText) ||
                !DateTimeOffset.TryParse(
                    timestampText,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var timestamp))
            {
                error = "ts must be a valid ISO-8601 timestamp.";
                return false;
            }

            // پروژه زمان‌ها را بر مبنای UTC نگهداری می‌کند؛ زمان دارای اختلاف منطقه زمانی رد می‌شود.
            if (timestamp.Offset != TimeSpan.Zero)
            {
                error = "ts must use the UTC offset (+00:00 or Z).";
                return false;
            }

            // مقدار اندازه‌گیری باید عدد باشد، قابل تبدیل به double باشد و بی‌نهایت یا NaN نباشد.
            if (!root.TryGetProperty("value", out var valueElement) ||
                valueElement.ValueKind != JsonValueKind.Number ||
                !valueElement.TryGetDouble(out var value) ||
                !double.IsFinite(value))
            {
                error = "value must be a finite number.";
                return false;
            }

            // شماره توالی باید عدد صحیح نامنفی باشد.
            if (!root.TryGetProperty("seq", out var sequenceElement) ||
                sequenceElement.ValueKind != JsonValueKind.Number ||
                !sequenceElement.TryGetInt32(out var sequence) ||
                sequence < 0)
            {
                error = "seq must be a non-negative integer.";
                return false;
            }

            // پس از معتبر بودن همه فیلدها، شیء دامنه را می‌سازیم.
            reading = new SensorReading(
                // فاصله ابتدا و انتهای شناسه دستگاه را حذف می‌کنیم.
                deviceId.Trim(),
                // نام شاخص را به حروف کوچک تبدیل می‌کنیم تا شکل ذخیره‌سازی یکسان باشد.
                metric.ToLowerInvariant(),
                // زمان را به UTC تبدیل می‌کنیم تا نمایش آن در تمام بخش‌ها یکسان باشد.
                timestamp.ToUniversalTime(),
                // مقدار عددی اندازه‌گیری‌شده.
                value,
                // شماره توالی قرائت.
                sequence);

            // true یعنی خط با موفقیت به یک قرائت معتبر تبدیل شده است.
            return true;
        }
        catch (JsonException)
        {
            // اگر متن از نظر نحوی JSON معتبر نباشد، خط را رد می‌کنیم و علت قابل فهم می‌دهیم.
            error = "Line contains malformed JSON.";
            return false;
        }
    }

    // یک فیلد اجباری را از شیء JSON می‌خواند و فقط در صورت رشته بودن آن موفق می‌شود.
    private static bool TryGetRequiredString(
        // شیء JSON که باید فیلد از داخل آن خوانده شود.
        JsonElement element,
        // نام فیلدی که انتظار داریم وجود داشته باشد.
        string propertyName,
        // متن استخراج‌شده از فیلد در این پارامتر خروجی قرار می‌گیرد.
        out string value)
    {
        // مقدار پیش‌فرض خروجی را رشته خالی می‌گذاریم.
        value = string.Empty;

        // اگر فیلد وجود نداشته باشد یا نوع آن رشته نباشد، عملیات ناموفق است.
        if (!element.TryGetProperty(propertyName, out var property) ||
            property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        // متن فیلد را می‌خوانیم؛ اگر مقدار داخلی null بود، رشته خالی جایگزین می‌شود.
        value = property.GetString() ?? string.Empty;
        // فیلد پیدا شده و نوع آن نیز معتبر بوده است.
        return true;
    }
}
