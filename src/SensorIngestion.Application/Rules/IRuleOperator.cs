using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Rules;

public interface IRuleOperator
{
    string Name { get; }

    IReadOnlyList<RuleEvaluation> Evaluate(
        Rule rule,
        IReadOnlyList<SensorReading> readings);
}
