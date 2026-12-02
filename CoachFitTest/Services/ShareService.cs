using System.Globalization;
using System.Text;
using CoachFitTest.Models;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Storage;

namespace CoachFitTest.Services;

/// <summary>
/// Shares a monthly table as a picture, a text message, an Excel (CSV) file, or an app file
/// for another phone / PC. On the phone the normal share menu opens (WhatsApp etc.).
/// On the PC files are saved in Documents\Coach Fit Test and the folder opens.
/// </summary>
public static class ShareService
{
    const string OptionPicture = "🖼️ Picture of the table (best for WhatsApp)";
    const string OptionText = "💬 Text message";
    const string OptionExcel = "📄 Excel file (CSV)";
    const string OptionDevice = "📲 Send to another device (phone or PC)";

    public static async Task ShareMonthAsync(Page page, DateTime monthDate)
    {
        var report = MonthReport.Build(monthDate);
        if (report.TestedCount == 0)
        {
            await page.DisplayAlertAsync("Nothing to share yet", $"The {report.Title} table has no scores yet.", "OK");
            return;
        }

        var choice = await page.DisplayActionSheetAsync(
            $"Share {report.Title}", "Cancel", null, OptionPicture, OptionText, OptionExcel, OptionDevice);

        var title = $"Fitness Test – {report.Title}";
        try
        {
            if (choice == OptionPicture)
            {
                var path = TableImage.Create(report, OutputFolder());
                if (path == null)
                {
                    await page.DisplayAlertAsync("Not available", "Pictures can't be made on this device.", "OK");
                    return;
                }
                await DeliverFileAsync(page, path, "image/png", title,
                    "Drag the picture into WhatsApp (or attach it to an email).");
            }
            else if (choice == OptionText)
            {
                await DeliverTextAsync(page, BuildText(report), title);
            }
            else if (choice == OptionExcel)
            {
                var path = WriteCsv(report);
                await DeliverFileAsync(page, path, "text/csv", title,
                    "Open it with Excel, or attach it to WhatsApp or an email.");
            }
            else if (choice == OptionDevice)
            {
                await TransferService.SendMonthAsync(page, monthDate);
            }
        }
        catch (Exception ex)
        {
            await page.DisplayAlertAsync("Could not share", ex.Message, "OK");
        }
    }

    /// <summary>Where shared files are made. Phone: app cache. PC: Documents\Coach Fit Test.</summary>
    public static string OutputFolder()
    {
#if WINDOWS
        var folder = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Coach Fit Test");
#else
        var folder = FileSystem.CacheDirectory;
#endif
        Directory.CreateDirectory(folder);
        return folder;
    }

    /// <summary>Phone: opens the share menu. PC: shows the saved file in its folder.</summary>
    public static async Task DeliverFileAsync(Page page, string path, string contentType, string title, string pcHint)
    {
#if WINDOWS
        try
        {
            System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{path}\"");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
        await page.DisplayAlertAsync("✅ File saved",
            $"{System.IO.Path.GetFileName(path)}\n\nSaved in: {System.IO.Path.GetDirectoryName(path)}\n\n{pcHint}", "OK");
#else
        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = title,
            File = new ShareFile(path, contentType),
        });
#endif
    }

    /// <summary>Phone: opens the share menu. PC: copies the text so it can be pasted in WhatsApp.</summary>
    static async Task DeliverTextAsync(Page page, string text, string title)
    {
#if WINDOWS
        await Clipboard.Default.SetTextAsync(text);
        await page.DisplayAlertAsync("✅ Copied",
            "The results are copied. Open WhatsApp (or email) and press Ctrl + V to paste them.", "OK");
#else
        await Share.Default.RequestAsync(new ShareTextRequest
        {
            Title = title,
            Text = text,
        });
#endif
    }

    // ---------------- WhatsApp text ----------------

    public static string BuildText(MonthReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"*Fitness Test – {report.Title}*");
        sb.AppendLine(report.TestDate.HasValue
            ? "📅 Test date: " + MonthReport.FormatDayLong(report.TestDate.Value)
            : "📅 Test date: not set");
        sb.AppendLine($"👥 Tested: {report.TestedCount} of {report.Students.Count} students");
        var allGreen = report.AllGreenStudents;
        if (allGreen.Count > 0)
        {
            sb.AppendLine($"🌟 Green in every test: {string.Join(", ", allGreen.Select(s => s.Name))}");
        }
        sb.AppendLine();

        sb.AppendLine("*Averages*");
        foreach (var exercise in report.Exercises)
        {
            var stat = report.StatsFor(exercise);
            var rr = stat.RingRowsCount > 0 ? $" (+{stat.RingRowsCount} did RR)" : string.Empty;
            sb.AppendLine($"• {exercise.Name}: {MonthReport.AverageText(stat)}{rr}");
        }
        sb.AppendLine($"• Total: {MonthReport.AverageTotalText(report.AverageTotal)}");
        sb.AppendLine();

        sb.AppendLine("*🏆 All-time top scores*");
        foreach (var exercise in report.Exercises)
        {
            sb.AppendLine($"• {exercise.Name}: {MonthReport.RecordText(report.RecordFor(exercise))}");
        }
        sb.AppendLine($"• ⭐ Total score: {MonthReport.RecordText(report.TotalRecord)}");
        sb.AppendLine();

        sb.AppendLine("*Results*");
        int number = 0;
        var notTested = new List<string>();
        foreach (var student in report.Students)
        {
            if (!report.HasAnyScore(student.Id))
            {
                notTested.Add(student.Name);
                continue;
            }

            number++;
            var parts = new List<string>();
            foreach (var exercise in report.Exercises)
            {
                var record = report.GetScore(student.Id, exercise.Id);
                var trophy = report.IsRecordBox(student.Id, exercise) ? " 🏆" : string.Empty;
                parts.Add($"{exercise.Name} {ScoreWithDot(record, report.StatsFor(exercise))}{trophy}");
            }
            var total = report.TotalFor(student.Id);
            var totalTrophy = report.IsTotalRecordBox(student.Id) ? " 🏆" : string.Empty;
            parts.Add($"*Total {(total.HasValue ? total.Value.ToString(CultureInfo.InvariantCulture) : "–")}*{totalTrophy}");
            var star = report.IsAllGreen(student.Id) ? "🌟 " : string.Empty;
            sb.AppendLine($"{number}. {star}*{student.Name}*");
            sb.AppendLine("    " + string.Join(" | ", parts));
        }

        if (notTested.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Not tested: " + string.Join(", ", notTested));
        }

        sb.AppendLine();
        sb.AppendLine("*🏅 Leaderboard (total score)*");
        foreach (var entry in report.Leaderboard)
        {
            var missing = entry.TestsDone < report.Exercises.Count
                ? $" ({entry.TestsDone} of {report.Exercises.Count} tests)"
                : string.Empty;
            var trophy = report.IsTotalRecordBox(entry.Student.Id) ? " 🏆" : string.Empty;
            var entryStar = report.IsAllGreen(entry.Student.Id) ? " 🌟" : string.Empty;
            sb.AppendLine($"{entry.Medal} {entry.Student.Name}{entryStar} – *{entry.Total}*{trophy}{missing}");
        }
        sb.AppendLine("Total = all tests added up. Ring rows count half (30 RR = 15, 31 RR = 15).");

        sb.AppendLine();
        sb.AppendLine("🟢 above average · 🟡 average · 🔴 15% or more below · RR = ring rows (not in the average) · 🏆 all-time top score · 🌟 green in every test");
        return sb.ToString().TrimEnd();
    }

    static string ScoreWithDot(ScoreRecord? record, ExerciseStats stat)
    {
        if (record == null) return "–";
        var number = record.Value.ToString(CultureInfo.InvariantCulture);
        switch (ScoreRules.GetLevel(record, stat.Average))
        {
            case ScoreLevel.Good: return number + " 🟢";
            case ScoreLevel.Low: return number + " 🔴";
            case ScoreLevel.RingRows: return number + " RR";
            default: return number + " 🟡";
        }
    }

    // ---------------- Excel (CSV) ----------------

    public static string WriteCsv(MonthReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine(CsvLine("Fitness Test", report.Title));
        sb.AppendLine(CsvLine("Test date",
            report.TestDate.HasValue ? report.TestDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : string.Empty));
        sb.AppendLine(CsvLine("Last saved",
            report.LastSaved.HasValue ? report.LastSaved.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : string.Empty));
        sb.AppendLine();

        var header = new List<string> { "Student" };
        header.AddRange(report.Exercises.Select(e => e.Name));
        header.Add("Total");
        header.Add("Green in every test");
        sb.AppendLine(CsvLine(header.ToArray()));

        var averages = new List<string> { "Average" };
        averages.AddRange(report.Exercises.Select(e => MonthReport.AverageText(report.StatsFor(e))));
        averages.Add(MonthReport.AverageTotalText(report.AverageTotal));
        sb.AppendLine(CsvLine(averages.ToArray()));

        var tops = new List<string> { "Top score (all time)" };
        tops.AddRange(report.Exercises.Select(e =>
        {
            var r = report.RecordFor(e);
            return r == null || r.Holders.Count == 0 ? string.Empty : $"{r.Value} – {MonthReport.HoldersText(r)}";
        }));
        var topTotal = report.TotalRecord;
        tops.Add(topTotal == null || topTotal.Holders.Count == 0
            ? string.Empty
            : $"{topTotal.Value} – {MonthReport.HoldersText(topTotal)}");
        sb.AppendLine(CsvLine(tops.ToArray()));

        foreach (var student in report.Students)
        {
            var row = new List<string> { student.Name };
            foreach (var exercise in report.Exercises)
            {
                var record = report.GetScore(student.Id, exercise.Id);
                row.Add(record == null ? string.Empty : MonthReport.ScoreText(record));
            }
            var total = report.TotalFor(student.Id);
            row.Add(total.HasValue ? total.Value.ToString(CultureInfo.InvariantCulture) : string.Empty);
            row.Add(report.IsAllGreen(student.Id) ? "Yes" : string.Empty);
            sb.AppendLine(CsvLine(row.ToArray()));
        }

        sb.AppendLine();
        sb.AppendLine(CsvLine("Leaderboard"));
        sb.AppendLine(CsvLine("Place", "Student", "Total", "Tests done"));
        foreach (var entry in report.Leaderboard)
        {
            sb.AppendLine(CsvLine(
                entry.Rank.ToString(CultureInfo.InvariantCulture),
                entry.Student.Name,
                entry.Total.ToString(CultureInfo.InvariantCulture),
                $"{entry.TestsDone} of {report.Exercises.Count}"));
        }
        sb.AppendLine(CsvLine("Ring rows count half in the total (30 RR = 15, 31 RR = 15)"));

        var path = System.IO.Path.Combine(OutputFolder(), $"Fitness_Test_{report.Month}.csv");
        // UTF-8 with BOM so Excel shows Arabic names correctly.
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        return path;
    }

    static string CsvLine(params string[] fields) => string.Join(",", fields.Select(CsvField));

    static string CsvField(string field)
    {
        if (field.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0)
        {
            return "\"" + field.Replace("\"", "\"\"") + "\"";
        }
        return field;
    }
}
