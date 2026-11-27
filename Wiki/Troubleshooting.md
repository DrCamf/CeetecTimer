# Troubleshooting and known limitations

## Check `log.txt`

Runtime errors and connectivity failures are appended to `log.txt` in the working directory. Confirm the application can write there and that it is being launched with the expected working directory.

## Common checks

- **Settings file errors:** Ensure `settings.txt` exists in the working directory and contains the expected eight lines. Check numeric values on lines 3, 6, 7, and 8.
- **No upload:** Confirm the configured ping target is reachable, pending SQLite rows have `uploaded = 0`, and the SQL Server endpoint and destination table are accessible.
- **SQLite open failure:** Confirm the path in `Program.cs` exists and the process has permission to read and update the database.
- **SQL Server failure:** Review SQL Server connection configuration in `Db.cs` and `DbSql.cs`, network/firewall access, and destination table schema. Never put secrets in issue reports or logs.
- **Unexpected cleanup:** Inspect the most recent uploaded `dato` values and the retention period configured on line 6.

## Known implementation limitations

- Day/night batch selection does not work as intended: `GetDataSqlite` initializes its clock to the default `DateTime` value (midnight), and the condition requires the time to be both later than 23:30 and earlier than 04:30. It therefore selects the daytime limit (line 7), not the nighttime limit (line 8).
- `GetDataSqlite` starts its result index at zero, so a valid first row does not itself cause an out-of-range error. However, after an invalid row is removed, the index can become larger than the list when another row is read. The exception is logged and the method returns its partial list. Check `log.txt` for an `Error reading data from SQLite database` entry if rows with an empty `maskineNavn` or `dato` are present or reads appear incomplete.
- After repeated ping failures, the `turn` counter can cause the main loop to skip further connectivity checks. A restart may be needed to resume; investigate this behavior before relying on unattended recovery.
- Console visibility is controlled through Windows-specific APIs. This application is not currently a portable Linux container workload despite the presence of a Dockerfile.
- If marking a row uploaded in SQLite fails after its SQL insert, `InsertIntoSqlServer` stops processing the rest of the batch but still returns `true`. The main loop may then run retention cleanup; a later cycle can also insert the unmarked row again. Do not treat a successful return as proof that the full batch was inserted and marked, and make the destination tolerant of duplicates.
