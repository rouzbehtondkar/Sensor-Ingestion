# Sensor Ingestion

Backend technical task for ingesting sensor readings, validating and deduplicating input, evaluating configurable rules (including the stateful `SustainedAbove` operator), generating alerts, and exposing time-bucket aggregations.

## Status

Project scaffold is being established. Implementation will be added incrementally with focused commits.

## Planned stack

- .NET 10 / ASP.NET Core Web API
- Layered architecture with Domain, Application, Infrastructure, and API projects
- SQLite persistence through Entity Framework Core
- Batch processing using event-time ordering for the supplied JSONL input

## Planned capabilities

- JSONL ingestion with malformed and semantically invalid record handling
- First-wins duplicate policy using `(deviceId, metric, ts, seq)`
- Extensible rule operators, including stateful `SustainedAbove`
- Alert episodes with a five-minute cooldown
- Idempotent processing and acceptable-reading aggregations
- Automated tests and a processing report

## AI usage disclosure

AI assistance is used during implementation and documentation. Design decisions, code, tests, and trade-offs will be reviewed and validated as part of the submission.
