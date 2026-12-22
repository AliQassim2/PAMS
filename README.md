# PAMS — Projects & Payments Management System

> نظام لإدارة المشاريع والجهات المستفيدة والمنفذة، وتسجيل سندات الصرف والقبض وطباعتها، مع تقارير مالية ولوحة معلومات وسجل تدقيق. واجهة عربية بالكامل (WinForms بتصميم عصري، بدون مكتبات مدفوعة) وقاعدة بيانات SQL Server.

PAMS is a Windows desktop application for an organisation that funds projects. It tracks each project, its
beneficiary and the money allocated to it, plus every payment voucher (سند صرف) and receipt voucher (سند قبض)
recorded against it. It prints vouchers, shows a dashboard of balances, and keeps an audit trail of every change.

<!-- Screenshot placeholders: drop PNGs into docs/screenshots/ and they will show up here. -->
| Login | Dashboard | Payment vouchers | Printed voucher |
|---|---|---|---|
| ![Login](docs/screenshots/login.png) | ![Dashboard](docs/screenshots/dashboard.png) | ![Payment vouchers](docs/screenshots/payment-vouchers.png) | ![Voucher](docs/screenshots/voucher.png) |

## Features

| Area | What it does |
|---|---|
| **Projects** | Name, type (استثماري / تنفيذي), start date, allocated amount, beneficiary, who added it and when |
| **Beneficiaries & executors** | الجهات المستفيدة / المنفذة, on one screen |
| **Payment vouchers** | Date, amount, notes, project, executor. Warns before a payment takes a project past its allocated amount |
| **Receipt vouchers** | Date, amount, notes, project |
| **Voucher printing** | A5 right-to-left voucher with serial number, amount in figures **and in Arabic words (تفقيط)**, and signature boxes, shown in a print preview |
| **Reports** | For a date range: receipts per project, payments per project or per executor, allocations per beneficiary |
| **Dashboard** | Totals for allocated, paid, received and remaining, plus a per-project balance grid with over-budget projects highlighted |
| **Audit log** | Database triggers record every insert, update and delete: who, when, and old and new values as JSON. The log is append-only |
| **Backup** | One-click full backup (`BACKUP DATABASE … WITH CHECKSUM`) |
| **Users & roles** | Each role sees only its screens; see the table below |

| Role | Screens |
|---|---|
| ادمن (Admin) | everything, including users, audit log and backup |
| مسؤول المشاريع (Projects officer) | projects |
| مسؤول المالي (Finance officer) | payment & receipt vouchers |
| مراقب (Observer) | read-only: add, edit and delete are hidden |

## Stack

| | |
|---|---|
| Language / runtime | C#, .NET 10 (`net10.0-windows`) |
| UI | Windows Forms only, no paid libraries: a shared `Theme` (teal accent, Segoe UI, rounded buttons) and `PamsGrid`, a styled `DataGridView` with search |
| Database | SQL Server 2022 (local install or Docker), with views, stored procedures, table functions and triggers |
| Data access | ADO.NET (`Microsoft.Data.SqlClient`), fully parameterised; EF Core for beneficiaries |
| Security | PBKDF2-SHA256 with 100k iterations and a per-user salt; login lockout; forced change of the default password |
| Tests | xUnit: unit tests plus database and UI tests against a throwaway DB |
| CI | GitHub Actions: build + tests on `windows-latest` |

## Project layout

```
PAMS/
├── Program.cs                  entry point: create the DB if missing, then show Login
├── Login.cs / Main.cs          login and the main shell (side menu, role-based screens)
├── Add_Edit.cs                 one add/edit dialog shared by every screen
├── ChangePasswordForm.cs       forced password change (built in code)
├── DashboardForm.cs            balances dashboard (built in code)
├── AuditLogForm.cs             audit log viewer (built in code)
├── Models/                     one class per entity; all SQL lives here
├── UserControl/                one screen per section (projects, vouchers, reports, accounts…)
├── environment/
│   ├── AppConfig.cs            connection string (env var / appsettings)
│   ├── DB.cs                   parameterised ADO.NET helpers + audit session context
│   ├── AppDbContext.cs         EF Core context
│   ├── schemaDB.cs             first-run database creation
│   ├── PasswordHasher.cs       salted PBKDF2 (+ upgrade of old hashes)
│   ├── LoginThrottle.cs        lockout after repeated wrong passwords
│   ├── Tafqeet.cs              numbers → Arabic words
│   ├── VoucherPrinter.cs       voucher print layout
│   ├── BackupService.cs        BACKUP DATABASE
│   ├── SqlValues.cs            text → typed SQL values
│   └── Validation.cs           form validation (Arabic messages)
├── Resources/schema.sql        tables, views, procedures, report functions, audit triggers
└── appsettings.json            default connection string
PAMS.Tests/                     xUnit tests
docker-compose.yml              SQL Server 2022 for development
```

## Getting started

### 1. Database

**Option A: Docker (recommended for trying it out)**

```powershell
Copy-Item .env.example .env      # then set a strong MSSQL_SA_PASSWORD in .env
docker compose up -d             # SQL Server 2022 on localhost:14333
$env:PAMS_CONNECTION_STRING = "Server=localhost,14333;Database=PAMS4;User ID=sa;Password=<your password>;TrustServerCertificate=True"
```

**Option B: local SQL Server** (Express or Developer, Windows authentication). The committed
`appsettings.json` already points at `Data Source=.;Initial Catalog=PAMS4;Integrated Security=True`.

The connection string is read from the first of these that is set:
1. environment variable `PAMS_CONNECTION_STRING`
2. `appsettings.Local.json` next to the exe (git-ignored, for your machine)
3. `appsettings.json`

On first start the app creates the database from `Resources/schema.sql` and seeds the user **`admin` / `admin`**.
The first login asks you to choose a new password.

### 2. Build & run

Requirements: Windows and the .NET 10 SDK. For the WinForms designer use Visual Studio 2026 (the first version with .NET 10 support).

```powershell
dotnet build PAMS.sln
dotnet run --project PAMS
```

### 3. Tests

```powershell
dotnet test                       # unit tests; database tests are skipped
```

Run the database tests against the Docker SQL Server. They create a temporary database and drop it afterwards:

```powershell
$env:PAMS_TEST_CONNECTION = "Server=localhost,14333;User ID=sa;Password=<your password>;TrustServerCertificate=True"
dotnet test
```

With the database available, `UiTests` also opens the real windows off-screen: it picks rows, edits, prints and searches.
Set `PAMS_UI_SHOTS` to a folder to save a picture of each screen.

## Design notes

- **No SQL injection.** All user input goes to SQL as typed parameters (`DB.Execute(sql, ("@id", id))`),
  and the login looks users up by name only, then verifies the hash in C#.
- **Passwords:** `pbkdf2$<iterations>$<salt>$<hash>`. Hashes from the first version (one shared salt)
  still work and are upgraded the next time that user logs in.
- **Audit trail in the database.** The app writes the logged-in user's id into `SESSION_CONTEXT`, and triggers
  read it. Changes are recorded even if they come from another tool, and the log refuses updates and deletes.
- **Money:** amounts are `DECIMAL(18,2)`. The database rejects zero or negative vouchers (CHECK constraints),
  and the UI checks first with a friendly message.

See [ROADMAP.md](ROADMAP.md) for what is done and what could come next.
