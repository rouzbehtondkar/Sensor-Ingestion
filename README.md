# Sensor Ingestion

Backend technical task for ingesting sensor readings, validating and deduplicating input, evaluating configurable rules (including the stateful `SustainedAbove` operator), generating alerts, and exposing time-bucket aggregations.

## Current implementation

- JSONL parsing with malformed and semantically invalid record handling
- First-wins duplicate policy using `(deviceId, metric, ts, seq)`
- Configurable rule loading from `data/rules.json`
- Extensible comparison operators and batch `SustainedAbove` evaluation
- Acceptable/unacceptable reading classification
- Alert generation for confirmed `SustainedAbove` episodes
- Five-minute cooldown per `(ruleId, deviceId, metric)`
- Deterministic alert IDs and SQL Server primary-key enforcement to prevent duplicate alerts across process restarts
- SQL Server persistence for sensor readings with a composite primary key matching `(deviceId, metric, ts, seq)`
- Transactional, idempotent insertion of sensor readings and alerts
- Five-minute alert cooldown enforced against persisted alert history
- API processing report and alert response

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

On startup, the API calls `EnsureCreatedAsync` to create the database schema when the database does not already exist. This is a lightweight bootstrap for the assignment; a production deployment should use reviewed EF Core migrations instead.

The `SensorReadings` table uses `(DeviceId, Metric, Timestamp, Sequence)` as its primary key. This mirrors the input deduplication key and makes repeated ingestion idempotent at the database boundary. `Alerts` uses its deterministic `Id` as the primary key. The reading store checks existing keys inside a serializable transaction before inserting new rows.

## Remaining capabilities

- Time-bucket aggregation API for acceptable readings
- Additional end-to-end tests and processing documentation

## AI usage disclosure

AI assistance is used during implementation and documentation. Design decisions, code, tests, and trade-offs will be reviewed and validated as part of the submission.
