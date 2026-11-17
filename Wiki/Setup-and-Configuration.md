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

The file is positional: use one value per line, in this order. Keep all eight lines, including any intentionally blank values.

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

The polling interval defaults to four units when line 3 is blank. An unrecognized unit is treated as minutes. Use positive numeric values for the batch sizes and retention period.

## Machine-specific paths and SQL access

Before deployment, review the SQLite connection string in `Program.cs`; it currently points to a developer-specific Windows directory and uses the machine name for the database filename. Change it to the correct database location for the target installation.

Review `Db.cs` and `DbSql.InsertIntoSqlServer` for SQL Server connection configuration. Do not commit credentials. Use an appropriate secret store or protected deployment configuration, and rotate any credentials that may have been committed to source control. The configured destination table must exist and its name must be trusted; the table name is interpolated into SQL rather than passed as a SQL parameter.
