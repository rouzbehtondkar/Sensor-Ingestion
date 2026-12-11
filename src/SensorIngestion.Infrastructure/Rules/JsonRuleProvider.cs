using System.Text.Json;
using SensorIngestion.Application.Rules;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Infrastructure.Rules;

// قانون‌ها را از فایل JSON می‌خواند و به مدل دامنه تبدیل می‌کند.
public sealed class JsonRuleProvider(string filePath) : IRuleProvider
{
    // هنگام تبدیل نام ویژگی‌ها، تفاوت حروف بزرگ و کوچک نادیده گرفته می‌شود.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<IReadOnlyList<Rule>> LoadAsync(
        CancellationToken cancellationToken = default)
    {
        // اگر فایل قانون‌ها وجود نداشته باشد، خطای مشخصی اعلام می‌کنیم.
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("The rules JSON file was not found.", filePath);
        }

        // فایل به شکل ناهمگام باز می‌شود تا خواندن آن رشته اصلی اجرا را مسدود نکند.
        await using var stream = File.OpenRead(filePath);

        // محتوای فایل به فهرستی از قانون‌های دامنه تبدیل می‌شود.
        var rules = await JsonSerializer.DeserializeAsync<List<Rule>>(
            stream, JsonOptions, cancellationToken);

        // اگر محتوای فایل به فهرست تبدیل نشود یا تهی باشد، فهرست خالی برمی‌گردانیم.
        return rules ?? [];
    }
}
