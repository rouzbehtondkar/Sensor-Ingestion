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
- Deterministic alert IDs to prevent duplicate alerts when the same input is processed again during the same API process lifetime
- API processing report and alert response

## Alert behavior and trade-offs

A sustained episode produces one alert containing its start and end event timestamps and peak observed value. Episodes for the same rule, device, and metric are suppressed when the next episode starts within five minutes of the previous alert's end timestamp.

The current `InMemoryAlertStore` keeps alert IDs and cooldown state in process memory. This supports idempotent reruns while the API process remains running, but the state is lost when the process restarts. Durable idempotency across restarts requires a persistent alert store and a unique constraint on the deterministic alert ID; this is intentionally left for the persistence stage.

The batch `SustainedAbove` operator sorts readings by event timestamp and assumes the condition persists between consecutive observed readings. A large gap between readings does not by itself end an episode; this is a documented simplifying assumption for the supplied batch input.

## Planned stack

- .NET 10 / ASP.NET Core Web API
- Layered architecture with Domain, Application, Infrastructure, and API projects
- SQLite persistence through Entity Framework Core
- Batch processing using event-time ordering for the supplied JSONL input

## Remaining capabilities

- Persistent storage for readings and alerts
- Time-bucket aggregation API for acceptable readings
- Additional end-to-end tests and processing documentation

## AI usage disclosure

AI assistance is used during implementation and documentation. Design decisions, code, tests, and trade-offs will be reviewed and validated as part of the submission.
