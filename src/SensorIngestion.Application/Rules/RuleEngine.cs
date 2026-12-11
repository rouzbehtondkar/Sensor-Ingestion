using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Rules;

// قانون‌های فعال را پیدا می‌کند و عملگر مناسب را روی داده‌های مرتبط اجرا می‌کند.
public sealed class RuleEngine(IEnumerable<IRuleOperator> operators)
{
    // عملگرها بر اساس نامشان نگهداری می‌شوند تا انتخاب عملگر سریع باشد.
    private readonly IReadOnlyDictionary<string, IRuleOperator> _operators =
        operators.ToDictionary(item => item.Name, StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<RuleEvaluation> Evaluate(
        IReadOnlyList<Rule> rules,
        IReadOnlyList<SensorReading> readings)
    {
        var evaluations = new List<RuleEvaluation>();

        // قانون‌های غیرفعال نباید اجرا شوند.
        foreach (var rule in rules.Where(item => item.Enabled))
        {
            // نبودن عملگر ثبت‌شده به معنی اشتباه بودن تنظیم قانون است.
            if (!_operators.TryGetValue(rule.Operator, out var ruleOperator))
            {
                throw new InvalidOperationException(
                    $"No operator is registered for '{rule.Operator}'.");
            }

            // فقط داده‌هایی انتخاب می‌شوند که کمیت و شناسه دستگاهشان با قانون منطبق باشد.
            // اگر شناسه دستگاه در قانون مشخص نشده باشد، همه دستگاه‌ها بررسی می‌شوند.
            var applicableReadings = readings
                .Where(reading =>
                    string.Equals(reading.Metric, rule.Metric, StringComparison.OrdinalIgnoreCase) &&
                    (rule.DeviceId is null ||
                     string.Equals(reading.DeviceId, rule.DeviceId, StringComparison.OrdinalIgnoreCase)))
                .ToArray();

            // عملگر انتخاب‌شده داده‌های مرتبط را بررسی می‌کند.
            evaluations.AddRange(ruleOperator.Evaluate(rule, applicableReadings));
        }

        return evaluations;
    }
}
