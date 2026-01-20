using System;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UglyToad.PdfPig;
using System.Text.RegularExpressions;
using System.Linq;

namespace ExpressBooks.AccountantApp.Views
{
    // Lightweight PDF-to-CSV helper using external `pdftotext` when available.
    // If `pdftotext` is not installed, the helper returns null and the UI will prompt the user.
    public static class PdfBankImporter
    {
        // Extracts text from PDF using `pdftotext` (must be in PATH). Parses simple lines for date+amount.
        // Returns path to a temporary CSV (header included) or null on failure/no results.
        public static string? ExtractPdfToCsv(string pdfPath)
        {
            if (!File.Exists(pdfPath)) return null;
            try
            {
                // Try in-process PdfPig extraction first
                try
                {
                    using var doc = PdfDocument.Open(pdfPath);
                    var allText = new System.Text.StringBuilder();
                    foreach (var page in doc.GetPages())
                    {
                        allText.AppendLine(page.Text);
                    }
                        var csv = ParseExtractedTextToCsv(allText.ToString(), pdfPath);
                        if (string.IsNullOrEmpty(csv))
                        {
                            // Try the repo's tool extractor as a fallback (tools/pdf-extract)
                            try
                            {
                                var toolCmd = "dotnet";
                                var toolArgs = $"run --project \"{System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "tools", "pdf-extract")}\" -- \"{pdfPath}\"";
                                var proc = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(toolCmd, toolArgs)
                                {
                                    RedirectStandardOutput = true,
                                    RedirectStandardError = true,
                                    UseShellExecute = false,
                                    CreateNoWindow = true
                                });
                                if (proc != null)
                                {
                                    proc.WaitForExit(30_000);
                                }
                                // locate the newest CSV in temp imports
                                var tmp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "expressbooks-imports");
                                if (System.IO.Directory.Exists(tmp))
                                {
                                    var newest = System.IO.Directory.GetFiles(tmp, "*.csv").OrderByDescending(f => System.IO.File.GetLastWriteTimeUtc(f)).FirstOrDefault();
                                    if (!string.IsNullOrEmpty(newest)) csv = newest;
                                }
                            }
                            catch { }
                        }
                        if (string.IsNullOrEmpty(csv))
                        {
                            System.Windows.MessageBox.Show("No transactions were extracted from the PDF. Provide a CSV or attach a sample PDF for tuning.", "Import PDF", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                            return null;
                        }
                }
                catch
                {
                    // Fall through to external pdftotext
                }
            }
            catch
            {
                return null;
            }

            string text;
            try
            {
                var outp = RunProcess("pdftotext", $"-layout -enc UTF-8 \"{pdfPath}\" -");
                if (outp.exitCode != 0) return null;
                text = outp.stdout ?? string.Empty;
            }
            catch
            {
                return null;
            }

            // Simple line-based parsing. Look for lines containing a date and an amount.
            var lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var rows = new List<string>();
            // Header: Date,Type,Check,Description,Party,Out,In,BankAccount
            rows.Add("Date,Type,Check,Description,Party,Out,In,BankAccount");

            var dateRegex = new Regex(@"\b(\d{1,2}[\/\-]\d{1,2}[\/\-]\d{2,4})\b");
            var amountRegex = new Regex(@"(-?\d{1,3}(?:,\d{3})*(?:\.\d{2}))");

            foreach (var ln in lines)
            {
                // try to find date and amount
                var dMatch = dateRegex.Match(ln);
                var aMatch = amountRegex.Match(ln);
                if (!dMatch.Success || !aMatch.Success) continue;
                var date = dMatch.Groups[1].Value;
                var amountRaw = aMatch.Groups[1].Value.Replace(",", string.Empty);
                if (!double.TryParse(amountRaw, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var amt)) continue;
                // Determine out/in: negative -> Out, positive -> In
                var outv = amt < 0 ? Math.Abs(amt) : 0.0;
                var inv = amt > 0 ? amt : 0.0;
                // Attempt to extract description: text between date and amount
                var start = dMatch.Index + dMatch.Length;
                var amountIndex = aMatch.Index;
                var desc = string.Empty;
                if (amountIndex > start)
                {
                    desc = ln.Substring(start, amountIndex - start).Trim(new[] { ' ', '\t', '-', ':' });
                }
                // Use file name as bank account placeholder
                var bank = Path.GetFileNameWithoutExtension(pdfPath);
                // Escape commas in description
                desc = desc.Replace(",", " ");
                rows.Add($"{date},, ,{desc},,{outv},{inv},{bank}");
            }

            if (rows.Count <= 1) return null;

            var outDir = Path.Combine(Path.GetTempPath(), "expressbooks-imports");
            Directory.CreateDirectory(outDir);
            var outFile = Path.Combine(outDir, Path.GetFileNameWithoutExtension(Path.GetRandomFileName()) + ".csv");
            File.WriteAllLines(outFile, rows);
            return outFile;
        }

        private static string? ParseExtractedTextToCsv(string text, string pdfPath)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            // Normalize whitespace and join broken lines that often occur in PDF extraction
            var normalized = Regex.Replace(text, @"[\r\n]+", " ");
            // replace common non-breaking and thin spaces, then collapse runs
            normalized = normalized.Replace('\u00A0', ' ').Replace('\u2009', ' ');
            normalized = Regex.Replace(normalized, @"\s+", " ").Trim();

            var rows = new List<string> { "Date,Type,Check,Description,Party,Out,In,BankAccount" };

            // Permissive date regex (MM/DD/YYYY or variants)
            var dateRegex = new Regex(@"(\d{1,2}[\/\-]\d{1,2}[\/\-]\d{2,4})");
            // Amount: allow optional $ and parentheses for negatives
            var amountRegex = new Regex(@"(\$?\(?-?\d{1,3}(?:,\d{3})*(?:\.\d{2})\)?)");

            // Find all date matches and for each attempt to find the next amount that corresponds
            var dateMatches = dateRegex.Matches(normalized).Cast<Match>().ToList();
            var amountMatches = amountRegex.Matches(normalized).Cast<Match>().ToList();

            foreach (var d in dateMatches)
            {
                // find the first amount match that comes after the date
                var a = amountMatches.FirstOrDefault(m => m.Index > d.Index);
                if (a == null) continue;
                var date = d.Groups[1].Value;
                var amountRaw = a.Groups[1].Value.Replace("$", string.Empty).Replace("(", "-").Replace(")", string.Empty).Replace(",", string.Empty);
                if (!double.TryParse(amountRaw, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var amt)) continue;
                var outv = amt < 0 ? Math.Abs(amt) : 0.0;
                var inv = amt > 0 ? amt : 0.0;

                // description is text between date end and amount start
                var start = d.Index + d.Length;
                var len = a.Index - start;
                var desc = len > 0 ? normalized.Substring(start, len).Trim(new[] { ' ', '\t', '-', ':' }) : string.Empty;
                desc = Regex.Replace(desc, @"\s+", " ").Replace(",", " ");

                var bank = Path.GetFileNameWithoutExtension(pdfPath);
                rows.Add($"{date},,,{desc},,{outv:0.00},{inv:0.00},{bank}");
            }

            if (rows.Count <= 1) return null;
            var outDir = Path.Combine(Path.GetTempPath(), "expressbooks-imports");
            Directory.CreateDirectory(outDir);
            var outFile = Path.Combine(outDir, Path.GetFileNameWithoutExtension(Path.GetRandomFileName()) + ".csv");
            File.WriteAllLines(outFile, rows);
            return outFile;
        }
        private static (int exitCode, string? stdout, string? stderr) RunProcess(string fileName, string arguments)
        {
            var psi = new ProcessStartInfo(fileName, arguments)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var p = Process.Start(psi);
            if (p == null) return (-1, null, null);
            var outp = p.StandardOutput.ReadToEnd();
            var err = p.StandardError.ReadToEnd();
            p.WaitForExit(10_000);
            return (p.ExitCode, outp, err);
        }
    }
}
