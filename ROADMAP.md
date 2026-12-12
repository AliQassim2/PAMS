# PAMS Roadmap

The goal is to turn PAMS from a working student-grade desktop app into a product an organisation can rely on
for its money records. Items are ordered by priority inside each phase.

## Phase 0 — Make the repository complete (do first)

- [ ] **Commit `PAMS/Resources/`** (`schema.sql`, `add.ico`, `edit.ico`). Right now a fresh clone cannot
      create the database: the tables, views, stored procedures and report functions exist only on the
      author's machine.
- [ ] Replace the run-once `schema.sql` with **versioned migrations**: either EF Core migrations, since EF Core is
      already referenced, or numbered SQL scripts plus a `SchemaVersion` table. Upgrading a customer's database
      then becomes safe.
- [ ] Remove unused packages (`Microsoft.CodeAnalysis.*`, `Microsoft.SqlServer.Server`) and fix the NU1608 warnings.
- [ ] Add a CI build: a GitHub Actions `windows-latest` runner with `dotnet build`.

## Phase 1 — Security and correctness

- [ ] **Per-user password salt.** Store `pbkdf2$<iterations>$<salt>$<hash>` (or ASP.NET Core
      `PasswordHasher<T>`) with 100k+ iterations. Accept the old fixed-salt hash once at login, then re-hash.
      Check first that the `Password` column is wide enough (≥ 100 chars).
- [ ] **Force a password change** on first login for the seeded `admin/admin` account.
- [ ] Login hardening: lock the account or add a delay after N failed attempts.
- [ ] **Enforce roles in the database, not only in the UI.** Use a `CurrentUser` session context
      (`sp_set_session_context`) checked by the stored procedures, or route every write through a service layer that
      checks the role.
- [ ] Money as `decimal` end to end: today amounts and dates travel as strings and depend on the PC's culture.
- [ ] Reject zero or negative voucher amounts. Optionally warn when payments exceed a project's allocated amount.
- [ ] Use one data-access style: EF Core for everything, or Dapper + stored procedures. Today it is mixed.

## Phase 2 — Features users will ask for

### Roles & permissions
- [ ] Replace the 4 hard-coded user types with **roles → permissions** tables (e.g. `projects.view`,
      `vouchers.create`, `reports.export`, `users.manage`), editable by the admin.
- [ ] Optional per-project access: a user sees only the projects assigned to them.

### Voucher printing
- [ ] Printable **payment and receipt vouchers** (A5/A4, Arabic RTL): organisation logo, serial voucher number,
      amount in figures **and in words (تفقيط)**, signature boxes (المحاسب، المدير، المستلم).
- [ ] Use DevExpress XtraReports (already licensed with the grids), and export to PDF.
- [ ] Report export to Excel/PDF from every grid.

### Audit log
- [ ] `AuditLog` table: who, when, action (insert/update/delete), table, record id, old and new values (JSON).
- [ ] Write it from triggers or from the data layer. Make it **append-only**: no UI to edit or delete entries.
- [ ] Prefer soft-delete over hard delete for vouchers. A financial record should never disappear.
- [ ] Audit screen for admins with filters by user, date and table.

### Backups
- [ ] "Backup now" button: `BACKUP DATABASE … TO DISK` into a folder the user chooses, with a timestamped name.
- [ ] Scheduled automatic backup (daily) plus a retention setting. "Restore from backup" with a confirmation step.
- [ ] Warn on startup if the last backup is older than N days.

### Installer & deployment
- [ ] Self-contained `dotnet publish`, so the target PC needs no .NET runtime.
- [ ] Installer (WiX Toolset v5 or Inno Setup): installs the app, optionally SQL Server Express (LocalDB for single-PC
      use), creates a Start-menu shortcut, and writes `appsettings.Local.json`.
- [ ] First-run wizard: pick the server, test the connection, create the DB and the admin password.
- [ ] Auto-update check (GitHub Releases or Velopack).

### Quality-of-life
- [ ] Dashboard: totals allocated, paid and received, and the remaining balance per project.
- [ ] Attachments on vouchers (scanned receipts).
- [ ] Multi-currency (IQD / USD) with an exchange rate per voucher.
- [ ] Unit tests for validation, hashing and report queries (xUnit + a test SQL database).

## Phase 3 — Web / SaaS version (Laravel + Vue)

A web version fits the author's core stack and removes the "install SQL Server on every PC" problem.
**Ijtihad** already has finance and voucher logic in Laravel + Vue that can be reused.

**Suggested shape**
- **Backend:** Laravel 11 REST API (Sanctum auth). Models: `Organisation`, `User`, `Role`/`Permission`
  (spatie/laravel-permission), `Beneficiary`, `Executor`, `Project`, `PaymentVoucher`, `ReceiptVoucher`, `AuditLog`
  (spatie/laravel-activitylog).
- **Frontend:** Vue 3 + Vite + Pinia, RTL-first UI (e.g. PrimeVue or Vuetify with RTL), the same screens as the desktop app.
- **Multi-tenant SaaS:** an `organisation_id` on every table (single DB, global scope) to start. Move to a DB per tenant
  only if customers demand it.
- **Printing:** voucher PDFs via a Blade view rendered with Browsershot or mPDF. mPDF handles Arabic shaping well.
- **Backups:** spatie/laravel-backup to S3-compatible storage.
- **Billing (SaaS):** Laravel Cashier, or a manual invoice plan for local customers.

**Migration path**
1. Freeze the desktop schema (Phase 0 migrations), then write Laravel migrations that mirror it.
2. Build an import command (`php artisan pams:import`) that reads an existing SQL Server PAMS database, so current
   desktop users can move over with their history.
3. Run both side by side. The desktop app stays the offline/single-PC edition, and the web app becomes the
   multi-user, multi-branch edition.

**Decision to make:** keep investing in the desktop app (Phases 1–2), or do Phase 0–1 only and put new feature work
into the web version. If the target customers have several users or branches, the web version is the better bet.
