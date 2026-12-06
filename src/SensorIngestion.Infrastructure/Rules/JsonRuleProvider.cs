using System.Text.Json;
using SensorIngestion.Application.Rules;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Infrastructure.Rules;

public sealed class JsonRuleProvider(string filePath) : IRuleProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<IReadOnlyList<Rule>> LoadAsync(
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("The rules JSON file was not found.", filePath);
        }

        await using var stream = File.OpenRead(filePath);

        var rules = await JsonSerializer.DeserializeAsync<List<Rule>>(
            stream, JsonOptions, cancellationToken);

        return rules ?? [];
    }
}
