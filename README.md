# PAMS — Projects & Payments Management System

> نظام لإدارة المشاريع والجهات المستفيدة والمنفذة، وتسجيل سندات الصرف والقبض، وإخراج التقارير المالية. واجهة عربية بالكامل (WinForms + DevExpress) وقاعدة بيانات SQL Server.

PAMS is a Windows desktop application for organisations that fund projects: it tracks each project, its
beneficiary, the money allocated to it, and every payment voucher (سند صرف) and receipt voucher (سند قبض)
recorded against it, then summarises totals per project, executor and beneficiary for a date range.

<!-- Screenshot placeholders: drop PNGs into docs/screenshots/ and they will show up here. -->
| Login | Projects | Payment vouchers | Reports |
|---|---|---|---|
| ![Login](docs/screenshots/login.png) | ![Projects](docs/screenshots/projects.png) | ![Payment vouchers](docs/screenshots/payment-vouchers.png) | ![Reports](docs/screenshots/reports.png) |

## Features

- **Projects** — name, type (استثماري / تنفيذي), start date, allocated amount, beneficiary, who added it and when.
- **Beneficiaries & executors** (الجهات المستفيدة / المنفذة) — one screen, toggled by a checkbox.
- **Payment vouchers** (سندات الصرف) — date, amount, notes, project, executor.
- **Receipt vouchers** (سندات القبض) — date, amount, notes, project.
- **Reports** for a date range:
  - receipt totals per project
  - payment totals per project, or per executor
  - project totals per beneficiary
  - live name filter on the result
- **Users & roles** — each user has one type, which decides the screens they see:

  | Type | Role | Access |
  |---|---|---|
  | 0 | ادمن (Admin) | everything, including user accounts |
  | 1 | مسؤول المشاريع (Projects officer) | projects only |
  | 2 | مسؤول المالي (Finance officer) | payment & receipt vouchers |
  | 3 | مراقب (Observer) | read-only: add / edit / delete buttons hidden |

- **First-run setup** — on first launch the app creates the database, runs `Resources/schema.sql`,
  sets the Arabic collation (`Arabic_100_CS_AI`) and seeds an `admin` account.

## Stack

| | |
|---|---|
| Language / runtime | C# 13, .NET 9 (`net9.0-windows`) |
| UI | Windows Forms + DevExpress WinForms 25.1 (grids) |
| Database | Microsoft SQL Server (Express is fine), Windows authentication by default |
| Data access | ADO.NET (`Microsoft.Data.SqlClient`) with stored procedures, views and table functions; EF Core 9 for beneficiaries |
| Passwords | PBKDF2-HMAC-SHA256 (`Microsoft.AspNetCore.Cryptography.KeyDerivation`) |

## Project layout

```
PAMS/
├── Program.cs                 entry point: create DB if missing, then show Login
├── Login.cs / Main.cs         login form and main shell (side menu, role-based screens)
├── Add_Edit.cs                one generic add/edit dialog used by every screen
├── Models/                    one class per entity; all SQL lives here
├── UserControl/               one screen per section (Projects, Vouchers, Reports, Account…)
├── environment/
│   ├── AppConfig.cs           reads the connection string (see below)
│   ├── DB.cs                  parameterised ADO.NET helpers
│   ├── AppDbContext.cs        EF Core context
│   ├── schemaDB.cs            first-run database creation
│   └── Validation.cs          form-field validation (Arabic messages)
├── Resources/                 schema.sql + icons (copied next to the exe on build)
└── appsettings.json           default connection string
```

## Database setup

1. Install SQL Server (Express or Developer) and make sure your Windows user can create databases.
2. Put the schema script at **`PAMS/Resources/schema.sql`**, plus the icons `add.ico` and `edit.ico`.
   The script holds the tables, the views (`infoUsers`, `infoProjects`, `PaymentVouchers`, `ReceiptVouchers`),
   the stored procedures (`AddUser`, `AddProject`, `AddPayment`, …) and the report functions
   (`ReceiptVouchersTotle`, `PaymentVouchersTotle`, `ProjectTotle`). Statements may be separated by `GO`.
   > ⚠️ This folder is not in the repository yet. Until it is committed, a fresh clone cannot create the database.
3. Configure the connection (first match wins):
   1. environment variable `PAMS_CONNECTION_STRING`
   2. `appsettings.Local.json` next to the exe — git-ignored, use it for your own machine
   3. `appsettings.json` — the committed default
   4. built-in default: `Data Source=.;Initial Catalog=PAMS4;Integrated Security=True;TrustServerCertificate=True`

   ```json
   {
     "ConnectionStrings": {
       "PAMS": "Data Source=.\\SQLEXPRESS;Initial Catalog=PAMS4;Integrated Security=True;TrustServerCertificate=True"
     }
   }
   ```

   The database name is taken from `Initial Catalog`. If that database does not exist, the app creates it on startup.
4. Log in with **`admin` / `admin`** and change the password straight away.

## Build & run

Requirements: Windows, .NET 9 SDK, Visual Studio 2022 (17.12+) with the *.NET desktop development* workload.
DevExpress 25.1 needs a DevExpress licence for design-time use.

```powershell
git clone https://github.com/AliQassim2/PAMS.git
cd PAMS
dotnet build PAMS.sln
dotnet run --project PAMS
```

Or open `PAMS.sln` in Visual Studio and press F5.

## Security notes

- All SQL now passes user input as parameters, never pasted into the query text.
- Login looks the user up by name and compares the password hash in constant time.
- Passwords are PBKDF2 hashes, but every user shares one fixed salt. A per-user salt is on the roadmap.
- Roles only hide buttons in the UI. The database does not enforce them yet.

## Roadmap

See [ROADMAP.md](ROADMAP.md): proper permissions, voucher printing, backups, an installer, an audit log, and a
possible Laravel + Vue web version.
