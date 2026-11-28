# Planner performance on .NET 10

| Change | Why and where it helps | Alternative and cost |
|---|---|---|
| [Read-only NBomber mode](../tests/Bethuya.LoadTests/Program.cs) | Event listing and active-cycle lookup each receive 1,250 requests per second during the steady phase. Selecting this mode avoids mixing registration or event writes into the read measurement. | Reuses the existing GET scenario and report generator. The original workload remains the default. |
| [One SQL query for active-cycle lookup](../src/Hackmum.Bethuya.Backend/Services/PlanningCycleService.cs) | The event detail read previously fetched the latest cycle, then fetched its draft separately. The projection retrieves both together and disables change tracking for this read. | A cache introduces invalidation after draft, approval and publication. A new index would add write cost. Compare PostgreSQL execution plans and buffer reads on representative histories before adding one. |
| [One draft generator per cycle](../src/Hackmum.Bethuya.Backend/Services/PlanningCycleService.cs) | A PostgreSQL session advisory lock coordinates backend replicas before the expensive provider call. Concurrent requests for the same conversation receive HTTP 409 and can retry. Completed work replays only when the invocation input hash matches. | A process-local lock would miss competing replicas. A reservation table needs a migration and a recovery policy. The session lock consumes one extra physical connection per in-flight generation, releases on disconnect, and holds no database transaction across the provider call. A crash after provider success and before persistence can still cause another provider call on retry. |

## Running the read workload

From the repository root, use a .NET 10 SDK and a seeded performance backend. Supply the backend URL and an event that already has a planning cycle.

```powershell
dotnet run -c Release --project tests/Bethuya.LoadTests -- $baseUrl --reads $eventId
```

The target is p99 below 180 ms at 2,500 combined RPS. Record hardware, event and cycle counts, achieved RPS, errors, and p95/p99 for each route. Confirm both routes return HTTP 200 before the run. The active-cycle route applies the AI rate limiter, so record HTTP 429 separately. A run dominated by throttling measures admission policy rather than successful database reads. Keep provider latency in a separate workload.

## Regression checks

The [planner workflow suite](../tests/Hackmum.Bethuya.Tests/Workflows/PlanningCycleWorkflowTests.cs) checks duplicate replay and changed-input conflict. Its PostgreSQL concurrency case uses two contexts, pauses the first provider call, submits a duplicate, retries after completion, and reads back the active draft. Set BETHUYA_TEST_POSTGRES to a disposable PostgreSQL server connection with database creation permission to enable it. The test creates and removes its own uniquely named database.