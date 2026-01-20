# ExpressBooks Desktop – Architecture Draft

## High-level components
- Accountant Suite (WPF): multi-company, transfer inbox/outbox, review mode, reporting.
- Client Edition (WPF): single company per subscription, export/import company packages, send to accountant.
- Core Domain: ledger, contacts, items, documents, taxes, permissions interfaces.
- Infrastructure: EF Core with provider split (SQLite for client; SQL Server LocalDB/Express for accountant); migrations per provider.
- Licensing SDK: activation, heartbeat, grace/expiry, payroll add-on entitlement, device binding.
- Transfer SDK: package format (signed + encrypted), metadata (company id, version, hash), inbox/outbox helpers.
- License Service (ASP.NET Core): issues/validates keys, manages subscriptions, provides transfer tokens.

## Data considerations
- Company-scoped data: chart of accounts, journals, contacts, items, tax tables, documents, attachments, payroll records.
- Multi-company: Accountant app hosts multiple company databases; shared catalog for tenants; per-company DB files for isolation.
- Encryption: at-rest encryption of company files; transfer packages encrypted + signed; integrity hash stored.

## Licensing flows
- Activate: ProductKey + CustomerNumber; returns entitlement (edition, seat/device cap, expiry, payroll entitlement if present).
- Heartbeat: periodic; caches last-good; offline grace window before lockout.
- Payroll add-on: separate key validated against same customer; toggles payroll features.

## Transfer flows
- Export: Client packages company snapshot → sign + encrypt → upload to transfer inbox (cloud/share) with metadata.
- Import: Accountant validates signature/hash → decrypt → load into staging DB → accept into tenant.
- Return: Accountant exports reviewed package back to client similarly.

## Next work items
- Confirm licensing rules (activation limits, grace days, trial length).
- Define data schema v1 and migrations.
- Specify transfer package format (encryption/signing, metadata JSON, compression).
- Set up solution/projects and shared build props.
- Implement licensing client and License Service stubs.

## Licensing parameters (draft defaults)
- Activation: ProductKey + CustomerNumber, device-bound. Client Edition: up to 2 devices per subscription; Accountant Suite: up to 10 devices per firm license. Override per SKU in the license service.
- Trial: 14 days (base), optional 30-day promo SKU. Conversion requires activation.
- Heartbeat: every 24h; cache last-good; grace window 7 days offline; lock after grace until successful heartbeat.
- Payroll add-on: separate PayrollKey; must match CustomerNumber; expires independently; disables payroll UI/services when invalid.
- States: trial → active → grace → expired → revoked. Revocation honored on next heartbeat or activation attempt.
- Telemetry: only opt-in; audit license events (activations, heartbeats, revocations) server-side.

## Data model v1 (entity sketch)
- Tenant/Company: Company, CompanySettings, FiscalPeriod, Currency, TaxProfile.
- Users/Roles: User, Role, RoleAssignment, PermissionGrant (feature + scope), AuditLog.
- Ledger: Account, JournalEntry, JournalLine, LedgerPeriodBalance.
- Contacts/Items: Contact (customer/vendor), Item (service/inventory), PriceList, TaxRate.
- Sales AR: Invoice, InvoiceLine, Payment, CreditMemo, Receipt, AgingSnapshot.
- Purchases AP: Bill, BillLine, VendorCredit, BillPayment.
- Banking: BankAccount, BankTransaction, ReconcileSession, ImportMapping.
- Inventory (optional later): InventoryLocation, StockMovement, CostLayer.
- Attachments: Attachment (blob pointer), DocumentLink (entity + attachment relation).
- Transfer: TransferPackage, TransferLog, IntegrityHash.
- Licensing/Entitlement (cached client-side): LicenseCache, EntitlementState.
- Payroll (add-on): Employee, PaySchedule, PayRun, PayRunLine, TaxTable, Deduction, Benefit, EarningType.

## Transfer package format (v0 draft)
- Container: zip archive with segments: metadata.json, payload.db (SQLite snapshot), attachments/ (files), signatures/.
- Metadata fields: packageId (GUID), companyId, companyName, version, schemaVersion, createdUtc, sourceApp (edition/build), hash (SHA-256 of payload + attachments), sender, recipient, notes, flags (payrollIncluded: bool).
- Security: encrypt payload.db + attachments with AES-256-GCM using a per-package symmetric key; encrypt symmetric key for recipient using their public key; sign metadata + hash with sender private key (ECDSA P-256 or RSA-2048); include signature in signatures/.
- Integrity: store hash of payload.db and each attachment; validate before import. Reject on signature failure or schema mismatch.
- Backward compatibility: schemaVersion controls import; provide migration path for older client packages.
