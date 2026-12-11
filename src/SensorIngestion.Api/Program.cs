// قابلیت‌های مورد نیاز برای کار با پایگاه داده و ثبت سرویس‌ها را وارد می‌کنیم.
using Microsoft.EntityFrameworkCore;
// سرویس ساخت گزارش تجمیعی قرائت‌ها از این فضای نام می‌آید.
using SensorIngestion.Application.Aggregation;
// قراردادها و منطق تولید هشدار در این بخش تعریف شده‌اند.
using SensorIngestion.Application.Alerts;
// منطق خواندن و پردازش فایل ورودی در این بخش قرار دارد.
using SensorIngestion.Application.Ingestion;
// قراردادهای انتزاعی ذخیره‌سازی داده‌ها در این بخش تعریف شده‌اند.
using SensorIngestion.Application.Persistence;
// سرویس هماهنگ‌کننده پردازش حسگرها از این بخش می‌آید.
using SensorIngestion.Application.Processing;
// موتور و قراردادهای مربوط به قوانین از این بخش وارد می‌شوند.
using SensorIngestion.Application.Rules;
// پیاده‌سازی فنی ذخیره هشدارها در این بخش قرار دارد.
using SensorIngestion.Infrastructure.Alerts;
// پیاده‌سازی‌های SQL Server و مدل پایگاه داده از این بخش می‌آیند.
using SensorIngestion.Infrastructure.Persistence;
// بارگذاری قوانین از فایل JSON در این بخش پیاده‌سازی شده است.
using SensorIngestion.Infrastructure.Rules;

// سازنده برنامه وب را ایجاد می‌کنیم؛ این شیء تنظیمات و سرویس‌های برنامه را جمع‌آوری می‌کند.
var builder = WebApplication.CreateBuilder(args);

// مسیر فایل قوانین را بر اساس پوشه اجرای برنامه به یک مسیر کامل تبدیل می‌کنیم.
var rulesPath = Path.GetFullPath(Path.Combine(
    // پوشه اصلی برنامه وب، مبنای محاسبه مسیر نسبی است.
    builder.Environment.ContentRootPath,
    // اگر مسیر در تنظیمات تعیین نشده باشد، مسیر پیش‌فرض فایل قوانین استفاده می‌شود.
    builder.Configuration["Ingestion:RulesPath"] ?? "../../data/rules.json"));

// رشته اتصال را از تنظیمات می‌خوانیم؛ اگر وجود نداشته باشد، اجرای برنامه با خطای روشن متوقف می‌شود.
var connectionString = builder.Configuration.GetConnectionString("SensorIngestion")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:SensorIngestion must be configured.");

// تنظیمات اتصال EF Core به SQL Server را در مخزن سرویس‌های برنامه ثبت می‌کنیم.
builder.Services.AddDbContext<SensorIngestionDbContext>(options =>
    options.UseSqlServer(connectionString));

// امکان شناسایی خودکار مسیرهای API و نمایش اطلاعات آن‌ها را فعال می‌کنیم.
builder.Services.AddEndpointsApiExplorer();
// تجزیه‌کننده هر خط JSONL را به صورت Singleton ثبت می‌کنیم؛ این کلاس وضعیت وابسته به درخواست ندارد.
builder.Services.AddSingleton<ReadingJsonLineParser>();
// سرویس ورود اطلاعات در هر محدوده درخواست ساخته می‌شود تا وابستگی‌های همان درخواست را دریافت کند.
builder.Services.AddScoped<JsonLinesIngestionService>();
// منبع قوانین را یک بار می‌سازیم و مسیر فایل قوانین را به آن می‌دهیم.
builder.Services.AddSingleton<IRuleProvider>(_ => new JsonRuleProvider(rulesPath));
// موتور قوانین با عملگرهای پیش‌فرض ساخته می‌شود و در طول عمر برنامه قابل استفاده است.
builder.Services.AddSingleton(_ => new RuleEngine(DefaultRuleOperators.Create()));
// قرارداد ذخیره قرائت‌ها را به پیاده‌سازی SQL Server متصل می‌کنیم.
builder.Services.AddScoped<ISensorReadingStore, SqlServerSensorReadingStore>();
// قرارداد ذخیره نتیجه دسته‌بندی قرائت‌ها را به پیاده‌سازی SQL Server متصل می‌کنیم.
builder.Services.AddScoped<IReadingClassificationStore, SqlServerReadingClassificationStore>();
// قرارداد خواندن داده‌های لازم برای گزارش تجمیعی را به پیاده‌سازی SQL Server متصل می‌کنیم.
builder.Services.AddScoped<IReadingAggregationStore, SqlServerReadingAggregationStore>();
// قرارداد نگهداری هشدارها را به پیاده‌سازی SQL Server متصل می‌کنیم.
builder.Services.AddScoped<IAlertStore, SqlServerAlertStore>();
// سرویس تولید هشدار را در محدوده هر درخواست ثبت می‌کنیم.
builder.Services.AddScoped<AlertGenerationService>();
// سرویس اصلی هماهنگ‌کننده پردازش داده‌های حسگر را ثبت می‌کنیم.
builder.Services.AddScoped<SensorProcessingService>();
// سرویس محاسبه میانگین، کمینه و بیشینه در بازه‌های زمانی را ثبت می‌کنیم.
builder.Services.AddScoped<ReadingAggregationService>();

// برنامه وب را با سرویس‌ها و تنظیمات ثبت‌شده می‌سازیم.
var app = builder.Build();

// یک محدوده مستقل برای آماده‌سازی پایگاه داده ایجاد می‌کنیم.
await using (var scope = app.Services.CreateAsyncScope())
{
    // نمونه DbContext را از تزریق وابستگی دریافت می‌کنیم.
    var dbContext = scope.ServiceProvider.GetRequiredService<SensorIngestionDbContext>();
    // اگر پایگاه داده یا جدول‌های مدل هنوز وجود نداشته باشند، آن‌ها را ایجاد می‌کند.
    // توجه: این متد ساختار پایگاه داده موجود را به‌روزرسانی نمی‌کند؛ برای تغییرات بعدی Migration مناسب‌تر است.
    await dbContext.Database.EnsureCreatedAsync();

    // جدول دسته‌بندی قرائت‌ها و شاخص آن را در صورت نبودن ایجاد می‌کنیم.
    // این دستور برای هماهنگ کردن ساختار دیتابیس موجود با نسخه فعلی برنامه اضافه شده است.
    await dbContext.Database.ExecuteSqlRawAsync("""
        -- اگر جدول دسته‌بندی وجود ندارد، آن را بساز.
        IF OBJECT_ID(N'dbo.ReadingClassifications', N'U') IS NULL
        BEGIN
            CREATE TABLE [dbo].[ReadingClassifications] (
                -- شناسه دستگاه بخشی از کلید اصلی مرکب است.
                [DeviceId] nvarchar(200) COLLATE Latin1_General_100_BIN2 NOT NULL,
                -- نوع شاخص حسگر بخشی از کلید اصلی مرکب است.
                [Metric] nvarchar(50) COLLATE Latin1_General_100_BIN2 NOT NULL,
                -- زمان ثبت قرائت بخشی از کلید اصلی مرکب است.
                [Timestamp] datetimeoffset NOT NULL,
                -- شماره توالی برای تمایز قرائت‌های هم‌زمان استفاده می‌شود.
                [Sequence] int NOT NULL,
                -- نتیجه دسته‌بندی قرائت در این ستون ذخیره می‌شود.
                [Classification] int NOT NULL,
                -- ترکیب چهار ستون اول، هر قرائت را به صورت یکتا مشخص می‌کند.
                CONSTRAINT [PK_ReadingClassifications]
                    PRIMARY KEY ([DeviceId], [Metric], [Timestamp], [Sequence]),
                -- هر دسته‌بندی باید به قرائت اصلی موجود در جدول SensorReadings اشاره کند.
                CONSTRAINT [FK_ReadingClassifications_SensorReadings]
                    FOREIGN KEY ([DeviceId], [Metric], [Timestamp], [Sequence])
                    REFERENCES [dbo].[SensorReadings] ([DeviceId], [Metric], [Timestamp], [Sequence])
                    ON DELETE CASCADE
            );
        END;

        -- بررسی می‌کنیم شاخص مورد نیاز از قبل ساخته نشده باشد.
        IF NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE [name] = N'IX_ReadingClassifications_DeviceId_Metric_Timestamp_Classification'
              AND [object_id] = OBJECT_ID(N'dbo.ReadingClassifications'))
        BEGIN
            -- این شاخص جست‌وجو و فیلتر بر اساس دستگاه، شاخص، زمان و دسته‌بندی را سریع‌تر می‌کند.
            CREATE INDEX [IX_ReadingClassifications_DeviceId_Metric_Timestamp_Classification]
            ON [dbo].[ReadingClassifications] ([DeviceId], [Metric], [Timestamp], [Classification]);
        END;
        """);
}

// مسیر ریشه فقط برای اطمینان از زنده بودن سرویس، نام و وضعیت آن را برمی‌گرداند.
app.MapGet("/", () => Results.Ok(new { service = "SensorIngestion.Api", status = "running" }));
// مسیر سلامت برای بررسی ساده در دسترس بودن برنامه استفاده می‌شود.
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

// این مسیر قرائت‌های یک دستگاه و یک شاخص را در بازه‌های زمانی مشخص خلاصه می‌کند.
app.MapGet("/api/aggregation", async (
    // شناسه دستگاه از پارامترهای نشانی درخواست دریافت می‌شود.
    string deviceId,
    // نوع شاخص مورد نظر مانند temperature از درخواست دریافت می‌شود.
    string metric,
    // ابتدای بازه زمانی گزارش از درخواست دریافت می‌شود.
    DateTimeOffset from,
    // انتهای بازه زمانی گزارش از درخواست دریافت می‌شود.
    DateTimeOffset to,
    // اندازه هر بازه بر حسب ثانیه از درخواست دریافت می‌شود.
    int bucketSizeSeconds,
    // سرویس محاسبه گزارش به صورت خودکار به این مسیر تزریق می‌شود.
    ReadingAggregationService aggregationService,
    // این توکن اجازه می‌دهد عملیات هنگام لغو درخواست متوقف شود.
    CancellationToken cancellationToken) =>
{
    try
    {
        // درخواست محاسبه گزارش را به لایه کاربردی می‌سپاریم.
        var result = await aggregationService.AggregateAsync(
            deviceId, metric, from, to, bucketSizeSeconds, cancellationToken);
        // نتیجه موفق با وضعیت HTTP 200 به فراخواننده برگردانده می‌شود.
        return (IResult)Results.Ok(result);
    }
    catch (ArgumentException exception)
    {
        // ورودی نامعتبر با وضعیت HTTP 400 و توضیح خطا گزارش می‌شود.
        return (IResult)Results.BadRequest(new { error = exception.Message });
    }
});

// این مسیر فایل داده‌های حسگر را می‌خواند، پردازش می‌کند و نتیجه را گزارش می‌دهد.
app.MapPost("/api/ingestion/run", async (
    // محیط اجرای برنامه برای محاسبه مسیر فایل استفاده می‌شود.
    IWebHostEnvironment environment,
    // تنظیمات برنامه برای خواندن مسیر فایل ورودی استفاده می‌شوند.
    IConfiguration configuration,
    // سرویس پردازش، مراحل ورود داده و ارزیابی قوانین را هماهنگ می‌کند.
    SensorProcessingService processingService,
    // توکن لغو برای توقف امن عملیات طولانی استفاده می‌شود.
    CancellationToken cancellationToken) =>
{
    // مسیر فایل از تنظیمات خوانده می‌شود و در نبود آن مسیر پیش‌فرض انتخاب می‌شود.
    var configuredPath = configuration["Ingestion:FilePath"] ?? "../../data/readings.jsonl";
    // مسیر نسبی را به مسیر کامل روی دیسک تبدیل می‌کنیم.
    var filePath = Path.GetFullPath(Path.Combine(environment.ContentRootPath, configuredPath));

    // پیش از شروع پردازش بررسی می‌کنیم فایل واقعاً وجود داشته باشد.
    if (!File.Exists(filePath))
    {
        // اگر فایل پیدا نشد، پاسخ 404 همراه با مسیر مورد انتظار برمی‌گردانیم.
        return (IResult)Results.NotFound(new
        {
            message = "The readings JSONL file was not found.",
            expectedPath = filePath
        });
    }

    try
    {
        // تمام مراحل پردازش فایل را به سرویس کاربردی می‌سپاریم.
        var result = await processingService.ProcessFileAsync(filePath, cancellationToken);
        // خلاصه پردازش و جزئیات قرائت‌های نامعتبر از نظر قوانین را برمی‌گردانیم.
        return (IResult)Results.Ok(new
        {
            // آمار خواندن و تجزیه خطوط فایل ورودی.
            ingestion = result.IngestionReport,
            // تعداد قرائت‌های جدیدی که واقعاً در پایگاه داده ذخیره شده‌اند.
            newReadingsPersisted = result.PersistedReadings,
            // تعداد قانون‌هایی که از فایل تنظیمات بارگذاری شده‌اند.
            rulesLoaded = result.RulesLoaded,
            // تعداد دفعات ارزیابی قانون روی داده‌ها.
            ruleEvaluations = result.RuleEvaluations,
            // تعداد مواردی که شرط یک قانون را نقض کرده‌اند.
            ruleViolations = result.RuleViolations,
            // تعداد قرائت‌هایی که قابل قبول تشخیص داده شده‌اند.
            acceptableReadings = result.AcceptableReadings.Count,
            // تعداد قرائت‌هایی که غیرقابل قبول تشخیص داده شده‌اند.
            unacceptableReadings = result.UnacceptableReadings.Count,
            // تعداد هشدارهایی که در این اجرا تولید شده‌اند.
            alertsGenerated = result.Alerts.Count,
            // خود هشدارهای تولیدشده برای مشاهده جزئیات.
            alerts = result.Alerts,
            // برای هر قرائت غیرقابل قبول، مشخصات قرائت و علت نقض قانون را برمی‌گردانیم.
            unacceptableDetails = result.UnacceptableReadings.Select(item => new
            {
                // شناسه دستگاهی که قرائت را ارسال کرده است.
                item.Reading.DeviceId,
                // نوع شاخص اندازه‌گیری‌شده.
                item.Reading.Metric,
                // زمان ثبت قرائت.
                item.Reading.Timestamp,
                // مقدار اندازه‌گیری‌شده توسط حسگر.
                item.Reading.Value,
                // شماره توالی قرائت برای تشخیص داده‌های هم‌زمان.
                item.Reading.Sequence,
                // فهرست قانون‌هایی که این قرائت نقض کرده است.
                violations = item.Violations.Select(violation => new
                {
                    // شناسه قانون نقض‌شده.
                    violation.RuleId,
                    // توضیح علت نقض قانون.
                    violation.Reason
                })
            })
        });
    }
    catch (FileNotFoundException exception)
    {
        // نبودن فایل قوانین یا فایل مورد نیاز داخلی با خطای سرور گزارش می‌شود.
        return (IResult)Results.Problem(
            title: "Rules file not found",
            detail: exception.Message,
            statusCode: StatusCodes.Status500InternalServerError);
    }
});

// اجرای برنامه وب را آغاز می‌کنیم و تا زمان خاموش شدن میزبان به درخواست‌ها پاسخ می‌دهیم.
app.Run();

// این کلاس عمومی‌سازی‌شده به پروژه آزمون اجازه می‌دهد نقطه ورود برنامه را در آزمون‌های یکپارچه بسازد.
public partial class Program { }
