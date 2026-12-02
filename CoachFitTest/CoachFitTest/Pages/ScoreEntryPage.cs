using System.Globalization;
using CoachFitTest.Models;
using CoachFitTest.Services;

namespace CoachFitTest.Pages;

/// <summary>
/// Pop-up screen to type one student's score. "Save &amp; Next" moves to the next
/// student (A to Z) in the same test, so a whole class can be entered quickly.
/// </summary>
public class ScoreEntryPage : BasePage
{
    readonly List<Student> _students;
    readonly Exercise _exercise;
    readonly string _month;
    int _index;
    bool _closing;

    readonly TaskCompletionSource<bool> _closed =
        new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

    readonly Label _counter;
    readonly Label _name;
    readonly Label _lastTest;
    readonly Label _error;
    readonly Entry _entry;
    readonly Switch _rrSwitch;
    readonly View _rrRow;
    readonly Button _nextButton;
    readonly Button _clearButton;

    /// <summary>Finishes when this screen is closed.</summary>
    public Task Closed => _closed.Task;

    public ScoreEntryPage(List<Student> students, int index, Exercise exercise, DateTime month)
    {
        _students = students;
        _index = index;
        _exercise = exercise;
        _month = DataStore.MonthKey(month);

        Title = exercise.Name;
        BackgroundColor = Ui.Primary;
        Shell.SetTabBarIsVisible(this, false);

        // ----- header (blue) -----
        var testTitle = Ui.Lbl(exercise.Name, 22, true, Colors.White);
        var monthTitle = Ui.Lbl(month.ToString("MMMM yyyy", CultureInfo.InvariantCulture), 14, false, Color.FromArgb("#CFE0FF"));
        _counter = Ui.Lbl(string.Empty, 14, true, Colors.White);
        _counter.VerticalOptions = LayoutOptions.Center;

        var closeButton = Ui.IconBtn("✕", Color.FromArgb("#1E5BB8"), Colors.White);
        closeButton.Clicked += async (s, e) => await CloseAsync();

        var header = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
            },
            ColumnSpacing = 10,
            Padding = new Thickness(4, 8, 0, 0),
        };
        header.Add(new VerticalStackLayout { Spacing = 0, Children = { testTitle, monthTitle } }, 0, 0);
        header.Add(_counter, 1, 0);
        header.Add(closeButton, 2, 0);

        // ----- card (white) -----
        _name = Ui.Lbl(string.Empty, 26, true);
        _name.HorizontalTextAlignment = TextAlignment.Center;
        _name.LineBreakMode = LineBreakMode.WordWrap;

        _lastTest = Ui.Lbl(string.Empty, 13, false, Ui.Muted);
        _lastTest.HorizontalTextAlignment = TextAlignment.Center;

        var minus = Ui.Btn("−", Ui.PrimaryLight, Ui.Primary, 26);
        minus.WidthRequest = 64;
        minus.Clicked += (s, e) => Bump(-1);
        var plus = Ui.Btn("+", Ui.PrimaryLight, Ui.Primary, 26);
        plus.WidthRequest = 64;
        plus.Clicked += (s, e) => Bump(1);

        _entry = new Entry
        {
            Keyboard = Keyboard.Numeric,
            FontSize = 40,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.Center,
            Placeholder = "0",
            PlaceholderColor = Ui.EmptyText,
            TextColor = Ui.Ink,
            MaxLength = 3,
            ReturnType = ReturnType.Next,
        };
        _entry.Completed += (s, e) => SaveAndNext();

        var entryRow = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
            },
            ColumnSpacing = 10,
        };
        entryRow.Add(minus, 0, 0);
        entryRow.Add(_entry, 1, 0);
        entryRow.Add(plus, 2, 0);

        _rrSwitch = new Switch { OnColor = Ui.Accent, VerticalOptions = LayoutOptions.Center };
        var rrLabel = Ui.Lbl("Did ring rows (RR) instead of pull-ups", 14, true, Ui.RrText);
        rrLabel.VerticalTextAlignment = TextAlignment.Center;
        rrLabel.VerticalOptions = LayoutOptions.Center;
        var rrGrid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 8,
        };
        rrGrid.Add(rrLabel, 0, 0);
        rrGrid.Add(_rrSwitch, 1, 0);
        _rrRow = new Border
        {
            BackgroundColor = Ui.RrBg,
            StrokeThickness = 0,
            StrokeShape = Ui.Round(10),
            Padding = new Thickness(12, 4),
            Content = rrGrid,
        };

        _error = Ui.Lbl(string.Empty, 13, true, Ui.Danger);
        _error.HorizontalTextAlignment = TextAlignment.Center;
        _error.IsVisible = false;

        var saveButton = Ui.PrimaryBtn("Save");
        saveButton.Clicked += async (s, e) => await SaveAndCloseAsync();
        _nextButton = Ui.Btn("Save & Next ›", Ui.Accent, Colors.White);
        _nextButton.Clicked += (s, e) => SaveAndNext();

        var mainButtons = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 10,
        };
        mainButtons.Add(saveButton, 0, 0);
        mainButtons.Add(_nextButton, 1, 0);

        _clearButton = Ui.OutlineBtn("Clear score", Ui.Danger);
        _clearButton.Clicked += (s, e) => ClearCurrent();
        var skipButton = Ui.OutlineBtn("Skip ›", Ui.Primary);
        skipButton.Clicked += (s, e) => Skip();

        var otherButtons = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 10,
        };
        otherButtons.Add(_clearButton, 0, 0);
        otherButtons.Add(skipButton, 1, 0);

        var card = Ui.Card(new VerticalStackLayout
        {
            Spacing = 12,
            Children = { _name, _lastTest, entryRow, _rrRow, _error, mainButtons, otherButtons },
        }, new Thickness(16));

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(14, 6, 14, 24),
                Spacing = 14,
                Children = { header, card },
            },
        };

        LoadCurrent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        FocusEntry();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _closed.TrySetResult(true);
    }

    protected override bool OnBackButtonPressed()
    {
        _ = CloseAsync();
        return true;
    }

    // ---------------- logic ----------------

    Student Current => _students[_index];

    bool RingRowsVisible => _rrRow.IsVisible;

    void LoadCurrent()
    {
        var student = Current;
        var record = DataStore.GetScore(_month, student.Id, _exercise.Id);
        var previous = DataStore.GetPreviousScore(_month, student.Id, _exercise.Id);

        _counter.Text = $"{_index + 1} / {_students.Count}";
        _name.Text = student.Name;
        _entry.Text = record != null ? record.Value.ToString(CultureInfo.InvariantCulture) : string.Empty;

        _rrRow.IsVisible = _exercise.AllowsRingRows || (record != null && record.IsRingRows);
        // New score: start with the same choice (pull-ups or RR) as the student's last test.
        _rrSwitch.IsToggled = record != null
            ? record.IsRingRows
            : RingRowsVisible && previous != null && previous.IsRingRows;

        _lastTest.Text = previous == null
            ? "No earlier test"
            : $"Last test ({DataStore.MonthTitleFromKey(previous.Month)}): {previous.Value}{(previous.IsRingRows ? " RR" : string.Empty)}";

        _clearButton.IsEnabled = record != null;
        _nextButton.Text = _index < _students.Count - 1 ? "Save & Next ›" : "Save & Finish";
        _error.IsVisible = false;
    }

    void FocusEntry()
    {
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(350), () =>
        {
            try
            {
                _entry.Focus();
                int length = _entry.Text?.Length ?? 0;
                _entry.CursorPosition = 0;
                _entry.SelectionLength = length;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
            }
        });
    }

    /// <summary>Saves the typed score. Returns false if the number is not valid.</summary>
    bool TrySave()
    {
        var text = NormalizeDigits(_entry.Text ?? string.Empty);
        if (text.Length == 0)
        {
            return true; // nothing typed: nothing to save
        }

        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value) || value < 0 || value > 999)
        {
            _error.Text = "Please type a whole number (0 to 999).";
            _error.IsVisible = true;
            return false;
        }

        bool isRingRows = RingRowsVisible && _rrSwitch.IsToggled;
        DataStore.SetScore(_month, Current.Id, _exercise.Id, value, isRingRows);
        return true;
    }

    async Task SaveAndCloseAsync()
    {
        if (TrySave()) await CloseAsync();
    }

    void SaveAndNext()
    {
        if (!TrySave()) return;
        GoNext();
    }

    void Skip() => GoNext();

    void GoNext()
    {
        if (_index < _students.Count - 1)
        {
            _index++;
            LoadCurrent();
            FocusEntry();
        }
        else
        {
            _ = CloseAsync();
        }
    }

    void ClearCurrent()
    {
        DataStore.ClearScore(_month, Current.Id, _exercise.Id);
        _entry.Text = string.Empty;
        _clearButton.IsEnabled = false;
        _error.IsVisible = false;
        FocusEntry();
    }

    void Bump(int delta)
    {
        int value = 0;
        var text = NormalizeDigits(_entry.Text ?? string.Empty);
        if (text.Length > 0) int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        value = Math.Clamp(value + delta, 0, 999);
        _entry.Text = value.ToString(CultureInfo.InvariantCulture);
        _error.IsVisible = false;
    }

    async Task CloseAsync()
    {
        if (_closing) return;
        _closing = true;
        try
        {
            _entry.Unfocus();
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
        _closed.TrySetResult(true);
    }

    /// <summary>Turns Arabic-Indic digits (٠١٢٣...) into 0123... so any keyboard works.</summary>
    static string NormalizeDigits(string input)
    {
        var chars = input.Trim().ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            char c = chars[i];
            if (c >= '٠' && c <= '٩') chars[i] = (char)('0' + (c - '٠'));
            else if (c >= '۰' && c <= '۹') chars[i] = (char)('0' + (c - '۰'));
        }
        return new string(chars);
    }
}
