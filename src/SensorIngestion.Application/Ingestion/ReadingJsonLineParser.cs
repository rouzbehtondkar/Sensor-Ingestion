using System.Globalization;
using System.Text.Json;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Ingestion;

public sealed class ReadingJsonLineParser
{
    private static readonly HashSet<string> SupportedMetrics =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "temperature",
            "pressure",
            "vibration"
        };

    public bool TryParse(
        string? line,
        out SensorReading? reading,
        out string? error)
    {
        reading = null;
        error = null;

        if (string.IsNullOrWhiteSpace(line))
        {
            error = "Line is empty.";
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                error = "JSON root must be an object.";
                return false;
            }

            if (!TryGetRequiredString(root, "deviceId", out var deviceId) ||
                string.IsNullOrWhiteSpace(deviceId))
            {
                error = "deviceId is required and must be a non-empty string.";
                return false;
            }

            if (!TryGetRequiredString(root, "metric", out var metric) ||
                !SupportedMetrics.Contains(metric))
            {
                error = "metric must be temperature, pressure, or vibration.";
                return false;
            }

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

            if (timestamp.Offset != TimeSpan.Zero)
            {
                error = "ts must use the UTC offset (+00:00 or Z).";
                return false;
            }

            if (!root.TryGetProperty("value", out var valueElement) ||
                valueElement.ValueKind != JsonValueKind.Number ||
                !valueElement.TryGetDouble(out var value) ||
                !double.IsFinite(value))
            {
                error = "value must be a finite number.";
                return false;
            }

            if (!root.TryGetProperty("seq", out var sequenceElement) ||
                sequenceElement.ValueKind != JsonValueKind.Number ||
                !sequenceElement.TryGetInt32(out var sequence) ||
                sequence < 0)
            {
                error = "seq must be a non-negative integer.";
                return false;
            }

            reading = new SensorReading(
                deviceId.Trim(),
                metric.ToLowerInvariant(),
                timestamp.ToUniversalTime(),
                value,
                sequence);

            return true;
        }
        catch (JsonException)
        {
            error = "Line contains malformed JSON.";
            return false;
        }
    }

    private static bool TryGetRequiredString(
        JsonElement element,
        string propertyName,
        out string value)
    {
        value = string.Empty;

        if (!element.TryGetProperty(propertyName, out var property) ||
            property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = property.GetString() ?? string.Empty;
        return true;
    }
}
