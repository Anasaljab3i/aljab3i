
# ExpressBooks Copilot Instructions

## Solution Overview
- **Architecture:**
	- Two WPF desktop shells: AccountantApp and ClientApp ([src/ExpressBooks.AccountantApp](src/ExpressBooks.AccountantApp), [src/ExpressBooks.ClientApp](src/ExpressBooks.ClientApp)).
	- Shared libraries: Core (domain), Infrastructure (EF Core, persistence), Licensing (SDK), Transfer (snapshot/crypto), Shared.UI (common UI/viewmodels).
	- Minimal ASP.NET Core license service ([src/ExpressBooks.LicenseService](src/ExpressBooks.LicenseService)).
	- All projects target .NET 8; WPF apps use `net8.0-windows` and `<UseWPF>true>`.
	- Common build props in [Directory.Build.props](Directory.Build.props): nullable enabled, implicit usings, `LangVersion latest`.

## Data & Domain
- **Core aggregates:** Company, Contact, Account, JournalEntry/Line, TaxRate, Identity ([src/ExpressBooks.Core](src/ExpressBooks.Core)).
- **EF Core mappings:** [ExpressBooksDbContext.cs](src/ExpressBooks.Infrastructure/ExpressBooksDbContext.cs) defines required lengths, cascades, and `LicenseCache` for entitlement state.
- **Transfer SDK:** [TransferPackageService.cs](src/ExpressBooks.Transfer/TransferPackageService.cs) creates encrypted company snapshots (AES-GCM, RSA wrapping, signature, attachments zipped, hashes in [TransferMetadata.cs](src/ExpressBooks.Transfer/TransferMetadata.cs)).
- **Licensing SDK:** [LicensingClient.cs](src/ExpressBooks.Licensing/LicensingClient.cs) caches last-known entitlement; DTOs/enums in [LicenseDtos.cs](src/ExpressBooks.Licensing/LicenseDtos.cs) (note: enums duplicated, reconcile before expanding).

## License Service Flows
- **Endpoints:** `/activate`, `/heartbeat`, `/revoke`, `/transfer-token` (see [Program.cs](src/ExpressBooks.LicenseService/Program.cs)). Swagger enabled in Development.
- **Persistence:** [LicenseRepository.cs](src/ExpressBooks.LicenseService/LicenseRepository.cs) stores licenses/device rosters in `licenses.json` (coarse locking, file compatibility for multi-instance).
- **Business rules:** [LicenseStore.cs](src/ExpressBooks.LicenseService/LicenseStore.cs): plan codes, device caps (2 client/10 firm), subscription/trial/grace windows, payroll add-on logic, transfer token TTL, heartbeat state recompute.

## Build, Run, Test
- **Build:** `dotnet build ExpressBooks.slnx` (Windows required for WPF targets).
- **Run License Service:** `dotnet run --project src/ExpressBooks.LicenseService` (outputs `licenses.json`, Swagger at `/swagger`).
- **Test:** `dotnet test ExpressBooks.slnx` (key coverage in [tests/ExpressBooks.Infrastructure.Tests](tests/ExpressBooks.Infrastructure.Tests)).

## Project Conventions
- Use C# records for DTOs and API responses.
- Business logic in service classes (e.g., `LicenseStore`), persistence in repositories.
- Desktop shells depend only on shared libraries.
- Transfer: preserve AES-GCM + RSA wrapping, hash verification, version metadata via `TransferPackageMetadata`.
- Licensing: update both server ([LicenseStore.cs](src/ExpressBooks.LicenseService/LicenseStore.cs)) and client ([LicensingClient.cs](src/ExpressBooks.Licensing/LicensingClient.cs), [LicenseDtos.cs](src/ExpressBooks.Licensing/LicenseDtos.cs)) together; maintain JSON compatibility for `licenses.json`.

## Integration & Patterns
- **Minimal API:** License service uses minimal API endpoints, DTOs as records.
- **Crypto:** Transfer uses basic AES-GCM/RSA; no key rotation/revocation (draft, not production-hardened).
- **Known Gaps:**
	- Duplicate enums in [LicenseDtos.cs](src/ExpressBooks.Licensing/LicenseDtos.cs).
	- Transfer crypto is basic; harden for production.

## Onboarding Pattern (Shared)
- **Dialog:** Both AccountantApp and ClientApp use the shared onboarding dialog ([OnboardingDialog.xaml/.cs](src/ExpressBooks.Shared.UI/OnboardingDialog.xaml), [OnboardingDialog.xaml.cs](src/ExpressBooks.Shared.UI/OnboardingDialog.xaml.cs)).
- **CompanyInfo:** Onboarding fields (Name, OwnerName, BusinessType) are stored in [CompanyInfo.cs](src/ExpressBooks.Shared.UI/CompanyInfo.cs) and updated after onboarding.
- **Usage:**
	- After company creation or activation, show onboarding dialog and update the selected company’s details.
	- Example (AccountantApp):
		```csharp
		var onboarding = new ExpressBooks.Shared.UI.OnboardingDialog();
		if (onboarding.ShowDialog() == true && CompaniesVM.SelectedCompany != null)
		{
				CompaniesVM.SelectedCompany.Name = onboarding.CompanyName;
				CompaniesVM.SelectedCompany.OwnerName = onboarding.OwnerName;
				CompaniesVM.SelectedCompany.BusinessType = onboarding.BusinessType;
		}
		```
- **Maintain:** Always use the shared dialog and CompanyInfo for onboarding in both shells to ensure consistency.

## Python Integration
- **Interop:** Use Python.NET (`Python.Runtime.dll`) to call Python scripts from C# for analytics, automation, or ML tasks.
- **Sample usage:** See [PythonRunner.cs](src/ExpressBooks.AccountantApp/PythonInterop/PythonRunner.cs) for a utility class to run Python scripts:
	```csharp
	var output = PythonRunner.RunScript("my_script.py", "arg1", "arg2");
	```
- **Setup:** Ensure Python is installed and available on the system. Add Python.Runtime NuGet package to your project.
- **Pattern:** Use C# for UI/business logic, Python for data/ML, and connect via PythonRunner or similar interop classes.
- **Documentation:** Document integration points and script usage in code comments and copilot-instructions for future maintainers.

## Quick References
- **Key files:**
	- [README.md](README.md), [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)
	- [ExpressBooksDbContext.cs](src/ExpressBooks.Infrastructure/ExpressBooksDbContext.cs)
	- [TransferPackageService.cs](src/ExpressBooks.Transfer/TransferPackageService.cs)
	- [LicensingClient.cs](src/ExpressBooks.Licensing/LicensingClient.cs)
	- [LicenseStore.cs](src/ExpressBooks.LicenseService/LicenseStore.cs)

---
**Feedback:** If any section is unclear or missing, please specify which area (architecture, workflow, conventions, integration) needs more detail or examples.

## Project Vision & Deep Reference Guidance

- **ExpressBooks is designed as a modern alternative to QuickBooks Desktop ProAdvisor Bundle:**
	- The AccountantApp is for accounting professionals to manage multiple companies (customers), including payroll, similar to QuickBooks Desktop ProAdvisor workflows.
	- The ClientApp is for businesses to manage their own company books, requiring subscription and license activation.

- **Always research and reference QuickBooks Desktop ProAdvisor workflows and UI:**
	- Deeply study how QuickBooks Desktop handles first run, onboarding, company creation, opening/switching companies, payroll, and accountant vs business user flows.
	- Match ExpressBooks workflows and UI to the look and feel of QuickBooks Desktop, but ensure enough differences so the apps do not appear as direct copies of Intuit products.
	- Document and implement onboarding, company management, and licensing flows to reflect best practices from QuickBooks Desktop, adapted for ExpressBooks.

- **Key requirements:**
	- First run experience: onboarding dialog, company creation, activation, and licensing must be seamless and familiar to users of QuickBooks Desktop.
	- Company management: support for multiple companies, switching, and payroll in AccountantApp; single company focus in ClientApp.
	- Subscription/licensing: enforce license checks and subscription flows in ClientApp, with entitlement caching and device limits.
	- UI/UX: Reference QuickBooks Desktop for navigation, dialogs, and workflows, but avoid direct copying—ExpressBooks should feel inspired, not cloned.

---
**Always do a deep search and analysis of QuickBooks Desktop ProAdvisor Bundle and related products before implementing new features, workflows, or UI.**

---

## Visual & Workflow Reference Policy

- Use the attached QuickBooks Desktop images and your local install (C:\Program Files\Intuit) as primary UI/UX and workflow references.
- Reference C:\Users\anas_\Downloads\QBD Images for additional visual guidance.
- For every new screen, dialog, or workflow, review these resources to ensure ExpressBooks is familiar to QuickBooks Desktop users, but with unique branding and legal differentiation.
- Always update this copilot-instructions.md file with any new workflow, UI, or architectural changes as the project evolves.

## ExpressBooks Workflow Plan (QuickBooks Desktop-Inspired)

### Phase 1: Research & Visual Reference
- Regularly review QuickBooks Desktop and QBD Images for inspiration.
- Capture key screens: dashboard, navigation sidebar, company creation, transaction flows, dialogs.

### Phase 2: Core Shell & Navigation
- Build a WPF shell with a left navigation sidebar (like QuickBooks Desktop).
- Implement a top bar for company context, notifications, and quick actions.
- Use a dashboard as the main landing page, with summary widgets (accounts, balances, reminders).

### Phase 3: Onboarding & Company Management
- Create a first-run onboarding wizard (dialog-based, multi-step, similar to QuickBooks).
- Support company creation, opening, and switching (with a recent companies list).
- Store company info and settings in a central location.

### Phase 4: Main Modules (MVP)
- Chart of Accounts: Visual flow of accounts, clickable icons, and account details.
- Customers/Vendors: List, add, edit, and view customer/vendor records.
- Transactions: Journal entries, deposits, payments, and transfers, using dialog popups.
- Payroll (AccountantApp): Employee management, payroll runs, and tax forms.

### Phase 5: Licensing & Subscription
- Integrate license activation and subscription checks (ClientApp).
- Show clear dialogs for expired, trial, or invalid licenses.

### Phase 6: Advanced Features
- Reporting: Financial reports, export options, and print previews.
- Banking: Bank account linking, reconciliation, and statement import.
- User Management: (AccountantApp) Add/remove users, assign roles.

### Phase 7: UI/UX Polish
- Match the color palette, iconography, and spacing to QuickBooks Desktop, but use your own branding.
- Ensure all dialogs, flows, and navigation are familiar to QuickBooks users, but not direct copies.

### Phase 8: Testing & Feedback
- Test all flows against QuickBooks Desktop for usability and completeness.
- Gather feedback from accountants and business users.

---

## Module Breakdown Example: Chart of Accounts

- **UI:**
	- Main panel with account type swimlanes (Assets, Liabilities, Equity, Income, Expenses).
	- Each account is a clickable icon with a context menu (edit, delete, view transactions).
	- Add/Edit Account dialog matches QuickBooks Desktop’s style, but with unique color and branding.
- **Workflow:**
	- User can add, edit, or delete accounts from the main panel.
	- Clicking an account shows transaction history and balances.
	- Drag-and-drop to reorder or reclassify accounts (optional advanced feature).
- **Reference:**
	- Use QBD Images and QuickBooks Desktop for layout inspiration, but do not copy icons or exact color codes.
- **Persistence:**
	- Accounts are stored in the Core domain and persisted via EF Core.
- **Testing:**
	- Validate all account operations and UI flows against QuickBooks Desktop for usability.

---
**Always keep this file up to date with new modules, workflows, and UI/UX changes.**