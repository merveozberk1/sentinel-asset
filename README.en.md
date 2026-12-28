# Sentinel Asset

[![Tests](https://github.com/merveozberk1/sentinel-asset/actions/workflows/tests.yml/badge.svg)](https://github.com/merveozberk1/sentinel-asset/actions/workflows/tests.yml)

[Türkçe](README.md) | **English**

A desktop application for managing technical equipment and who it is assigned to. It tracks an organization's inventory, current holders, assignment and return history, and maintenance and fault records.

> Course project. Built with C#, Avalonia UI, Entity Framework Core and PostgreSQL. Runs on macOS, Windows and Linux. The user interface is in Turkish.

![Dashboard](https://raw.githubusercontent.com/merveozberk1/sentinel-asset-showcase/HEAD/screenshots/01-dashboard.png)

More screenshots: [sentinel-asset-showcase](https://github.com/merveozberk1/sentinel-asset-showcase)

## Features

- **Dashboard:** equipment counts by status (total, assigned, in storage, in maintenance, faulty) and recent activity, including who performed it
- **Equipment:** create, edit, delete, search, filter by category and status, generate QR codes and save them as PNG
- **Equipment card:** status, current holder, full assignment history and maintenance history on one screen; open it by typing or scanning the equipment code
- **Personnel:** create, edit, delete and search, with validation of Turkish ID numbers (checksum), passport numbers and phone numbers
- **Assignments:** assign and return equipment without losing history; export a handover form as PDF with signature fields
- **Maintenance:** open, start and complete records; equipment status updates automatically
- **Reports:** five reports built with raw SQL, with the query visible on screen; export to Excel and PDF
- **Settings:** change password, manage categories, reset sample data

## Business rules

- An item can be assigned to only one person at a time. This is enforced both in C# and in the database with a partial unique index.
- Equipment that is faulty or in maintenance cannot be assigned, and inactive personnel cannot receive equipment.
- Returning an item fills in `ReturnDate` instead of deleting the record, so history is preserved.
- Equipment and personnel with history cannot be deleted (foreign key `RESTRICT`).
- Personnel who still hold equipment cannot be deactivated.
- Dates cannot be in the future and must be consistent with each other.

## Security

| Topic | Approach |
|---|---|
| Password storage | PBKDF2-SHA256, 600,000 iterations, random salt per password; older hashes are upgraded at login |
| Admin account | No default credentials in the code; the first user sets their own password (at least 8 characters) |
| Brute force | Login locks for 30 seconds after 5 failed attempts |
| Database password | Kept in `appsettings.json`, which is excluded from git |
| Database access | The Docker port is bound to `127.0.0.1` only |
| SQL injection | User input goes through parameterized EF Core queries; raw SQL is used only for fixed reports |

## Getting started

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), [Docker Desktop](https://www.docker.com/products/docker-desktop/) and Git.

**1. Start PostgreSQL.** Replace `<strong-password>` with your own:

```bash
docker run -d --name sentinel-postgres --restart unless-stopped -e POSTGRES_USER=sentinel -e POSTGRES_PASSWORD=<strong-password> -e POSTGRES_DB=sentinel_asset -p 127.0.0.1:5434:5432 -v sentinel_pgdata:/var/lib/postgresql/data postgres:16
```

**2. Clone the project and create the settings file:**

```bash
git clone https://github.com/merveozberk1/sentinel-asset.git
cd sentinel-asset
cp SentinelAsset.App/appsettings.example.json SentinelAsset.App/appsettings.json
```

Open `SentinelAsset.App/appsettings.json` and put the same password after `Password=`.

**3. Run the app:**

```bash
dotnet run --project SentinelAsset.App
```

On first launch the app creates the tables, loads sample data (30 items, 8 people) and asks you to create the administrator account.

You can also set the connection with the `SENTINEL_DB` environment variable, which takes priority over the file.

## Tests

59 automated xUnit tests cover assignment rules, the maintenance lifecycle, database constraints, login security, input validation and QR generation.

```bash
dotnet test
```

The tests create a separate `sentinel_test` database and never touch your real data. If the test database name does not end in `_test`, they stop. PostgreSQL must be running and `appsettings.json` must be in place.

They also run on every push to `main` through [GitHub Actions](.github/workflows/tests.yml) against a temporary PostgreSQL instance.

## Project structure

```
SentinelAsset.App/
├── Models/        Database entities (Equipment, Assignment...)
├── Data/          AppDbContext (EF Core) and seed data
├── Migrations/    EF Core schema migrations
├── Services/      Business rules and helpers (assignments, validation, PDF/Excel, QR)
├── ViewModels/    Screen logic (MVVM)
└── Views/         Avalonia screens (.axaml)
SentinelAsset.Tests/   xUnit tests
sql/                   Table definitions and sample queries
docs/                  ER diagram
```

The database has six tables: `Users`, `Personnel`, `EquipmentCategories`, `Equipment`, `Assignments` and `MaintenanceRecords`. See the [ER diagram](docs/er-diyagram.md).

## Libraries

Avalonia UI, CommunityToolkit.Mvvm, Entity Framework Core, Npgsql, QuestPDF, ClosedXML, QRCoder.

## License

Copyright © 2026 Merve Özberk. All rights reserved. See [LICENSE](LICENSE).
