# Data flow and database expectations

## Synchronization cycle

1. At startup, the application checks the configured destination table with `DbSql.IsTableSql`. The method returns `1` when the table exists and `0` when it is missing or could not be determined. If it returns `0`, startup attempts to create the table, retrying periodically after failures.
2. The application waits for the polling interval in `settings.txt`, then pings the configured host. A failed check is logged and skips the database work for that iteration.
3. It selects rows with `uploaded = 0` from the local SQLite `maskine` table. Lines 7 and 8 define daytime and nighttime limits, but the current `DateTime` and time-parsing implementation can prevent the night limit from being selected; see [Troubleshooting and known limitations](Troubleshooting.md).
4. It inserts each returned measurement into the SQL Server table named on line 1. After each insert, it attempts to set `uploaded = 1` for every SQLite row with the same `dato` value.
5. If `InsertIntoSqlServer` returns `true`, the caller runs SQLite retention cleanup using the number of days on line 6. The cleanup uses uploaded records and `v_id` boundaries; it looks for a record whose `dato` exactly matches the calculated cutoff date.

The read path filters out records with an empty `maskineNavn` or `dato`. Its index bookkeeping can fail after a record is removed, causing an exception and returning only the rows accumulated so far. Also, a failed upload-state update can stop processing the batch while `InsertIntoSqlServer` still returns `true`. See [Troubleshooting and known limitations](Troubleshooting.md) before relying on batch sizes, upload state, or retention behavior.

The application polls continuously. It does not expose a command-line interface or a one-shot sync mode.

The SQL Server insert and SQLite `uploaded = 1` update are separate operations. The update identifies rows by `dato`, so duplicate timestamps may mark more than one row uploaded.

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
- SQL Server inserts and SQLite upload-state updates are separate operations, not one transaction. If an update fails after an insert, a later cycle can insert the same measurement again.
- The caller runs SQLite cleanup whenever `InsertIntoSqlServer` returns `true`; that return value does not guarantee every upload-state update succeeded.
- Verify table names, column types, and date formats against the actual source and destination databases before deployment.
