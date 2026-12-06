using Microsoft.EntityFrameworkCore;
using SensorIngestion.Application.Aggregation;
using SensorIngestion.Application.Alerts;
using SensorIngestion.Application.Ingestion;
using SensorIngestion.Application.Persistence;
using SensorIngestion.Application.Processing;
using SensorIngestion.Application.Rules;
using SensorIngestion.Infrastructure.Alerts;
using SensorIngestion.Infrastructure.Persistence;
using SensorIngestion.Infrastructure.Rules;

var builder = WebApplication.CreateBuilder(args);

var rulesPath = Path.GetFullPath(Path.Combine(
    builder.Environment.ContentRootPath,
    builder.Configuration["Ingestion:RulesPath"] ?? "../../data/rules.json"));

var connectionString = builder.Configuration.GetConnectionString("SensorIngestion")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:SensorIngestion must be configured.");

builder.Services.AddDbContext<SensorIngestionDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSingleton<ReadingJsonLineParser>();
builder.Services.AddScoped<JsonLinesIngestionService>();
builder.Services.AddSingleton<IRuleProvider>(_ => new JsonRuleProvider(rulesPath));
builder.Services.AddSingleton(_ => new RuleEngine(DefaultRuleOperators.Create()));
builder.Services.AddScoped<ISensorReadingStore, SqlServerSensorReadingStore>();
builder.Services.AddScoped<IReadingClassificationStore, SqlServerReadingClassificationStore>();
builder.Services.AddScoped<IReadingAggregationStore, SqlServerReadingAggregationStore>();
builder.Services.AddScoped<IAlertStore, SqlServerAlertStore>();
builder.Services.AddScoped<AlertGenerationService>();
builder.Services.AddScoped<SensorProcessingService>();
builder.Services.AddScoped<ReadingAggregationService>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<SensorIngestionDbContext>();
    await dbContext.Database.EnsureCreatedAsync();

    // EnsureCreated database موجود را تغییر نمی‌دهد؛ این دستور جدول جدید را به دیتابیس قبلی اضافه می‌کند.
    await dbContext.Database.ExecuteSqlRawAsync("""
        IF OBJECT_ID(N'dbo.ReadingClassifications', N'U') IS NULL
        BEGIN
            CREATE TABLE [dbo].[ReadingClassifications] (
                [DeviceId] nvarchar(200) COLLATE Latin1_General_100_BIN2 NOT NULL,
                [Metric] nvarchar(50) COLLATE Latin1_General_100_BIN2 NOT NULL,
                [Timestamp] datetimeoffset NOT NULL,
                [Sequence] int NOT NULL,
                [Classification] int NOT NULL,
                CONSTRAINT [PK_ReadingClassifications]
                    PRIMARY KEY ([DeviceId], [Metric], [Timestamp], [Sequence]),
                CONSTRAINT [FK_ReadingClassifications_SensorReadings]
                    FOREIGN KEY ([DeviceId], [Metric], [Timestamp], [Sequence])
                    REFERENCES [dbo].[SensorReadings] ([DeviceId], [Metric], [Timestamp], [Sequence])
                    ON DELETE CASCADE
            );
        END;

        IF NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE [name] = N'IX_ReadingClassifications_DeviceId_Metric_Timestamp_Classification'
              AND [object_id] = OBJECT_ID(N'dbo.ReadingClassifications'))
        BEGIN
            CREATE INDEX [IX_ReadingClassifications_DeviceId_Metric_Timestamp_Classification]
            ON [dbo].[ReadingClassifications] ([DeviceId], [Metric], [Timestamp], [Classification]);
        END;
        """);
}

app.MapGet("/", () => Results.Ok(new { service = "SensorIngestion.Api", status = "running" }));
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

app.MapGet("/api/aggregation", async (
    string deviceId,
    string metric,
    DateTimeOffset from,
    DateTimeOffset to,
    int bucketSizeSeconds,
    ReadingAggregationService aggregationService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var result = await aggregationService.AggregateAsync(
            deviceId, metric, from, to, bucketSizeSeconds, cancellationToken);
        return (IResult)Results.Ok(result);
    }
    catch (ArgumentException exception)
    {
        return (IResult)Results.BadRequest(new { error = exception.Message });
    }
});

app.MapPost("/api/ingestion/run", async (
    IWebHostEnvironment environment,
    IConfiguration configuration,
    SensorProcessingService processingService,
    CancellationToken cancellationToken) =>
{
    var configuredPath = configuration["Ingestion:FilePath"] ?? "../../data/readings.jsonl";
    var filePath = Path.GetFullPath(Path.Combine(environment.ContentRootPath, configuredPath));

    if (!File.Exists(filePath))
    {
        return (IResult)Results.NotFound(new
        {
            message = "The readings JSONL file was not found.",
            expectedPath = filePath
        });
    }

    try
    {
        var result = await processingService.ProcessFileAsync(filePath, cancellationToken);
        return (IResult)Results.Ok(new
        {
            ingestion = result.IngestionReport,
            newReadingsPersisted = result.PersistedReadings,
            rulesLoaded = result.RulesLoaded,
            ruleEvaluations = result.RuleEvaluations,
            ruleViolations = result.RuleViolations,
            acceptableReadings = result.AcceptableReadings.Count,
            unacceptableReadings = result.UnacceptableReadings.Count,
            alertsGenerated = result.Alerts.Count,
            alerts = result.Alerts,
            unacceptableDetails = result.UnacceptableReadings.Select(item => new
            {
                item.Reading.DeviceId,
                item.Reading.Metric,
                item.Reading.Timestamp,
                item.Reading.Value,
                item.Reading.Sequence,
                violations = item.Violations.Select(violation => new
                {
                    violation.RuleId,
                    violation.Reason
                })
            })
        });
    }
    catch (FileNotFoundException exception)
    {
        return (IResult)Results.Problem(
            title: "Rules file not found",
            detail: exception.Message,
            statusCode: StatusCodes.Status500InternalServerError);
    }
});

app.Run();

public partial class Program { }
