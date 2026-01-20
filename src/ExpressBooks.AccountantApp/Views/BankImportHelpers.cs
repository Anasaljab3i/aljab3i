using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace ExpressBooks.AccountantApp.Views
{
    public static class BankImportHelpers
    {
        // CSV parsing that handles quoted fields
        public static List<string> ParseCsvLine(string line)
        {
            var res = new List<string>();
            if (line == null) return res;
            bool inQuotes = false; var cur = string.Empty;
            for (int i = 0; i < line.Length; i++)
            {
                var c = line[i];
                if (c == '"') { inQuotes = !inQuotes; continue; }
                if (c == ',' && !inQuotes) { res.Add(cur); cur = string.Empty; continue; }
                cur += c;
            }
            res.Add(cur);
            return res.Select(p => p.Trim()).ToList();
        }

        public static double ParseMoney(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return 0.0;
            s = s.Replace("$", "").Replace("\"", "").Trim();
            bool neg = s.Contains("(") && s.Contains(")");
            s = s.Replace("(", "").Replace(")", "").Replace(",", "");
            if (double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var v)) return neg ? -v : v;
            if (double.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out v)) return neg ? -v : v;
            return 0.0;
        }

        public static string ParseUsDateString(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return s;
            var formats = new[] { "M/d/yyyy", "MM/dd/yyyy", "M/d/yy", "MM/dd/yy", "yyyy-MM-dd" };
            if (DateTime.TryParseExact(s, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)) return dt.ToString("MM/dd/yyyy");
            if (DateTime.TryParse(s, out dt)) return dt.ToString("MM/dd/yyyy");
            return s;
        }

        // Apply first matching rule (simple substring match) from BankRules table
        public static long? FindRuleAccountId(SqliteConnection conn, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            try
            {
                var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT AccountId FROM BankRules WHERE $t LIKE ('%' || Pattern || '%') ORDER BY Id LIMIT 1;";
                cmd.Parameters.AddWithValue("$t", text);
                var obj = cmd.ExecuteScalar();
                if (obj == null) return null;
                return Convert.ToInt64(obj);
            }
            catch { return null; }
        }

        // Generate journal lines (not persisted) for a feed row
        public static List<(long accountId, string desc, double debit, double credit)> GenerateJournalLinesForFeed(dynamic feedRow, long categoryAccountId, long bankLedgerAccountId)
        {
            var lines = new List<(long, string, double, double)>();
            double outv = Convert.ToDouble(feedRow.Out);
            double inv = Convert.ToDouble(feedRow.In);
            var desc = feedRow.Description ?? feedRow.Party ?? "Bank import";
            if (outv > 0)
            {
                // Debit category, Credit bank
                lines.Add((categoryAccountId, desc, outv, 0));
                lines.Add((bankLedgerAccountId, desc, 0, outv));
            }
            else if (inv > 0)
            {
                lines.Add((bankLedgerAccountId, desc, inv, 0));
                lines.Add((categoryAccountId, desc, 0, inv));
            }
            return lines;
        }
    }
}
