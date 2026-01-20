using System;
using System.Linq;
using ExpressBooks.Core;
using ExpressBooks.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ExpressBooks.Infrastructure.Tests;

public class DbContextTests
{
    private static ExpressBooksDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ExpressBooksDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ExpressBooksDbContext(options);
    }

    [Fact]
    public void Can_add_company_and_related_entities()
    {
        using var ctx = CreateContext();

        var company = new Company { Name = "Acme", Currency = "USD" };
        ctx.Companies.Add(company);
        ctx.Accounts.Add(new Account { CompanyId = company.Id, Code = "1000", Name = "Cash", Type = AccountType.Asset });
        ctx.Attachments.Add(new Attachment { CompanyId = company.Id, FileName = "statement.pdf", Hash = "ABC123", SizeBytes = 42, ContentType = "application/pdf" });
        ctx.SaveChanges();

        var loaded = ctx.Companies.Include(c => c.Accounts).Include(c => c.Attachments).First();
        Assert.Equal("Acme", loaded.Name);
        Assert.Single(loaded.Accounts);
        Assert.Single(loaded.Attachments);
    }
}
