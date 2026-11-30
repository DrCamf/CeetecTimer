# Setup and configuration

## Requirements

- Windows, as the application currently uses Windows console APIs and a Windows-specific SQLite path.
- .NET 10 SDK to build, or the .NET 10 runtime to run a published framework-dependent build.
- Access to the machine's SQLite database and the configured SQL Server database.

## Build and run

From the repository directory:

```powershell
dotnet restore
dotnet build -c Release
dotnet run
```

The application reads `settings.txt` relative to its working directory. Create this file beside the executable (or start the app with that directory as its working directory). It is not included in the repository. The app creates or appends to `log.txt` in the working directory, so that directory must be writable.

## `settings.txt`

The file is positional: use one value per line, in this order. Keep all ten lines, including any intentionally blank values.

| Line | Meaning | Example / default |
|---|---|---|
| 1 | Destination SQL Server table name | `maskineMACHINE01` |
| 2 | Polling interval unit, in Danish | `sekunder`, `minutter`, `timer`, or `dage` |
| 3 | Polling interval count | `4` when blank |
| 4 | Hostname or address to ping before syncing | A reachable host name |
| 5 | Console visibility; values beginning with `s` show it | `synlig` |
| 6 | Number of days of uploaded SQLite data to retain | `2` when blank |
| 7 | Daytime SQLite batch size (`LIMIT`) | A positive integer |
| 8 | Nighttime SQLite batch size (`LIMIT`) | A positive integer |
| 9 | Night start time, `HH,MM,SS` | `23,30,0` |
| 10 | Night end time, `HH,MM,SS` | `04,30,0` |

The polling interval defaults to four units when line 3 is blank. An unrecognized unit is treated as minutes. Use positive numeric values for the batch sizes and retention period.

Lines 9–10 are intended to define a night window. Their parser uses comma-separated hours, minutes, and seconds. If either value is `0,0,0`, the application falls back to `23:30:00` or `04:30:00` for that boundary. The night-window implementation is currently unreliable; see [Known limitations](Troubleshooting.md#known-implementation-limitations).

## Machine-specific paths and SQL access

Before deployment, review the SQLite connection string in `Program.cs`; it currently points to a developer-specific Windows directory and uses the machine name for the database filename. Change it to the correct database location for the target installation.

Review `Db.cs` and `DbSql.InsertIntoSqlServer` for SQL Server connection configuration. SQL Server credentials must not be stored in source code or this wiki. Use a protected deployment configuration or secret store, and rotate credentials that may have been committed to source control.

The configured destination table must exist and its name must be trusted. The table name is currently interpolated into SQL statements rather than passed as a parameter. Avoid deployment-derived or user-controlled table names unless they are strictly allowlisted and validated.

At startup, `DbSql.IsTableSql` checks the configured table. It returns `1` when a table exists and `0` when it is missing or the check fails. The application treats `0` as permission to attempt table creation, and retries when creation fails.
