using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ExpressBooks.Infrastructure;

/// <summary>
/// Provides a design-time factory for EF Core tooling. Defaults to SQL Server LocalDB, but can be
/// switched to SQLite by setting EB_DB_PROVIDER=sqlite and (optionally) ConnectionStrings__Default.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ExpressBooksDbContext>
{
    public ExpressBooksDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ExpressBooksDbContext>();

        var provider = (Environment.GetEnvironmentVariable("EB_DB_PROVIDER") ?? "sqlserver").ToLowerInvariant();
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Default");

        if (provider is "sqlite")
        {
            var sqliteConn = string.IsNullOrWhiteSpace(connection)
                ? "Data Source=expressbooks-client.db"
                : connection;
            optionsBuilder.UseSqlite(sqliteConn);
        }
        else
        {
            var sqlConn = string.IsNullOrWhiteSpace(connection)
                ? "Server=(localdb)\\mssqllocaldb;Database=ExpressBooksDev;Trusted_Connection=True;MultipleActiveResultSets=true"
                : connection;
            optionsBuilder.UseSqlServer(sqlConn);
        }

        return new ExpressBooksDbContext(optionsBuilder.Options);
    }
}
