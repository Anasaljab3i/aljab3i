using System;
using System.IO;

namespace ExpressBooks.AccountantApp
{
    // Simple global context for the currently opened company's database path.
    public static class CompanyContext
    {
        public static string? CurrentDbPath { get; set; }

        public static string ResolveDefaultDbPath(string companyId)
        {
            var dir = Path.Combine(Directory.GetCurrentDirectory(), "companies");
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, companyId + ".db");
            return Path.GetFullPath(file);
        }
    }
}
