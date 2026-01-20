using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;

try
{
    if (args.Length == 0)
    {
        Console.WriteLine("Usage: dotnet run --project tools/pdf-extract -- <pdf-path> [--dump-text]");
        return;
    }

    var pdfPath = args[0];
    if (!File.Exists(pdfPath))
    {
        Console.WriteLine($"File not found: {pdfPath}");
        return;
    }

    using var doc = PdfDocument.Open(pdfPath);
    var sb = new StringBuilder();
    foreach (var page in doc.GetPages()) sb.AppendLine(page.Text);
    var raw = sb.ToString();

    // Normalize newlines and collapse whitespace so tokens split across lines join correctly
    raw = raw.Replace("\r\n", " ").Replace("\n", " ").Replace("\r", " ");
    raw = Regex.Replace(raw, "\\s+", " ");

    if (args.Length > 1 && args[1] == "--dump-text")
    {
        var outDir = Path.Combine(Path.GetTempPath(), "expressbooks-pdftext");
        Directory.CreateDirectory(outDir);
        var outFile = Path.Combine(outDir, Path.GetFileNameWithoutExtension(Path.GetRandomFileName()) + ".txt");
        File.WriteAllText(outFile, raw, Encoding.UTF8);
        Console.WriteLine(outFile);
        return;
    }

    // Insert a space when a date is immediately followed by letters or $ (e.g. "02/01Remote" -> "02/01 Remote")
    raw = Regex.Replace(raw, "(\\d{1,2}\\/\\d{1,2}\\/\\d{2,4})(?=[A-Za-z\\$])", "$1 ");
    // Also handle MM/DD without year
    raw = Regex.Replace(raw, "(\\b\\d{1,2}\\/\\d{1,2})(?=[A-Za-z\\$])", "$1 ");

    // Detect statement year if present
    var yearMatch = Regex.Match(raw, "\\b(19|20)\\d{2}\\b");
    var defaultYear = yearMatch.Success ? yearMatch.Value : DateTime.Now.Year.ToString();

    // more permissive date regex (no word-boundary) to catch dates adjacent to other tokens
    var dateRegex = new Regex("(\\d{1,2}\\/\\d{1,2}(?:\\/\\d{2,4})?)");
    var amountRegex = new Regex("\\(?\\$?(-?\\d{1,3}(?:,\\d{3})*(?:\\.\\d{2}))\\)?");

    var rows = new System.Collections.Generic.List<string>();
    rows.Add("Date,Type,Check,Description,Party,Out,In,BankAccount");

    var dateMatches = dateRegex.Matches(raw);
    for (int i = 0; i < dateMatches.Count; i++)
    {
        // (debug logging removed)
        var dm = dateMatches[i];
        var start = dm.Index + dm.Length;
        var end = (i + 1 < dateMatches.Count) ? dateMatches[i + 1].Index : raw.Length;
        var chunkLen = Math.Max(0, end - start);
        var chunk = raw.Substring(start, chunkLen);

        var amtMatches = amountRegex.Matches(chunk);
        if (amtMatches.Count == 0) continue;
        var amtMatch = amtMatches[amtMatches.Count - 1];
        var amountRaw = amtMatch.Groups[1].Value.Replace(",", string.Empty).Replace("$", string.Empty).Trim();
        if (!double.TryParse(amountRaw, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var amt)) continue;
        var outv = amt < 0 ? Math.Abs(amt) : 0.0;
        var inv = amt > 0 ? amt : 0.0;

        var desc = chunk.Substring(0, Math.Max(0, amtMatch.Index)).Trim();
        desc = Regex.Replace(desc, "\\s+", " ").Trim();
        desc = desc.Replace(",", " ");
        desc = desc.Replace("Â", "").Replace("â€¢", "-");

        // basic filters
        if (string.IsNullOrWhiteSpace(desc)) continue;
        if (Math.Abs(outv) < 0.01 && Math.Abs(inv) < 0.01) continue;
        if (!Regex.IsMatch(desc, "[A-Za-z]")) continue;

        var descUpper = desc.ToUpperInvariant();
        var summaryPhrases = new[] { "SUMMARY", "CONGRATULATIONS", "HERE'S", "PAGEOF", "TOTAL", "MINIMUM DAILY", "THIS PAGE", "ACCOUNT NUMBER", "CHECKING SUMMARY", "DAILY ENDING", "BEGINNING BALANCE", "ENDING BALANCE", "SPEND AT LEAST", "ACCEPT DEPOSITS", "HERE IS" };
        var matchedSummary = false;
        foreach (var p in summaryPhrases) if (descUpper.Contains(p)) { matchedSummary = true; break; }
        if (matchedSummary) continue;

        // avoid lines that look like section headers
        var badStarts = new[] { "TOTAL ", "MINIMUM ", "THIS PAGE", "PAGEOF", "DEPOSITS AND ADDITIONS", "CHECKS PAID", "ATM & DEBIT", "ELECTRONIC WITHDRAWALS" };
        foreach (var b in badStarts) if (descUpper.StartsWith(b)) { matchedSummary = true; break; }
        if (matchedSummary) continue;

        // normalize date
        var dateRaw = dm.Groups[1].Value;
        var parts = dateRaw.Split(new[] { '/', '-' });
        string date;
        if (parts.Length == 3)
        {
            var y = parts[2];
            if (y.Length == 2) y = "20" + y;
            date = $"{parts[0].PadLeft(2,'0')}/{parts[1].PadLeft(2,'0')}/{y}";
        }
        else
        {
            date = $"{parts[0].PadLeft(2,'0')}/{parts[1].PadLeft(2,'0')}/{defaultYear}";
        }

        var bank = Path.GetFileNameWithoutExtension(pdfPath);
        // format amounts to two decimals using invariant culture
        var outStr = outv.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
        var inStr = inv.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
        rows.Add($"{date},,,{desc},,{outStr},{inStr},{bank}");
    }

    if (rows.Count <= 1)
    {
        Console.WriteLine("No transactions extracted.");
        return;
    }

    var outDirCsv = Path.Combine(Path.GetTempPath(), "expressbooks-imports");
    Directory.CreateDirectory(outDirCsv);
    var outFileCsv = Path.Combine(outDirCsv, Path.GetFileNameWithoutExtension(Path.GetRandomFileName()) + ".csv");
    File.WriteAllLines(outFileCsv, rows);
    Console.WriteLine(outFileCsv);
}
catch (Exception ex)
{
    Console.WriteLine($"Extraction failed: {ex.Message}");
}
