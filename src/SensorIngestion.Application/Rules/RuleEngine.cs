using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Rules;

public sealed class RuleEngine(IEnumerable<IRuleOperator> operators)
{
    private readonly IReadOnlyDictionary<string, IRuleOperator> _operators =
        operators.ToDictionary(item => item.Name, StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<RuleEvaluation> Evaluate(
        IReadOnlyList<Rule> rules,
        IReadOnlyList<SensorReading> readings)
    {
        var evaluations = new List<RuleEvaluation>();

        foreach (var rule in rules.Where(item => item.Enabled))
        {
            if (!_operators.TryGetValue(rule.Operator, out var ruleOperator))
            {
                throw new InvalidOperationException(
                    $"No operator is registered for '{rule.Operator}'.");
            }

            var applicableReadings = readings
                .Where(reading =>
                    string.Equals(reading.Metric, rule.Metric, StringComparison.OrdinalIgnoreCase) &&
                    (rule.DeviceId is null ||
                     string.Equals(reading.DeviceId, rule.DeviceId, StringComparison.OrdinalIgnoreCase)))
                .ToArray();

            evaluations.AddRange(ruleOperator.Evaluate(rule, applicableReadings));
        }

        return evaluations;
    }
}
