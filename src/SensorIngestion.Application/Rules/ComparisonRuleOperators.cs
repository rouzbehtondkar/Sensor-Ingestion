using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Rules;

public abstract class ComparisonRuleOperator : IRuleOperator
{
    public abstract string Name { get; }

    protected abstract bool IsViolation(double value, Rule rule);

    protected abstract string DescribeViolation(double value, Rule rule);

    public IReadOnlyList<RuleEvaluation> Evaluate(
        Rule rule,
        IReadOnlyList<SensorReading> readings)
    {
        return readings
            .Where(reading => IsViolation(reading.Value, rule))
            .Select(reading => new RuleEvaluation(
                reading.Key,
                rule.Id,
                true,
                DescribeViolation(reading.Value, rule)))
            .ToArray();
    }
}

public sealed class GreaterThanRuleOperator : ComparisonRuleOperator
{
    public override string Name => "GreaterThan";
    protected override bool IsViolation(double value, Rule rule) =>
        value > (rule.Threshold ?? throw new InvalidOperationException("GreaterThan requires threshold."));
    protected override string DescribeViolation(double value, Rule rule) =>
        $"{value} is greater than {rule.Threshold}.";
}

public sealed class GreaterThanOrEqualRuleOperator : ComparisonRuleOperator
{
    public override string Name => "GreaterThanOrEqual";
    protected override bool IsViolation(double value, Rule rule) =>
        value >= (rule.Threshold ?? throw new InvalidOperationException("GreaterThanOrEqual requires threshold."));
    protected override string DescribeViolation(double value, Rule rule) =>
        $"{value} is greater than or equal to {rule.Threshold}.";
}

public sealed class LessThanRuleOperator : ComparisonRuleOperator
{
    public override string Name => "LessThan";
    protected override bool IsViolation(double value, Rule rule) =>
        value < (rule.Threshold ?? throw new InvalidOperationException("LessThan requires threshold."));
    protected override string DescribeViolation(double value, Rule rule) =>
        $"{value} is less than {rule.Threshold}.";
}

public sealed class LessThanOrEqualRuleOperator : ComparisonRuleOperator
{
    public override string Name => "LessThanOrEqual";
    protected override bool IsViolation(double value, Rule rule) =>
        value <= (rule.Threshold ?? throw new InvalidOperationException("LessThanOrEqual requires threshold."));
    protected override string DescribeViolation(double value, Rule rule) =>
        $"{value} is less than or equal to {rule.Threshold}.";
}

public sealed class EqualRuleOperator : ComparisonRuleOperator
{
    public override string Name => "Equal";
    protected override bool IsViolation(double value, Rule rule) =>
        value == (rule.Threshold ?? throw new InvalidOperationException("Equal requires threshold."));
    protected override string DescribeViolation(double value, Rule rule) =>
        $"{value} equals {rule.Threshold}.";
}

public sealed class BetweenRuleOperator : ComparisonRuleOperator
{
    public override string Name => "Between";

    protected override bool IsViolation(double value, Rule rule)
    {
        var lower = rule.LowerBound ?? throw new InvalidOperationException("Between requires lowerBound.");
        var upper = rule.UpperBound ?? throw new InvalidOperationException("Between requires upperBound.");
        return value < lower || value > upper;
    }

    protected override string DescribeViolation(double value, Rule rule) =>
        $"{value} is outside the allowed range [{rule.LowerBound}, {rule.UpperBound}].";
}
