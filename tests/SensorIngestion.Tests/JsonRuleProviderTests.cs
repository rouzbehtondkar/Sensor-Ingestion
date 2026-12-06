using SensorIngestion.Domain.Entities;
using SensorIngestion.Infrastructure.Rules;

namespace SensorIngestion.Tests;

public sealed class JsonRuleProviderTests
{
    [Fact]
    public async Task LoadAsync_ReadsRulesFromJsonFile()
    {
        var filePath = Path.GetTempFileName();

        try
        {
            await File.WriteAllTextAsync(filePath,
                """
                [
                  {
                    "id": "temperature-limit",
                    "name": "Temperature limit",
                    "enabled": true,
                    "metric": "temperature",
                    "deviceId": "PUMP-01",
                    "operator": "GreaterThan",
                    "threshold": 80
                  }
                ]
                """);

            var provider = new JsonRuleProvider(filePath);

            var rules = await provider.LoadAsync();

            var rule = Assert.Single(rules);
            Assert.Equal("temperature-limit", rule.Id);
            Assert.Equal("PUMP-01", rule.DeviceId);
            Assert.Equal(80d, rule.Threshold!.Value);
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    [Fact]
    public async Task LoadAsync_MissingFile_ThrowsFileNotFoundException()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        var provider = new JsonRuleProvider(path);

        await Assert.ThrowsAsync<FileNotFoundException>(() => provider.LoadAsync());
    }
}
