namespace SensorIngestion.Application.Rules;

public static class DefaultRuleOperators
{
    public static IReadOnlyList<IRuleOperator> Create() =>
    [
        new GreaterThanRuleOperator(),
        new GreaterThanOrEqualRuleOperator(),
        new LessThanRuleOperator(),
        new LessThanOrEqualRuleOperator(),
        new EqualRuleOperator(),
        new BetweenRuleOperator(),
        new SustainedAboveRuleOperator()
    ];
}
