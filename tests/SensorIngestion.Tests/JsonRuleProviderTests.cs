using SensorIngestion.Domain.Entities;
using SensorIngestion.Infrastructure.Rules;

namespace SensorIngestion.Tests;

// این فایل رفتار مورد انتظار بخش مربوط را با آزمون خودکار بررسی می‌کند.

public sealed class JsonRuleProviderTests
{
    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public async Task LoadAsync_ReadsRulesFromJsonFile()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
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

            // آماده‌سازی ورودی‌های سناریو.
            var provider = new JsonRuleProvider(filePath);

            // آماده‌سازی ورودی‌های سناریو.
            var rules = await provider.LoadAsync();

            // آماده‌سازی ورودی‌های سناریو.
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

    // این آزمون یک سناریوی مستقل را اجرا و نتیجه مورد انتظار را کنترل می‌کند.
    [Fact]
    public async Task LoadAsync_MissingFile_ThrowsFileNotFoundException()
    {
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        // آماده‌سازی داده‌ها و وابستگی‌های مورد نیاز سناریو.
        var provider = new JsonRuleProvider(path);

        await Assert.ThrowsAsync<FileNotFoundException>(() => provider.LoadAsync());
    }
}
