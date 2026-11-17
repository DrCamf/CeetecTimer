# CeetecTimer Wiki

CeetecTimer is a .NET 10 console application that periodically reads unuploaded machine measurements from a local SQLite database and sends them to SQL Server.

## Pages

- [Setup and configuration](Setup-and-Configuration.md)
- [Data flow and database expectations](Data-Flow.md)
- [Troubleshooting and known limitations](Troubleshooting.md)

## At a glance

- **Runtime:** .NET 10
- **Local store:** SQLite database containing a `maskine` table
- **Destination:** SQL Server table selected by configuration
- **Runtime files:** `settings.txt`, the local SQLite database, and write access to the application directory for `log.txt`

Start with [Setup and configuration](Setup-and-Configuration.md) before running the application. Do not put database passwords or other secrets in this wiki.
