using System;
using ExpressBooks.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ExpressBooks.Shared.UI;

/// <summary>
/// Registers ExpressBooksDbContext with provider based on EB_DB_PROVIDER and ConnectionStrings__Default.
/// Defaults to SQL Server LocalDB; switches to SQLite when EB_DB_PROVIDER=sqlite.
/// </summary>
public static class DatabaseRegistration
{
    public static void AddExpressBooksDbContext(IServiceCollection services)
    {
        services.AddDbContext<ExpressBooksDbContext>(options =>
        {
            var envProvider = Environment.GetEnvironmentVariable("EB_DB_PROVIDER");
            var provider = (envProvider ?? string.Empty).ToLowerInvariant();
            var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Default");

            // If no provider specified, prefer an expressbooks-dev.db found in the repo/workspace
            if (string.IsNullOrWhiteSpace(provider))
            {
                var candidate = FindExpressBooksDevDb();
                if (!string.IsNullOrEmpty(candidate))
                {
                    provider = "sqlite";
                    connection = $"Data Source={candidate}";
                }
            }

            if (provider is "sqlite")
            {
                var sqliteConn = string.IsNullOrWhiteSpace(connection)
                    ? "Data Source=expressbooks-client.db"
                    : connection;
                Console.WriteLine($"[DB] Using SQLite connection: {sqliteConn}");
                options.UseSqlite(sqliteConn);
            }
            else
            {
                var sqlConn = string.IsNullOrWhiteSpace(connection)
                    ? "Server=(localdb)\\mssqllocaldb;Database=ExpressBooksDev;Trusted_Connection=True;MultipleActiveResultSets=true"
                    : connection;
                Console.WriteLine($"[DB] Using SQL Server connection: {sqlConn}");
                options.UseSqlServer(sqlConn);
            }
        });
    }

    private static string? FindExpressBooksDevDb()
    {
        try
        {
            var dir = AppContext.BaseDirectory;
            var curr = new System.IO.DirectoryInfo(dir);
            for (int i = 0; i < 8 && curr != null; i++)
            {
                var candidate = System.IO.Path.Combine(curr.FullName, "expressbooks-dev.db");
                if (System.IO.File.Exists(candidate)) return candidate;
                curr = curr.Parent;
            }
        }
        catch { }
        return null;
    }
}
