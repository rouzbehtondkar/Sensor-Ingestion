# Sensor Ingestion

Backend technical task for ingesting sensor readings, validating and deduplicating input, evaluating configurable rules (including the stateful `SustainedAbove` operator), generating alerts, and exposing time-bucket aggregations.

## Current implementation

- JSONL parsing with malformed and semantically invalid record handling
- First-wins duplicate policy using `(deviceId, metric, ts, seq)`
- Configurable rule loading from `data/rules.json`
- Extensible comparison operators and batch `SustainedAbove` evaluation
- Acceptable/unacceptable reading classification persisted in SQL Server
- Alert generation for confirmed `SustainedAbove` episodes
- Five-minute cooldown per `(ruleId, deviceId, metric)`
- Deterministic alert IDs and SQL Server primary-key enforcement to prevent duplicate alerts across process restarts
- SQL Server persistence for sensor readings with a composite primary key matching `(deviceId, metric, ts, seq)`
- Transactional, idempotent insertion of sensor readings and alerts
- Five-minute alert cooldown enforced against persisted alert history
- Processing report and alert response
- Time-bucket aggregation API for acceptable readings only

## Aggregation API

`GET /api/aggregation` accepts these query parameters:

- `deviceId`: exact device identifier
- `metric`: `temperature`, `pressure`, or `vibration`
- `from`: inclusive UTC start timestamp
- `to`: exclusive UTC end timestamp
- `bucketSizeSeconds`: positive bucket size in seconds

Example:

```http
GET /api/aggregation?deviceId=PUMP-01&metric=temperature&from=2026-01-01T00:00:00Z&to=2026-01-02T00:00:00Z&bucketSizeSeconds=3600
```

Buckets are aligned from the requested `from` timestamp. Each bucket covers `[start, end)`; the final bucket may be shorter when the requested range is not evenly divisible by the bucket size. Empty buckets are included with `count: 0` and null average/min/max values. The `to` timestamp is exclusive.

Only readings classified as acceptable are included. Classifications are stored in the `ReadingClassifications` table with the same composite key as their sensor reading. Reprocessing updates classifications, so a change in rules is reflected in subsequent aggregation results.

The endpoint rejects non-UTC timestamps, invalid metrics, non-positive bucket sizes, reversed or empty ranges, and requests that would create more than 10,000 buckets.

## Alert behavior and trade-offs

A sustained episode produces one alert containing its start and end event timestamps and peak observed value. Episodes for the same rule, device, and metric are suppressed when the next episode starts within five minutes of the previous alert's end timestamp.

The API uses `SqlServerAlertStore`. Alert IDs are deterministic and the database primary key prevents duplicate episodes across process restarts. Alert insertion and cooldown evaluation run in a serializable transaction. `InMemoryAlertStore` remains available for isolated tests.

The batch `SustainedAbove` operator sorts readings by event timestamp and assumes the condition persists between consecutive observed readings. A large gap between readings does not by itself end an episode; this is a documented simplifying assumption for the supplied batch input.

## Technology stack

- .NET 10 / ASP.NET Core Web API
- Layered architecture with Domain, Application, Infrastructure, and API projects
- SQL Server persistence through Entity Framework Core 10
- Batch processing using event-time ordering for the supplied JSONL input

## SQL Server setup

The API reads the `ConnectionStrings:SensorIngestion` setting from `src/SensorIngestion.Api/appsettings.json`. The default connection targets a local SQL Server instance named `localhost` and a database named `SensorIngestionDb`. Update the server name and authentication settings for your SQL Server installation before running the API.

On startup, the API calls `EnsureCreatedAsync` to create the database schema when the database does not already exist. Because `EnsureCreatedAsync` does not update an existing schema, startup also creates the `ReadingClassifications` table and its index if they are missing. This is a lightweight bootstrap for the assignment; a production deployment should use reviewed EF Core migrations instead.

The `SensorReadings` table uses `(DeviceId, Metric, Timestamp, Sequence)` as its primary key. This mirrors the input deduplication key and makes repeated ingestion idempotent at the database boundary. `ReadingClassifications` uses the same key and a foreign key to `SensorReadings`. `Alerts` uses its deterministic `Id` as the primary key. The reading store checks existing keys inside a serializable transaction.

## AI usage disclosure

AI assistance is used during implementation and documentation. Design decisions, code, tests, and trade-offs will be reviewed and validated as part of the submission.
