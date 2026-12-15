# PAMS Roadmap

PAMS is a showcase desktop project. This file tracks what has been improved and what could reasonably come next.

## Done

### Repository
- [x] `Resources/schema.sql` committed (tables, views, procedures, report functions, triggers), so a fresh clone works
- [x] `docker-compose.yml` for SQL Server 2022, with `.env.example`
- [x] Configurable connection string (env var / `appsettings.Local.json` / `appsettings.json`)
- [x] Unused packages removed; moved to .NET 10 LTS
- [x] xUnit test project (unit + database integration tests) and a GitHub Actions build
- [x] README with setup, layout and design notes

### Security & correctness
- [x] Every query parameterised; login SQL-injection bypass closed
- [x] PBKDF2 with a random salt per user and 100k iterations; old hashes upgraded at login
- [x] Forced password change for the default `admin/admin`
- [x] Login lockout after 5 wrong passwords (1 minute)
- [x] `UserRole` enum instead of magic strings; unknown roles fall back to read-only
- [x] Amounts and dates sent as `decimal` / `DateTime`, independent of the PC's regional settings
- [x] Voucher amounts must be > 0 (UI + CHECK constraint); warning when a payment exceeds the project allocation

### Features
- [x] Voucher printing (A5, RTL, amount in Arabic words, signature boxes, print preview)
- [x] Audit log via triggers, append-only, with a filtered viewer for admins
- [x] One-click database backup
- [x] Dashboard with totals and per-project balances

## Next (if the project continues)

- [ ] Roles enforced in the database too (stored procedures check the session user's role), not only in the UI
- [ ] Editable roles → permissions tables instead of four fixed roles
- [ ] Soft delete for vouchers (a financial record should not disappear)
- [ ] Export grids and reports to Excel / PDF
- [ ] Restore from backup, and a scheduled daily backup
- [ ] Versioned migrations (numbered scripts + `SchemaVersion` table) instead of one first-run script
- [ ] Organisation name and logo in settings, so printed vouchers use them
- [ ] Replace the generic `Add_Edit` form with one small form per entity (clearer code and validation)

## Out of scope

This is a demo project, not a production product, so these are intentionally not planned:
an installer, auto-update, multi-tenant/SaaS, and a web version.
