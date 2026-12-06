using SensorIngestion.Application.Ingestion;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSingleton<ReadingJsonLineParser>();
builder.Services.AddScoped<JsonLinesIngestionService>();

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "SensorIngestion.Api",
    status = "running"
}));

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy"
}));

app.MapPost(
    "/api/ingestion/run",
    async (
        IWebHostEnvironment environment,
        IConfiguration configuration,
        JsonLinesIngestionService ingestionService,
        CancellationToken cancellationToken) =>
    {
        var configuredPath = configuration["Ingestion:FilePath"]
            ?? "../../data/readings.jsonl";

        var filePath = Path.GetFullPath(
            Path.Combine(environment.ContentRootPath, configuredPath));

        if (!File.Exists(filePath))
        {
            return (IResult)Results.NotFound(new
            {
                message = "The readings JSONL file was not found.",
                expectedPath = filePath
            });
        }

        var result = await ingestionService.ProcessFileAsync(
            filePath,
            cancellationToken);

        return (IResult)Results.Ok(result.Report);
    });

app.Run();

public partial class Program
{
}
