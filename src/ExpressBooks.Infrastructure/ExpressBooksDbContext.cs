using ExpressBooks.Core;
using Microsoft.EntityFrameworkCore;

namespace ExpressBooks.Infrastructure;

public class ExpressBooksDbContext : DbContext
{
    public ExpressBooksDbContext(DbContextOptions<ExpressBooksDbContext> options) : base(options)
    {
    }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<CompanySettings> CompanySettings => Set<CompanySettings>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalLine> JournalLines => Set<JournalLine>();
    public DbSet<TaxRate> TaxRates => Set<TaxRate>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<RoleAssignment> RoleAssignments => Set<RoleAssignment>();
    public DbSet<PermissionGrant> PermissionGrants => Set<PermissionGrant>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<LicenseCache> LicenseCaches => Set<LicenseCache>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<DocumentLink> DocumentLinks => Set<DocumentLink>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Company>(b =>
        {
            b.HasKey(c => c.Id);
            b.Property(c => c.Name).IsRequired().HasMaxLength(200);
            b.Property(c => c.Currency).HasMaxLength(16);
        });

        modelBuilder.Entity<CompanySettings>(b =>
        {
            b.HasKey(x => x.CompanyId);
            b.Property(x => x.Currency).HasMaxLength(16);
            b.HasOne(x => x.Company)
                .WithOne()
                .HasForeignKey<CompanySettings>(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Contact>(b =>
        {
            b.HasKey(c => c.Id);
            b.Property(c => c.Name).IsRequired().HasMaxLength(200);
            b.Property(c => c.Email).HasMaxLength(320);
        });

        modelBuilder.Entity<Account>(b =>
        {
            b.HasKey(a => a.Id);
            b.Property(a => a.Code).HasMaxLength(50);
            b.Property(a => a.Name).IsRequired().HasMaxLength(200);
        });

        modelBuilder.Entity<JournalEntry>(b =>
        {
            b.HasKey(j => j.Id);
            b.Property(j => j.Reference).HasMaxLength(64);
        });

        modelBuilder.Entity<JournalLine>(b =>
        {
            b.HasKey(l => l.Id);
            b.Property(l => l.Memo).HasMaxLength(512);
            b.Property(l => l.Debit).HasColumnType("decimal(18,4)");
            b.Property(l => l.Credit).HasColumnType("decimal(18,4)");
            b.HasOne<JournalEntry>()
                .WithMany(j => j.Lines)
                .HasForeignKey(l => l.JournalEntryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TaxRate>(b =>
        {
            b.HasKey(t => t.Id);
            b.Property(t => t.Name).HasMaxLength(200);
            b.Property(t => t.Rate).HasColumnType("decimal(18,4)");
        });

        modelBuilder.Entity<User>(b =>
        {
            b.HasKey(u => u.Id);
            b.Property(u => u.Email).IsRequired().HasMaxLength(320);
            b.Property(u => u.DisplayName).IsRequired().HasMaxLength(200);
        });

        modelBuilder.Entity<Role>(b =>
        {
            b.HasKey(r => r.Id);
            b.Property(r => r.Name).IsRequired().HasMaxLength(120);
            b.HasOne(r => r.Company)
                .WithMany()
                .HasForeignKey(r => r.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RoleAssignment>(b =>
        {
            b.HasKey(ra => new { ra.UserId, ra.RoleId });
            b.HasOne(ra => ra.User)
                .WithMany()
                .HasForeignKey(ra => ra.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(ra => ra.Role)
                .WithMany(r => r.Assignments)
                .HasForeignKey(ra => ra.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PermissionGrant>(b =>
        {
            b.HasKey(pg => pg.Id);
            b.Property(pg => pg.Permission).IsRequired().HasMaxLength(200);
            b.Property(pg => pg.Scope).HasMaxLength(200);
            b.HasOne(pg => pg.Role)
                .WithMany(r => r.Grants)
                .HasForeignKey(pg => pg.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditLog>(b =>
        {
            b.HasKey(al => al.Id);
            b.Property(al => al.EventType).IsRequired().HasMaxLength(200);
            b.Property(al => al.Details).HasMaxLength(2000);
        });

        modelBuilder.Entity<Attachment>(b =>
        {
            b.HasKey(a => a.Id);
            b.Property(a => a.FileName).IsRequired().HasMaxLength(260);
            b.Property(a => a.Hash).IsRequired().HasMaxLength(128);
            b.Property(a => a.ContentType).HasMaxLength(128);
            b.HasOne<Company>()
                .WithMany(c => c.Attachments)
                .HasForeignKey(a => a.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DocumentLink>(b =>
        {
            b.HasKey(dl => dl.Id);
            b.Property(dl => dl.EntityType).IsRequired().HasMaxLength(120);
            b.HasOne(dl => dl.Attachment)
                .WithMany()
                .HasForeignKey(dl => dl.AttachmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<LicenseCache>(b =>
        {
            b.HasKey(lc => lc.Id);
            b.Property(lc => lc.LicenseId).IsRequired().HasMaxLength(128);
            b.Property(lc => lc.State).HasMaxLength(64);
        });
    }
}
