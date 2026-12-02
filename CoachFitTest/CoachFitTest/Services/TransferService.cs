using System.Text;
using System.Text.Json;
using CoachFitTest.Models;
using Microsoft.Maui.Storage;

namespace CoachFitTest.Services;

/// <summary>
/// "Send to another device" and "Receive from another device".
/// Sending makes a small ".fittest" file. The other phone or PC opens it with
/// Saved tab → Receive, and the students, tests, tables and dates are added automatically.
/// </summary>
public static class TransferService
{
    public const string Extension = ".fittest";

    const string ReceiveHelp =
        "On the other phone or PC: open Coach Fit Test → Saved tab → 📥 Receive from another device, then choose this file.";

    /// <summary>Sends one month's table.</summary>
    public static async Task SendMonthAsync(Page page, DateTime monthDate)
    {
        var key = DataStore.MonthKey(monthDate);
        var file = DataStore.BuildTransfer(new[] { key });
        var title = DataStore.MonthTitleFromKey(key, "MMMM yyyy");
        await SendAsync(page, file, $"CoachFitTest_{key}", $"Coach Fit Test – {title}");
    }

    /// <summary>Sends every month that has scores (a full copy of the results).</summary>
    public static async Task SendAllAsync(Page page)
    {
        var months = DataStore.MonthsWithScores();
        if (months.Count == 0)
        {
            await page.DisplayAlertAsync("Nothing to send yet", "There are no saved tables yet.", "OK");
            return;
        }
        var file = DataStore.BuildTransfer(months);
        await SendAsync(page, file, $"CoachFitTest_All_Months_{DateTime.Now:yyyy-MM-dd}", "Coach Fit Test – all months");
    }

    static async Task SendAsync(Page page, TransferFile file, string baseName, string title)
    {
        try
        {
            var json = JsonSerializer.Serialize(file, AppJsonContext.Default.TransferFile);
            var path = System.IO.Path.Combine(ShareService.OutputFolder(), baseName + Extension);
            File.WriteAllText(path, json, new UTF8Encoding(false));
            await ShareService.DeliverFileAsync(page, path, "application/octet-stream", title,
                "Send this file to the other phone or PC (WhatsApp, email, USB...). " + ReceiveHelp);
        }
        catch (Exception ex)
        {
            await page.DisplayAlertAsync("Could not send", ex.Message, "OK");
        }
    }

    /// <summary>Lets the user pick a ".fittest" file and adds its results. Returns true if something was added.</summary>
    public static async Task<bool> ReceiveAsync(Page page)
    {
        FileResult? picked;
        try
        {
            picked = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Choose the Coach Fit Test file (.fittest)",
            });
        }
        catch (Exception ex)
        {
            await page.DisplayAlertAsync("Could not open files", ex.Message, "OK");
            return false;
        }
        if (picked == null) return false;

        TransferFile? file = null;
        try
        {
            using var stream = await picked.OpenReadAsync();
            file = await JsonSerializer.DeserializeAsync(stream, AppJsonContext.Default.TransferFile);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            file = null;
        }

        if (file == null || file.App != DataStore.TransferAppName)
        {
            await page.DisplayAlertAsync("Not a Coach Fit Test file",
                $"Please choose the file that ends with {Extension} (it was made with \"Send to another device\").", "OK");
            return false;
        }
        if (file.FormatVersion > DataStore.TransferVersion)
        {
            await page.DisplayAlertAsync("Please update the app",
                "This file was made by a newer version of Coach Fit Test. Install the newest version on this device first.", "OK");
            return false;
        }

        var preview = DataStore.PreviewImport(file);
        if (preview.Months.Count == 0)
        {
            await page.DisplayAlertAsync("Nothing to add", "This file has no tables in it.", "OK");
            return false;
        }

        var from = string.IsNullOrWhiteSpace(file.DeviceName) ? string.Empty : $" from {file.DeviceName}";
        var message =
            $"Tables{from}: {MonthList(preview.Months)}\n" +
            $"Scores in the file: {preview.Scores}\n" +
            $"New scores for this device: {preview.NewScores}\n" +
            $"New students to add: {preview.NewStudents}\n" +
            $"New tests to add: {preview.NewTests}\n\n" +
            "Add them to this device?";
        bool add = await page.DisplayAlertAsync("📥 Receive results", message, "Add", "Cancel");
        if (!add) return false;

        bool useFile = false;
        if (preview.DifferentScores > 0)
        {
            useFile = await page.DisplayAlertAsync(
                "Some scores are different",
                $"{preview.DifferentScores} score(s) in the file are different from the ones already on this device.\n\n" +
                "Which ones do you want to keep?",
                "Use the file's scores",
                "Keep mine");
        }

        var result = DataStore.ImportTransfer(file, useFile);
        int changed = useFile ? result.DifferentScores : 0;
        await page.DisplayAlertAsync("✅ Done",
            $"Tables: {MonthList(result.Months)}\n" +
            $"Scores added: {result.NewScores}\n" +
            $"Scores changed: {changed}\n" +
            $"Students added: {result.NewStudents}\n" +
            $"Tests added: {result.NewTests}\n\n" +
            "You can find them in the Saved tab and the Results tab.",
            "OK");

        // Show the newest received month on the Results tab.
        var newest = result.Months.OrderByDescending(m => m, StringComparer.Ordinal).FirstOrDefault();
        if (newest != null) AppState.SelectedMonth = DataStore.MonthFromKey(newest);
        return true;
    }

    static string MonthList(IEnumerable<string> months) =>
        string.Join(", ", months.OrderBy(m => m, StringComparer.Ordinal).Select(m => DataStore.MonthTitleFromKey(m)));
}
