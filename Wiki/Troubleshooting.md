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

- Day/night batch selection is currently unreliable: `GetDataSqlite` initializes its clock to the default `DateTime` value (midnight), and its time-range condition spans across midnight using a comparison that cannot be true as written. Do not rely on line 8 taking effect until the selection logic is corrected and tested.
- After repeated ping failures, the `turn` counter can cause the main loop to skip further connectivity checks. A restart may be needed to resume; investigate this behavior before relying on unattended recovery.
- Console visibility is controlled through Windows-specific APIs. This application is not currently a portable Linux container workload despite the presence of a Dockerfile.
- SQL insert success and the SQLite upload-state update are separate operations. If the SQL insert succeeds but updating SQLite fails, a later cycle may insert that record again. The destination should be designed to tolerate or detect duplicates.
