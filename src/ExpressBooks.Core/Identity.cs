using System;
using System.Collections.Generic;

namespace ExpressBooks.Core;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public class Role
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    public string Name { get; set; } = string.Empty;
    public ICollection<RoleAssignment> Assignments { get; set; } = new List<RoleAssignment>();
    public ICollection<PermissionGrant> Grants { get; set; } = new List<PermissionGrant>();
}

public class RoleAssignment
{
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public Guid RoleId { get; set; }
    public Role? Role { get; set; }
}

public class PermissionGrant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RoleId { get; set; }
    public Role? Role { get; set; }
    public string Permission { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
}

public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    public Guid? UserId { get; set; }
    public User? User { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
}

public class CompanySettings
{
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    public string Currency { get; set; } = "USD";
    public int FiscalYearStartMonth { get; set; } = 1;
    public string TaxProfile { get; set; } = string.Empty;
}

public class LicenseCache
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string LicenseId { get; set; } = string.Empty;
    public DateTimeOffset ExpiryUtc { get; set; }
    public string State { get; set; } = string.Empty;
    public bool PayrollEnabled { get; set; }
    public DateTimeOffset LastValidatedUtc { get; set; }
}
