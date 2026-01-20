using System;
using System.Collections.Generic;

namespace ExpressBooks.Core;

/// <summary>
/// Core domain aggregate roots and entities used by Infrastructure and Transfer.
/// This is intentionally lean and can be expanded as the data model solidifies.
/// </summary>
public class Company
{
	public Guid Id { get; set; } = Guid.NewGuid();
	public string Name { get; set; } = string.Empty;
	public string Currency { get; set; } = "USD";
	public bool PayrollEnabled { get; set; }
	public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;

	public List<Contact> Contacts { get; set; } = new();
	public List<Account> Accounts { get; set; } = new();
	public List<JournalEntry> JournalEntries { get; set; } = new();
	public List<TaxRate> TaxRates { get; set; } = new();
	public List<Attachment> Attachments { get; set; } = new();
}

public class Contact
{
	public Guid Id { get; set; } = Guid.NewGuid();
	public Guid CompanyId { get; set; }
	public string Name { get; set; } = string.Empty;
	public string Email { get; set; } = string.Empty;
	public ContactType Type { get; set; } = ContactType.Customer;
}

public enum ContactType
{
	Customer,
	Vendor
}

public class Account
{
	public Guid Id { get; set; } = Guid.NewGuid();
	public Guid CompanyId { get; set; }
	public string Code { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public AccountType Type { get; set; }
	public bool IsActive { get; set; } = true;
}

public enum AccountType
{
	Asset,
	Liability,
	Equity,
	Revenue,
	Expense
}

public class JournalEntry
{
	public Guid Id { get; set; } = Guid.NewGuid();
	public Guid CompanyId { get; set; }
	public DateTime PostingDate { get; set; } = DateTime.UtcNow.Date;
	public string Reference { get; set; } = string.Empty;
	public string Memo { get; set; } = string.Empty;
	public List<JournalLine> Lines { get; set; } = new();
}

public class JournalLine
{
	public Guid Id { get; set; } = Guid.NewGuid();
	public Guid JournalEntryId { get; set; }
	public Guid AccountId { get; set; }
	public decimal Debit { get; set; }
	public decimal Credit { get; set; }
	public string Memo { get; set; } = string.Empty;
}

public class TaxRate
{
	public Guid Id { get; set; } = Guid.NewGuid();
	public Guid CompanyId { get; set; }
	public string Name { get; set; } = string.Empty;
	public decimal Rate { get; set; }
	public bool IsCompound { get; set; }
}

public class Attachment
{
	public Guid Id { get; set; } = Guid.NewGuid();
	public Guid CompanyId { get; set; }
	public string FileName { get; set; } = string.Empty;
	public string Hash { get; set; } = string.Empty;
	public long SizeBytes { get; set; }
	public string? ContentType { get; set; }
}

public class DocumentLink
{
	public Guid Id { get; set; } = Guid.NewGuid();
	public Guid AttachmentId { get; set; }
	public Attachment? Attachment { get; set; }
	public Guid EntityId { get; set; }
	public string EntityType { get; set; } = string.Empty;
}
