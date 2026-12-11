using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Domain.Entities;

// نتیجه بررسی یک قرائت مشخص در برابر یک قانون مشخص را نمایش می‌دهد.
public sealed record RuleEvaluation(
    // کلید قرائتی که این نتیجه درباره آن محاسبه شده است.
    SensorReadingKey ReadingKey,
    // شناسه قانونی که قرائت با آن مقایسه شده است.
    string RuleId,
    // اگر شرط قانون نقض شده باشد مقدار true و در غیر این صورت false است.
    bool IsViolation,
    // توضیح اختیاری درباره علت نقض قانون؛ در حالت عادی می‌تواند خالی باشد.
    string? Reason);
