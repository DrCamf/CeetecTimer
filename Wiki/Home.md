# CeetecTimer Wiki

CeetecTimer is a .NET 10 console application that periodically reads unuploaded machine measurements from a local SQLite database and sends them to SQL Server.

## Pages

- [Setup and configuration](Setup-and-Configuration.md)
- [Data flow and database expectations](Data-Flow.md)
- [Troubleshooting and known limitations](Troubleshooting.md)

## At a glance

- **Runtime:** .NET 10 console application
- **Local store:** SQLite `maskine` table
- **Destination:** Microsoft SQL Server tables selected by configuration
- **Deployment:** Windows, because the application uses Windows console APIs
- **Runtime files:** `settings.txt`, the local SQLite database, and write access to the application directory for `log.txt`

## How it works

The application repeatedly waits for the configured poll interval, checks a configured host with ping, reads pending rows (`uploaded = 0`) from SQLite, inserts them into SQL Server, marks matching SQLite rows uploaded, and removes data that falls outside the retention window.

Start with [Setup and configuration](Setup-and-Configuration.md) before running the application. Do not put database passwords or other secrets in this wiki.
