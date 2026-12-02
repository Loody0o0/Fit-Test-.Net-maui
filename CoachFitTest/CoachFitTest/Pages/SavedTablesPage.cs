using CoachFitTest.Models;
using CoachFitTest.Services;

namespace CoachFitTest.Pages;

/// <summary>All saved monthly tables (newest first) with their exact test date and last-saved time.</summary>
public class SavedTablesPage : BasePage
{
    readonly VerticalStackLayout _list;

    public SavedTablesPage()
    {
        Title = "Saved Tables";

        var info = Ui.Lbl(
            "Every monthly table is saved on this device automatically and kept. " +
            "Tap Open to see or edit a table, or Share to send it.",
            13, false, Ui.Muted);

        _list = new VerticalStackLayout { Spacing = 10 };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(12, 12, 12, 20),
                Spacing = 10,
                Children = { info, TransferCard(), _list },
            },
        };
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Rebuild();
    }

    void Rebuild()
    {
        _list.Children.Clear();
        _list.Children.Add(RecordsCard());
        var months = DataStore.MonthsWithScores();

        if (months.Count == 0)
        {
            _list.Children.Add(Ui.Card(new VerticalStackLayout
            {
                Spacing = 6,
                Children =
                {
                    Ui.Lbl("No saved tables yet", 17, true),
                    Ui.Lbl("Enter scores in the Results tab. Each month's table appears here with its date.", 14, false, Ui.Muted),
                },
            }));
            return;
        }

        foreach (var monthKey in months)
        {
            _list.Children.Add(MonthCard(MonthReport.Build(DataStore.MonthFromKey(monthKey))));
        }
    }

    /// <summary>Buttons to move results between this device and another phone or PC.</summary>
    View TransferCard()
    {
        var receiveButton = Ui.Btn("📥 Receive from another device", Ui.Good, Colors.White, 15);
        receiveButton.Clicked += async (s, e) =>
        {
            if (await TransferService.ReceiveAsync(this)) Rebuild();
        };

        var sendAllButton = Ui.OutlineBtn("📤 Send all months", Ui.Primary);
        sendAllButton.FontSize = 15;
        sendAllButton.Clicked += async (s, e) => await TransferService.SendAllAsync(this);

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Lbl("🔄 Phone ⇄ PC", 17, true, Ui.Primary),
                Ui.Lbl(
                    "Move results without typing them again. On one device use Share → \"Send to another device\" " +
                    "(one month) or \"Send all months\". On the other device press Receive and choose the " +
                    TransferService.Extension + " file. Students, tests and tables are added automatically.",
                    12.5, false, Ui.Muted),
                receiveButton,
                sendAllButton,
            },
        });
    }

    /// <summary>All-time top score of every test, with who did it and when.</summary>
    static View RecordsCard()
    {
        var stack = new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Lbl("🏆 All-time top scores", 18, true, Ui.RecordText),
                Ui.Lbl("The best score ever in each test (ring rows don't count) and the best monthly total. They stay until someone does more.",
                    12, false, Ui.Muted),
            },
        };

        var exercises = DataStore.Data.Exercises;
        if (exercises.Count == 0)
        {
            stack.Children.Add(Ui.Lbl("No tests yet.", 14, false, Ui.Muted));
        }

        foreach (var exercise in exercises)
        {
            stack.Children.Add(RecordRow(exercise.Name, DataStore.GetRecord(exercise.Id), false));
        }
        stack.Children.Add(new BoxView { HeightRequest = 1, Color = Ui.RecordGold });
        stack.Children.Add(RecordRow("Total score", DataStore.GetTotalRecord(), true));

        var card = Ui.Card(stack);
        card.BackgroundColor = Ui.RecordBg;
        card.Stroke = new SolidColorBrush(Ui.RecordGold);
        return card;
    }

    static View RecordRow(string testName, RecordEntry? record, bool isTotal)
    {
        var nameLabel = Ui.Lbl(isTotal ? "⭐ " + testName : testName, 15, true, isTotal ? Ui.RecordText : Ui.Ink);
        nameLabel.VerticalOptions = LayoutOptions.Center;

        var value = Ui.Pill(record == null ? "–" : record.Value.ToString(), Ui.CardBg, Ui.RecordText, 16);
        value.MinimumWidthRequest = 52;
        value.VerticalOptions = LayoutOptions.Center;
        if (record != null) Ui.MarkAsRecord(value);

        string who;
        if (record == null)
        {
            who = "No score yet";
        }
        else
        {
            who = MonthReport.HoldersLines(record, false);
        }
        var whoLabel = Ui.Lbl(who, 13, record != null, record == null ? Ui.Muted : Ui.Ink);
        whoLabel.VerticalOptions = LayoutOptions.Center;
        whoLabel.HorizontalTextAlignment = TextAlignment.End;

        var row = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
            },
            ColumnSpacing = 10,
        };
        row.Add(nameLabel, 0, 0);
        row.Add(value, 1, 0);
        row.Add(whoLabel, 2, 0);
        return row;
    }

    /// <summary>"🌟 Green in every test: Ali, Sara" (hidden when nobody is).</summary>
    static View AllGreenLine(MonthReport report)
    {
        var names = report.AllGreenStudents.Select(s => s.Name).ToList();
        var label = Ui.Lbl($"🌟 Green in every test: {string.Join(", ", names)}", 13.5, true, Ui.GoodText);
        label.IsVisible = names.Count > 0;
        return label;
    }

    View MonthCard(MonthReport report)
    {
        var title = Ui.Lbl(report.Title, 19, true, Ui.Primary);

        var testDate = Ui.Lbl(
            "📅 Test date: " + (report.TestDate.HasValue ? MonthReport.FormatDayLong(report.TestDate.Value) : "not set"),
            14, true);
        var saved = Ui.Lbl(
            "💾 Last saved: " + (report.LastSaved.HasValue ? MonthReport.FormatDateTime(report.LastSaved.Value) : "–"),
            13, false, Ui.Muted);
        var tested = Ui.Lbl($"👥 {report.TestedCount} of {report.Students.Count} students tested", 13, false, Ui.Muted);

        // Month winner(s): everyone in 1st place on the leaderboard.
        var winners = report.Leaderboard.Where(e => e.Rank == 1).ToList();
        var winner = Ui.Lbl(
            winners.Count == 0
                ? "🥇 No totals yet"
                : $"🥇 Top total: {string.Join(", ", winners.Select(w => w.Student.Name))} – {winners[0].Total}",
            14, true, Ui.Primary);

        var monthDate = report.MonthDate;

        var openButton = Ui.PrimaryBtn("Open");
        openButton.Clicked += async (s, e) =>
        {
            AppState.SelectedMonth = monthDate;
            try { await Shell.Current.GoToAsync("//results"); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        };

        var shareButton = Ui.Btn("📤 Share", Ui.Good, Colors.White);
        shareButton.Clicked += async (s, e) => await ShareService.ShareMonthAsync(this, monthDate);

        var buttons = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 10,
        };
        buttons.Add(openButton, 0, 0);
        buttons.Add(shareButton, 1, 0);

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 4,
            Children = { title, testDate, saved, tested, winner, AllGreenLine(report), new BoxView { HeightRequest = 6, Color = Colors.Transparent }, buttons },
        });
    }
}
