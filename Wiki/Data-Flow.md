# Data flow and database expectations

## Synchronization cycle

1. On each loop iteration, the application waits for the configured interval from `settings.txt`, then pings the configured host. If the check fails, it logs the failure and does not attempt a read or upload on that iteration.
2. It queries the local SQLite `maskine` table for rows where `uploaded = 0`, using the configured daytime or nighttime batch size (lines 7 and 8).
3. It inserts the returned measurements into the SQL Server table named on line 1 of `settings.txt`.
4. After each successful SQL insert, it attempts to mark all local rows with the same `dato` value as uploaded.
5. When `InsertIntoSqlServer` reports success, the application runs SQLite retention cleanup using the value on line 6.

The current implementation has important limitations affecting these steps: line 8 is not selected, the SQLite read can stop after its first row, and a failed upload-state update can still be reported as a successful insert batch. See [Troubleshooting and known limitations](Troubleshooting.md) before relying on batch sizes, upload state, or retention behavior.

The application polls continuously. It does not expose a command-line interface or a one-shot sync mode.

## Local SQLite schema

The `maskine` table is expected to contain at least these columns:

| Column | Use |
|---|---|
| `v_id` | Local row identifier, used by retention cleanup |
| `uploaded` | `0` for pending records; `1` for uploaded records |
| `maskineNavn` | Machine name |
| `dato` | Measurement date/time; also used when marking rows uploaded |
| `weightResult`, `lowerLimit`, `paintTarget`, `upperLimit` | Main measurement and limits |
| `weight11`, `weight12`, `weightSum11_12`, `weight21`, `weight22`, `weightSum21_22` | Weight measurements and sums |

The destination SQL Server table must have the corresponding measurement columns. Its table identifier must be supplied in configuration and must be a valid table name for the connected database.

## Operational notes

- The upload state update matches rows by `dato` and can therefore affect multiple rows if timestamps are not unique.
- The caller runs SQLite cleanup whenever `InsertIntoSqlServer` returns `true`; that return value does not guarantee every upload-state update succeeded.
- Verify table names, column types, and date formats against the actual source and destination databases before deployment.
