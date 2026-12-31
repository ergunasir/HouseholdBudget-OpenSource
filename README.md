# HouseholdBudget-OpenSource

A local-first household finance tracker for installment schedules, credit-card statements and payments, household members, and shared balances. The application starts with an empty SQLite database and has English and Turkish interfaces.

## Features

- Create a household and choose its three-letter currency code.
- Add household members and record who owes whom for a shared expense.
- Generate monthly installment schedules with cent-accurate totals and record completed installments.
- Track monthly card statements, due dates, and payments against the actual statement balance.
- Record partial payments toward card statements and shared balances.
- View upcoming installments and unpaid totals on the dashboard.
- Switch between English and Turkish; the choice is saved in a browser cookie and otherwise follows the browser's `Accept-Language` header.

Household data is not translated. Dates and numbers follow the selected language culture. All monetary amounts within a household use its configured currency; the interface formats the amount using the selected culture and displays the currency code.

## Run locally

Install the .NET 10 SDK, then run from the repository root:

```powershell
dotnet run --project src\HouseholdBudget\HouseholdBudget.csproj
```

Open the local URL printed by ASP.NET Core. The SQLite file is created at `src\HouseholdBudget\App_Data\householdbudget.db`. Nothing is preloaded; create a household in the app to begin.

## Run with Docker Compose

```powershell
docker compose up --build -d
```

Open <http://127.0.0.1:8080>. Compose binds to loopback only and stores the database in the named `household-data` volume. Do not change the binding to a public interface without adding authentication, TLS, and a threat model; this app currently has no login or multi-user authorization.

## Backup and restore

For a consistent backup, stop the app before copying its SQLite file or volume:

```powershell
docker compose stop
$volume = docker volume ls --filter label=com.docker.compose.volume=household-data --format "{{.Name}}" | Select-Object -First 1
docker run --rm -v "${volume}:/data" -v "${PWD}:/backup" alpine sh -c "cp /data/householdbudget.db /backup/householdbudget.db"
docker compose start
```

To restore, stop Compose, run the same container command with `cp /backup/householdbudget.db /data/householdbudget.db`, then start Compose again. For a direct local run, stop the app and copy `src\HouseholdBudget\App_Data\householdbudget.db` to a safe location.

Backups contain financial information. Protect them like the original database, keep them out of source control and public cloud storage, and verify a restore periodically. The application does not encrypt the SQLite file.

## Architecture

The repository contains one ASP.NET Core Blazor Server application and one test project. `Domain` contains entities and installment rules, `Application` contains use cases, `Infrastructure/Persistence` owns EF Core and SQLite configuration, `Components` contains the UI, and `Resources` contains English and Turkish UI strings. This is a modular monolith, not a service-oriented system. Household ownership is represented in the data model to support a future authenticated hosted mode, but hosted deployment and authorization are not implemented.

The first local version uses EF Core `EnsureCreated` to create an empty database on first launch; it does not include schema migrations. Before evolving a database schema for release, introduce and test EF Core migrations and an explicit upgrade/backup procedure. Switching from SQLite to another database provider would require review and migration work; it is not automatic.

## Development checks

```powershell
dotnet restore HouseholdBudget.sln
dotnet build HouseholdBudget.sln --configuration Release --no-restore
dotnet test HouseholdBudget.sln --configuration Release --no-build
docker build -t household-budget .
```

Warnings are treated as errors, and StyleCop.Analyzers is included. Tests cover installment arithmetic/date anchoring, payment balances, SQLite schema creation, and resource-key/placeholder parity. CI runs the Release build and tests and builds the Docker image.

## Pull request checks

New feature branches should use `<issue-number>_<short-description>` in lowercase kebab-case, for example `123_add-card-payments`. The branch number must match an existing issue linked in the pull request with a closing reference such as `Closes #123`. GitHub Actions blocks merging when the branch name, issue link, .NET Release build/tests, or Docker image build is invalid. The pre-existing branch carrying this policy change is grandfathered; all new branches are checked. In this repository GitHub does not reject creation of a nonconforming local or remote branch; the required pull request check enforces the convention before merge. CI runs again after changes are pushed to `main`.

## Privacy and security

- This is an unauthenticated single-household local app. Keep it on a trusted device/network.
- Compose publishes only on `127.0.0.1` by default; do not expose it publicly.
- No production data, credentials, demo records, or private-project files are included.
- The public project is MIT-licensed; see [LICENSE](LICENSE).
