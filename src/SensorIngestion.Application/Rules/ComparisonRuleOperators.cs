using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Rules;

// کلاس پایه عملگرهای مقایسه‌ای؛ بخش مشترک ارزیابی را یک‌بار پیاده‌سازی می‌کند.
public abstract class ComparisonRuleOperator : IRuleOperator
{
    // نامی که در تعریف قانون برای انتخاب این عملگر استفاده می‌شود.
    public abstract string Name { get; }
    // در کلاس فرزند مشخص می‌شود که مقدار ناقض قانون هست یا خیر.
    protected abstract bool IsViolation(double value, Rule rule);
    // متن توضیحی تخلف را در کلاس فرزند می‌سازیم.
    protected abstract string DescribeViolation(double value, Rule rule);

    public IReadOnlyList<RuleEvaluation> Evaluate(
        Rule rule,
        IReadOnlyList<SensorReading> readings)
    {
        // فقط داده‌های ناقض قانون انتخاب و برای هرکدام نتیجه ارزیابی ساخته می‌شود.
        return readings
            .Where(reading => IsViolation(reading.Value, rule))
            .Select(reading => new RuleEvaluation(
                reading.Key, rule.Id, true, DescribeViolation(reading.Value, rule)))
            .ToArray();
    }
}

// تخلف زمانی است که مقدار از حد تعیین‌شده بزرگ‌تر باشد.
public sealed class GreaterThanRuleOperator : ComparisonRuleOperator
{
    public override string Name => "GreaterThan";
    protected override bool IsViolation(double value, Rule rule) =>
        value > (rule.Threshold ?? throw new InvalidOperationException("GreaterThan requires threshold."));
    protected override string DescribeViolation(double value, Rule rule) =>
        $"{value} is greater than {rule.Threshold}.";
}

// تخلف زمانی است که مقدار برابر یا بزرگ‌تر از حد باشد.
public sealed class GreaterThanOrEqualRuleOperator : ComparisonRuleOperator
{
    public override string Name => "GreaterThanOrEqual";
    protected override bool IsViolation(double value, Rule rule) =>
        value >= (rule.Threshold ?? throw new InvalidOperationException("GreaterThanOrEqual requires threshold."));
    protected override string DescribeViolation(double value, Rule rule) =>
        $"{value} is greater than or equal to {rule.Threshold}.";
}

// تخلف زمانی است که مقدار از حد تعیین‌شده کوچک‌تر باشد.
public sealed class LessThanRuleOperator : ComparisonRuleOperator
{
    public override string Name => "LessThan";
    protected override bool IsViolation(double value, Rule rule) =>
        value < (rule.Threshold ?? throw new InvalidOperationException("LessThan requires threshold."));
    protected override string DescribeViolation(double value, Rule rule) =>
        $"{value} is less than {rule.Threshold}.";
}

// تخلف زمانی است که مقدار برابر یا کوچک‌تر از حد باشد.
public sealed class LessThanOrEqualRuleOperator : ComparisonRuleOperator
{
    public override string Name => "LessThanOrEqual";
    protected override bool IsViolation(double value, Rule rule) =>
        value <= (rule.Threshold ?? throw new InvalidOperationException("LessThanOrEqual requires threshold."));
    protected override string DescribeViolation(double value, Rule rule) =>
        $"{value} is less than or equal to {rule.Threshold}.";
}

// تخلف زمانی است که مقدار دقیقاً با حد تعیین‌شده برابر باشد.
public sealed class EqualRuleOperator : ComparisonRuleOperator
{
    public override string Name => "Equal";
    protected override bool IsViolation(double value, Rule rule) =>
        value == (rule.Threshold ?? throw new InvalidOperationException("Equal requires threshold."));
    protected override string DescribeViolation(double value, Rule rule) =>
        $"{value} equals {rule.Threshold}.";
}

// تخلف زمانی است که مقدار بیرون از بازه مجاز قرار بگیرد.
public sealed class BetweenRuleOperator : ComparisonRuleOperator
{
    public override string Name => "Between";
    protected override bool IsViolation(double value, Rule rule)
    {
        // تعیین هر دو مرز برای این قانون اجباری است.
        var lower = rule.LowerBound ?? throw new InvalidOperationException("Between requires lowerBound.");
        var upper = rule.UpperBound ?? throw new InvalidOperationException("Between requires upperBound.");
        // خود مرزها مجاز هستند؛ فقط مقادیر خارج از آن‌ها تخلف‌اند.
        return value < lower || value > upper;
    }
    protected override string DescribeViolation(double value, Rule rule) =>
        $"{value} is outside the allowed range [{rule.LowerBound}, {rule.UpperBound}].";
}
