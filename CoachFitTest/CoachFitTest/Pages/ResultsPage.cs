using CoachFitTest.Models;
using CoachFitTest.Services;

namespace CoachFitTest.Pages;

/// <summary>
/// The monthly table: students (A to Z) down the side, tests across the top,
/// the average of each test, colored scores, the exact test date, and sharing.
/// </summary>
public class ResultsPage : BasePage
{
    const double NameWidth = 130;
    const double MinScoreWidth = 74;
    const double HeaderHeight = 56;
    const double RowHeight = 50;

    readonly Label _monthLabel;
    readonly Label _summaryLabel;
    readonly DatePicker _datePicker;
    readonly Label _savedLabel;
    readonly ContentView _tableHost;
    readonly ContentView _leaderboardHost;
    bool _editorOpen;
    bool _settingDate;
    double _lastWidth = -1;

    public ResultsPage()
    {
        Title = "Monthly Results";

        // ----- month row -----
        var prev = Ui.IconBtn("◀", Ui.PrimaryLight, Ui.Primary);
        prev.Clicked += (s, e) => ChangeMonth(-1);
        var next = Ui.IconBtn("▶", Ui.PrimaryLight, Ui.Primary);
        next.Clicked += (s, e) => ChangeMonth(1);

        _monthLabel = Ui.Lbl(string.Empty, 20, true);
        _monthLabel.HorizontalTextAlignment = TextAlignment.Center;
        var monthTap = new TapGestureRecognizer();
        monthTap.Tapped += (s, e) =>
        {
            AppState.SelectedMonth = AppState.ThisMonth;
            BuildTable();
        };
        _monthLabel.GestureRecognizers.Add(monthTap);

        _summaryLabel = Ui.Lbl(string.Empty, 12.5, false, Ui.Muted);
        _summaryLabel.HorizontalTextAlignment = TextAlignment.Center;

        var monthGrid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
            },
            ColumnSpacing = 8,
        };
        monthGrid.Add(prev, 0, 0);
        monthGrid.Add(new VerticalStackLayout
        {
            Spacing = 0,
            VerticalOptions = LayoutOptions.Center,
            Children = { _monthLabel, _summaryLabel },
        }, 1, 0);
        monthGrid.Add(next, 2, 0);

        // ----- test date row -----
        var dateTitle = Ui.Lbl("📅 Test date:", 14, true);
        dateTitle.VerticalOptions = LayoutOptions.Center;
        _datePicker = new DatePicker
        {
            Format = "ddd, d MMM yyyy",
            TextColor = Ui.Primary,
            FontSize = 16,
            FontAttributes = FontAttributes.Bold,
            VerticalOptions = LayoutOptions.Center,
        };
        _datePicker.DateSelected += (s, e) => OnDatePicked();
        var dateEditHint = Ui.Lbl("tap to change", 11, false, Ui.Muted);
        dateEditHint.VerticalOptions = LayoutOptions.Center;

        var dateRow = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
            },
            ColumnSpacing = 8,
        };
        dateRow.Add(dateTitle, 0, 0);
        dateRow.Add(_datePicker, 1, 0);
        dateRow.Add(dateEditHint, 2, 0);

        // ----- last saved + share row -----
        _savedLabel = Ui.Lbl(string.Empty, 12.5, false, Ui.Muted);
        _savedLabel.VerticalOptions = LayoutOptions.Center;

        var shareButton = Ui.Btn("📤 Share", Ui.Good, Colors.White, 15);
        shareButton.Clicked += async (s, e) => await ShareService.ShareMonthAsync(this, AppState.SelectedMonth);

        var savedRow = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 8,
        };
        savedRow.Add(_savedLabel, 0, 0);
        savedRow.Add(shareButton, 1, 0);

        var topCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                monthGrid,
                new BoxView { HeightRequest = 1, Color = Ui.Line },
                dateRow,
                savedRow,
            },
        }, new Thickness(10));

        _tableHost = new ContentView();
        _leaderboardHost = new ContentView();

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(12, 12, 12, 20),
                Spacing = 10,
                Children = { topCard, BuildLegend(), _tableHost, _leaderboardHost },
            },
        };

        SizeChanged += (s, e) =>
        {
            if (Width > 0 && Math.Abs(Width - _lastWidth) > 1)
            {
                _lastWidth = Width;
                BuildTable();
            }
        };
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        BuildTable();
    }

    void ChangeMonth(int delta)
    {
        AppState.SelectedMonth = AppState.SelectedMonth.AddMonths(delta);
        BuildTable();
    }

    // ---------------- test date ----------------

    void UpdateDateRow(MonthReport report)
    {
        _settingDate = true;
        try
        {
            _datePicker.Date = report.TestDate ?? DateTime.Today;
        }
        finally
        {
            _settingDate = false;
        }

        if (report.LastSaved.HasValue)
        {
            _savedLabel.Text = "💾 Last saved: " + MonthReport.FormatDateTime(report.LastSaved.Value);
        }
        else if (report.TestDate.HasValue)
        {
            _savedLabel.Text = "💾 No scores saved yet";
        }
        else
        {
            _savedLabel.Text = "💾 Not saved yet – the date is saved with the first score";
        }
    }

    void OnDatePicked()
    {
        if (_settingDate) return;

        // Works whether DatePicker.Date is DateTime or DateTime? (it is nullable in .NET 10).
        object? raw = _datePicker.Date;
        if (raw is DateTime picked)
        {
            DataStore.SetTestDate(DataStore.MonthKey(AppState.SelectedMonth), picked);
            UpdateDateRow(MonthReport.Build(AppState.SelectedMonth));
        }
    }

    // ---------------- legend ----------------

    static View BuildLegend()
    {
        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
            },
            ColumnSpacing = 8,
            RowSpacing = 6,
            Padding = new Thickness(4, 0),
        };
        grid.Add(LegendItem("12", Ui.GoodBg, Ui.GoodText, "Above average"), 0, 0);
        grid.Add(LegendItem("10", Ui.AvgBg, Ui.AvgText, "Average (to 15% below)"), 1, 0);
        grid.Add(LegendItem("7", Ui.LowBg, Ui.LowText, "15% or more below"), 0, 1);
        grid.Add(LegendItem("9 RR", Ui.RrBg, Ui.RrText, "Ring rows (no color)"), 1, 1);

        var recordItem = LegendItem("36", Ui.GoodBg, Ui.GoodText,
            "Gold border = 🏆 all-time top score (best of all months, ring rows don't count)", true);
        grid.Add(recordItem, 0, 2);
        Grid.SetColumnSpan(recordItem, 2);

        var starItem = LegendItem("🌟 Ali", Ui.StarRowBg, Ui.GoodText,
            "Highlighted row = green in EVERY test (above the average in all of them)");
        grid.Add(starItem, 0, 3);
        Grid.SetColumnSpan(starItem, 2);
        return grid;
    }

    static View LegendItem(string sample, Color background, Color textColor, string text, bool goldBorder = false)
    {
        var pill = Ui.Pill(sample, background, textColor, 12);
        if (goldBorder) Ui.MarkAsRecord(pill);
        pill.VerticalOptions = LayoutOptions.Center;
        var label = Ui.Lbl(text, 12, false, Ui.Muted);
        label.VerticalTextAlignment = TextAlignment.Center;
        label.VerticalOptions = LayoutOptions.Center;

        var row = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 6,
        };
        row.Add(pill, 0, 0);
        row.Add(label, 1, 0);
        return row;
    }

    // ---------------- table ----------------

    void BuildTable()
    {
        var report = MonthReport.Build(AppState.SelectedMonth);
        _monthLabel.Text = report.Title;
        UpdateDateRow(report);

        var students = report.Students;
        var exercises = report.Exercises;

        if (students.Count == 0)
        {
            _summaryLabel.Text = "No students yet";
            _tableHost.Content = EmptyState(true);
            _leaderboardHost.Content = null;
            return;
        }
        if (exercises.Count == 0)
        {
            _summaryLabel.Text = "No tests yet";
            _tableHost.Content = EmptyState(false);
            _leaderboardHost.Content = null;
            return;
        }

        int allGreenCount = report.AllGreenStudents.Count;
        _summaryLabel.Text = $"{report.TestedCount} of {students.Count} students tested" +
            (allGreenCount > 0 ? $" · 🌟 {allGreenCount} all green" : string.Empty) +
            " · tap a box to enter";

        // Make the score columns fill the screen when there is room; otherwise scroll sideways.
        double pageWidth = Width > 0 ? Width : 360;
        double available = pageWidth - 24 - NameWidth - 4;
        int totalCol = exercises.Count; // the Total column is the last one on the right
        double colWidth = Math.Max(MinScoreWidth, Math.Floor(available / (exercises.Count + 1)));

        // Grid lines are drawn by the 1px gaps between cells (the grid background shows through).
        var names = new Grid { RowSpacing = 1, BackgroundColor = Ui.Line };
        var scores = new Grid { RowSpacing = 1, ColumnSpacing = 1, BackgroundColor = Ui.Line };

        int rowCount = students.Count + 3; // header + average + top score + one row per student
        for (int r = 0; r < rowCount; r++)
        {
            double h = r == 0 ? HeaderHeight : RowHeight;
            names.RowDefinitions.Add(new RowDefinition(new GridLength(h)));
            scores.RowDefinitions.Add(new RowDefinition(new GridLength(h)));
        }
        for (int c = 0; c <= exercises.Count; c++)
        {
            scores.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(colWidth)));
        }

        // Header row
        names.Add(HeaderCell("Student", TextAlignment.Start), 0, 0);
        for (int c = 0; c < exercises.Count; c++)
        {
            scores.Add(HeaderCell(exercises[c].Name, TextAlignment.Center), c, 0);
        }
        scores.Add(HeaderCell("Total", TextAlignment.Center, Ui.Accent), totalCol, 0);

        // Average row
        names.Add(NameCell("Average", Ui.PrimaryLight, Ui.Primary, true), 0, 1);
        for (int c = 0; c < exercises.Count; c++)
        {
            scores.Add(AverageCell(report.StatsFor(exercises[c])), c, 1);
        }
        scores.Add(TotalAverageCell(report.AverageTotal), totalCol, 1);

        // All-time top score row (stays until someone beats it)
        names.Add(NameCell("🏆 Top score (all time)", Ui.RecordBg, Ui.RecordText, true), 0, 2);
        for (int c = 0; c < exercises.Count; c++)
        {
            scores.Add(RecordCell(exercises[c].Name, report.RecordFor(exercises[c])), c, 2);
        }
        scores.Add(RecordCell("Total score", report.TotalRecord), totalCol, 2);

        // Student rows
        for (int i = 0; i < students.Count; i++)
        {
            var student = students[i];
            bool allGreen = report.IsAllGreen(student.Id);
            var rowBg = allGreen ? Ui.StarRowBg : i % 2 == 0 ? Ui.CardBg : Ui.RowAlt;
            int row = i + 3;
            names.Add(allGreen
                ? NameCell("🌟 " + student.Name, rowBg, Ui.GoodText, true)
                : NameCell(student.Name, rowBg, Ui.Ink, false), 0, row);

            for (int c = 0; c < exercises.Count; c++)
            {
                var exercise = exercises[c];
                var record = report.GetScore(student.Id, exercise.Id);
                bool isTopScore = report.IsRecordBox(student.Id, exercise);
                scores.Add(ScoreCell(student, exercise, record, report.StatsFor(exercise), rowBg, isTopScore), c, row);
            }
            scores.Add(TotalCell(student, report, rowBg), totalCol, row);
        }

        var sideScroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            Content = scores,
            BackgroundColor = Ui.CardBg,
        };

        var table = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(NameWidth)),
                new ColumnDefinition(GridLength.Star),
            },
            ColumnSpacing = 1,
            BackgroundColor = Ui.Line,
        };
        table.Add(names, 0, 0);
        table.Add(sideScroll, 1, 0);

        _tableHost.Content = new Border
        {
            StrokeShape = Ui.Round(14),
            Stroke = new SolidColorBrush(Ui.Line),
            StrokeThickness = 1,
            BackgroundColor = Ui.CardBg,
            Padding = new Thickness(0),
            Content = table,
        };

        _leaderboardHost.Content = BuildLeaderboard(report);
    }

    static View HeaderCell(string text, TextAlignment align, Color? background = null)
    {
        var label = Ui.Lbl(text, 13, true, Colors.White);
        label.HorizontalTextAlignment = align;
        label.VerticalTextAlignment = TextAlignment.Center;
        label.LineBreakMode = LineBreakMode.WordWrap;
        label.MaxLines = 2;
        return new ContentView
        {
            BackgroundColor = background ?? Ui.Primary,
            Padding = new Thickness(8, 4),
            Content = label,
        };
    }

    static View NameCell(string text, Color background, Color textColor, bool bold)
    {
        var label = Ui.Lbl(text, 14, bold, textColor);
        label.VerticalTextAlignment = TextAlignment.Center;
        label.LineBreakMode = LineBreakMode.WordWrap;
        label.MaxLines = 2;
        return new ContentView
        {
            BackgroundColor = background,
            Padding = new Thickness(10, 2),
            Content = label,
        };
    }

    static View AverageCell(ExerciseStats stat)
    {
        var main = Ui.Lbl(MonthReport.AverageText(stat), 16, true, Ui.Primary);
        main.HorizontalTextAlignment = TextAlignment.Center;

        var stack = new VerticalStackLayout
        {
            Spacing = 0,
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.Center,
            Children = { main },
        };
        if (stat.RingRowsCount > 0)
        {
            var rr = Ui.Lbl($"+{stat.RingRowsCount} RR", 10.5, false, Ui.Muted);
            rr.HorizontalTextAlignment = TextAlignment.Center;
            stack.Children.Add(rr);
        }

        return new ContentView { BackgroundColor = Ui.PrimaryLight, Content = stack };
    }

    /// <summary>Top score value with the student's name under it. Tap it for the full details.</summary>
    View RecordCell(string testName, RecordEntry? record)
    {
        var value = Ui.Lbl(record == null ? "–" : record.Value.ToString(), 16, true, Ui.RecordText);
        value.HorizontalTextAlignment = TextAlignment.Center;

        var stack = new VerticalStackLayout
        {
            Spacing = 0,
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.Fill,
            Padding = new Thickness(4, 0),
            Children = { value },
        };
        if (record != null)
        {
            // One name, or "Ali +1" when students share the top score (tap to see all names).
            var shortNames = record.Holders.Count > 1
                ? $"{record.Holders[0].StudentName} +{record.Holders.Count - 1}"
                : record.Names;
            var name = Ui.Lbl(shortNames, 10.5, false, Ui.RecordText);
            name.HorizontalTextAlignment = TextAlignment.Center;
            name.LineBreakMode = LineBreakMode.TailTruncation;
            name.MaxLines = 1;
            stack.Children.Add(name);
        }

        var cell = new ContentView { BackgroundColor = Ui.RecordBg, Content = stack };
        if (record != null)
        {
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (s, e) =>
            {
                var who = record.Holders.Count > 1
                    ? $"{record.Value} – shared by {record.Holders.Count} students:"
                    : $"{record.Value} by:";
                await DisplayAlertAsync(
                    $"🏆 {testName} – all-time top",
                    $"{who}\n{MonthReport.HoldersLines(record, true)}\n\nIt stays until someone does more. " +
                    "Anyone who gets the same score is added here too.",
                    "OK");
            };
            cell.GestureRecognizers.Add(tap);
        }
        return cell;
    }

    static View TotalAverageCell(double? averageTotal)
    {
        var label = Ui.Lbl(MonthReport.AverageTotalText(averageTotal), 16, true, Ui.Primary);
        label.HorizontalTextAlignment = TextAlignment.Center;
        label.VerticalTextAlignment = TextAlignment.Center;
        return new ContentView { BackgroundColor = Ui.PrimaryLight, Content = label };
    }

    /// <summary>The student's total this month. Tap it to see how it was added up.</summary>
    View TotalCell(Student student, MonthReport report, Color rowBg)
    {
        var total = report.TotalFor(student.Id);
        var pill = total.HasValue
            ? Ui.Pill(total.Value.ToString(), Ui.PrimaryLight, Ui.Primary, 16)
            : Ui.Pill("–", Colors.Transparent, Ui.EmptyText, 16);
        pill.MinimumWidthRequest = 52;
        pill.HorizontalOptions = LayoutOptions.Center;
        pill.VerticalOptions = LayoutOptions.Center;
        pill.InputTransparent = true;
        if (total.HasValue && report.IsTotalRecordBox(student.Id)) Ui.MarkAsRecord(pill);

        var cell = new Grid { BackgroundColor = rowBg };
        cell.Add(pill);
        if (total.HasValue)
        {
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (s, e) =>
                await DisplayAlertAsync($"{student.Name} – total", report.TotalBreakdown(student), "OK");
            cell.GestureRecognizers.Add(tap);
        }
        return cell;
    }

    // ---------------- leaderboard ----------------

    static View BuildLeaderboard(MonthReport report)
    {
        var stack = new VerticalStackLayout
        {
            Spacing = 6,
            Children =
            {
                Ui.Lbl($"🏅 Leaderboard – {report.Title}", 18, true, Ui.Primary),
                Ui.Lbl("Total = all tests added up. Ring rows count half (30 RR = 15, 31 RR = 15).",
                    12, false, Ui.Muted),
            },
        };

        if (report.Leaderboard.Count == 0)
        {
            stack.Children.Add(Ui.Lbl("No scores yet this month.", 14, false, Ui.Muted));
            return Ui.Card(stack);
        }

        int testCount = report.Exercises.Count;
        for (int i = 0; i < report.Leaderboard.Count; i++)
        {
            var entry = report.Leaderboard[i];

            var medal = Ui.Lbl(entry.Medal, entry.Rank <= 3 ? 22 : 16, true, Ui.Muted);
            medal.HorizontalTextAlignment = TextAlignment.Center;
            medal.VerticalOptions = LayoutOptions.Center;
            medal.WidthRequest = 40;

            var name = Ui.Lbl(entry.Student.Name + (report.IsAllGreen(entry.Student.Id) ? " 🌟" : string.Empty),
                16, entry.Rank <= 3);
            name.LineBreakMode = LineBreakMode.TailTruncation;
            name.MaxLines = 1;
            var nameStack = new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { name } };
            if (entry.TestsDone < testCount)
            {
                nameStack.Children.Add(Ui.Lbl($"{entry.TestsDone} of {testCount} tests", 11.5, false, Ui.Muted));
            }

            var totalPill = Ui.Pill(entry.Total.ToString(), Ui.PrimaryLight, Ui.Primary, 17);
            totalPill.MinimumWidthRequest = 60;
            totalPill.VerticalOptions = LayoutOptions.Center;
            if (report.IsTotalRecordBox(entry.Student.Id)) Ui.MarkAsRecord(totalPill);

            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto),
                },
                ColumnSpacing = 10,
                Padding = new Thickness(6, 6),
                BackgroundColor = i % 2 == 0 ? Ui.CardBg : Ui.RowAlt,
            };
            row.Add(medal, 0, 0);
            row.Add(nameStack, 1, 0);
            row.Add(totalPill, 2, 0);
            stack.Children.Add(row);
        }

        var best = report.TotalRecord;
        if (best != null)
        {
            stack.Children.Add(Ui.Lbl(
                $"🏆 All-time top total: {MonthReport.RecordText(best)}",
                13, true, Ui.RecordText));
        }

        return Ui.Card(stack);
    }

    View ScoreCell(Student student, Exercise exercise, ScoreRecord? record, ExerciseStats stat, Color rowBg, bool isTopScore)
    {
        var level = ScoreRules.GetLevel(record, stat.Average);
        Ui.LevelColors(level, out var fg, out var bg);

        var pill = Ui.Pill(MonthReport.ScoreText(record), bg, fg, record == null ? 16 : 15);
        if (isTopScore) Ui.MarkAsRecord(pill);
        pill.MinimumWidthRequest = 48;
        pill.HorizontalOptions = LayoutOptions.Center;
        pill.VerticalOptions = LayoutOptions.Center;
        pill.InputTransparent = true;

        var cell = new Grid { BackgroundColor = rowBg };
        cell.Add(pill);

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (s, e) => await OpenEditorAsync(student, exercise);
        cell.GestureRecognizers.Add(tap);
        return cell;
    }

    View EmptyState(bool noStudents)
    {
        var title = Ui.Lbl(noStudents ? "No students yet" : "No tests yet", 18, true);
        var message = Ui.Lbl(
            noStudents
                ? "Add your students in the Students tab, then come back here to enter this month's scores."
                : "Add tests (like pull-ups or squats) in the Tests tab.",
            14, false, Ui.Muted);
        var button = Ui.PrimaryBtn(noStudents ? "Go to Students" : "Go to Tests");
        var route = noStudents ? "//students" : "//tests";
        button.Clicked += async (s, e) =>
        {
            try { await Shell.Current.GoToAsync(route); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        };

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children = { title, message, button },
        }, new Thickness(18));
    }

    async Task OpenEditorAsync(Student student, Exercise exercise)
    {
        if (_editorOpen) return;
        _editorOpen = true;
        try
        {
            var students = DataStore.SortedStudents();
            int index = students.FindIndex(s => s.Id == student.Id);
            if (index < 0) return;

            var page = new ScoreEntryPage(students, index, exercise, AppState.SelectedMonth);
            await Navigation.PushAsync(page);
            await page.Closed;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
        finally
        {
            _editorOpen = false;
            BuildTable();
        }
    }
}
