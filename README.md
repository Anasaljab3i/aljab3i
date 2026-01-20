# ExpressBooks Desktop

Two desktop applications (Accountant Suite and Client Edition) with shared core services for bookkeeping and payroll add-on.

## Structure
- src/ExpressBooks.Core — domain model (ledger, contacts, documents, permissions interfaces)
- src/ExpressBooks.Infrastructure — EF Core, database setup (SQLite for client, SQL Server LocalDB/Express for accountant), repositories
- src/ExpressBooks.Licensing — licensing SDK (activate, heartbeat, grace handling, entitlement cache)
- src/ExpressBooks.Transfer — file/package transfer SDK (sign/encrypt, package metadata, inbox/outbox helpers)
- src/ExpressBooks.Shared.UI — shared WPF components (shell frame, theming, controls)
- src/ExpressBooks.AccountantApp — WPF shell for accountants (multi-company, transfer inbox/outbox)
- src/ExpressBooks.ClientApp — WPF shell for clients (single company, export/send to accountant)
- src/ExpressBooks.LicenseService — ASP.NET Core service for issuing/validating keys and transfer tokens
- tests/* — unit/integration tests per module
- docs/* — architecture, data model, and operational notes

## Dev workflow notes
- DI + HttpClientFactory: WPF apps bootstrap via `AppHost` and inject `LicensingClientFactory`/`TransferPackageService`; windows are resolved via `App.xaml.cs` instead of StartupUri.
- Health check: license service exposes `/healthz`; both shells have a “Ping Service” button calling `LicensingClient.PingAsync` to validate connectivity.
- DB providers: design-time factory switches with `EB_DB_PROVIDER` (`sqlserver` default, `sqlite` for client). Override connection via `ConnectionStrings__Default`. Example: `EB_DB_PROVIDER=sqlite ConnectionStrings__Default="Data Source=expressbooks-client.db" dotnet ef database update`.

## Licensing (draft)
- Base activation: ProductKey + CustomerNumber, device-bound, states: trial → active → grace → expired → revoked.
- Payroll add-on: separate PayrollKey bound to same customer; disables payroll features when inactive.
- Offline: cache last-good validation; grace window (e.g., 7 days) before blocking.

## Next steps
1) Initialize solution and projects (.NET 8). Suggested commands (run in repository root):
   - dotnet new sln -n ExpressBooks
   - dotnet new classlib -n ExpressBooks.Core -o src/ExpressBooks.Core
   - dotnet new classlib -n ExpressBooks.Infrastructure -o src/ExpressBooks.Infrastructure
   - dotnet new classlib -n ExpressBooks.Licensing -o src/ExpressBooks.Licensing
   - dotnet new classlib -n ExpressBooks.Transfer -o src/ExpressBooks.Transfer
   - dotnet new wpf -n ExpressBooks.AccountantApp -o src/ExpressBooks.AccountantApp
   - dotnet new wpf -n ExpressBooks.ClientApp -o src/ExpressBooks.ClientApp
   - dotnet new classlib -n ExpressBooks.Shared.UI -o src/ExpressBooks.Shared.UI
   - dotnet new webapi -n ExpressBooks.LicenseService -o src/ExpressBooks.LicenseService
   - dotnet new xunit -n ExpressBooks.Core.Tests -o tests/ExpressBooks.Core.Tests
   - dotnet new xunit -n ExpressBooks.Infrastructure.Tests -o tests/ExpressBooks.Infrastructure.Tests
   - dotnet sln add src/**/ExpressBooks.*proj tests/**/ExpressBooks.*proj
2) Add project references: Infrastructure → Core; Licensing → Core; Transfer → Core + Licensing; WPF apps → Core + Infrastructure + Licensing + Transfer + Shared.UI; LicenseService → Licensing.
3) Add Directory.Build.props for common settings (net8.0, nullable, analyzers), with overrides for WPF (UseWPF) and web (Web SDK).
4) Define data model v1 (companies, ledger, contacts, documents, payroll) and transfer package spec (encryption/signing).
5) Implement licensing client (activate/heartbeat/grace) and stub the LicenseService endpoints (/activate, /heartbeat, /revoke, /transfer-token).
