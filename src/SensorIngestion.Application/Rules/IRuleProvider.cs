using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Rules;

public interface IRuleProvider
{
    Task<IReadOnlyList<Rule>> LoadAsync(CancellationToken cancellationToken = default);
}
