# Data flow and database expectations

## Synchronization cycle

1. The application reads `settings.txt` and waits for the configured interval.
2. It pings the configured host. If the check fails, it logs the failure and does not attempt the upload on that cycle.
3. It reads rows from the local SQLite `maskine` table where `uploaded = 0`, limited by the configured batch size.
4. It inserts each measurement into the SQL Server table named on line 1 of `settings.txt`.
5. After each successful SQL insert, it marks matching local rows as uploaded using their `dato` value.
6. After the batch is inserted, it removes older SQLite records according to the retention setting.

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

- The upload state update matches rows by `dato`; timestamps should uniquely identify rows for reliable marking.
- SQLite cleanup runs only after a batch upload succeeds.
- Verify table names, column types, and date formats against the actual source and destination databases before deployment.
