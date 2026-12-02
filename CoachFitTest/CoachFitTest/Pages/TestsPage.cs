using CoachFitTest.Models;
using CoachFitTest.Services;

namespace CoachFitTest.Pages;

/// <summary>Add, rename and delete tests (exercises). Starts with the 5 default tests.</summary>
public class TestsPage : BasePage
{
    readonly Entry _nameEntry;
    readonly Switch _newRingRowsSwitch;
    readonly VerticalStackLayout _list;

    public TestsPage()
    {
        Title = "Tests";

        _nameEntry = Ui.TextEntry("New test name (e.g. Plank)");
        _nameEntry.Completed += async (s, e) => await AddAsync();

        var addButton = Ui.PrimaryBtn("Add");
        addButton.Clicked += async (s, e) => await AddAsync();

        var addRow = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 8,
        };
        addRow.Add(_nameEntry, 0, 0);
        addRow.Add(addButton, 1, 0);

        _newRingRowsSwitch = new Switch { OnColor = Ui.Accent, VerticalOptions = LayoutOptions.Center };
        var rrLabel = Ui.Lbl("Students may do ring rows (RR) instead", 13, false, Ui.Muted);
        rrLabel.VerticalOptions = LayoutOptions.Center;
        var rrRow = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 8,
        };
        rrRow.Add(rrLabel, 0, 0);
        rrRow.Add(_newRingRowsSwitch, 1, 0);

        var addCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 6,
            Children = { Ui.Lbl("Add a test", 16, true), addRow, rrRow },
        });

        _list = new VerticalStackLayout { Spacing = 8 };

        var restoreButton = Ui.OutlineBtn("Restore default tests", Ui.Primary);
        restoreButton.Clicked += async (s, e) => await RestoreAsync();

        var info = Ui.Lbl(
            "Each test is done for the time set on the Timer tab (1 minute by default). " +
            "Deleting a test also deletes its saved scores.",
            12.5, false, Ui.Muted);

        var root = new Grid
        {
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) },
            RowSpacing = 10,
            Padding = new Thickness(12, 12, 12, 0),
        };
        root.Add(addCard, 0, 0);
        root.Add(new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Spacing = 10,
                Padding = new Thickness(0, 0, 0, 16),
                Children = { _list, restoreButton, info },
            },
        }, 0, 1);
        Content = root;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Rebuild();
    }

    void Rebuild()
    {
        _list.Children.Clear();
        var exercises = DataStore.Data.Exercises;
        if (exercises.Count == 0)
        {
            _list.Children.Add(Ui.Lbl("No tests. Add one above or press \"Restore default tests\".", 14, false, Ui.Muted));
            return;
        }

        for (int i = 0; i < exercises.Count; i++)
        {
            _list.Children.Add(Row(exercises[i], i + 1));
        }
    }

    View Row(Exercise exercise, int number)
    {
        var nameLabel = Ui.Lbl($"{number}. {exercise.Name}", 17, true);
        nameLabel.VerticalTextAlignment = TextAlignment.Center;
        nameLabel.LineBreakMode = LineBreakMode.TailTruncation;

        var renameButton = Ui.IconBtn("✏️", Ui.PrimaryLight, Ui.Primary);
        renameButton.Clicked += async (s, e) => await RenameAsync(exercise);

        var deleteButton = Ui.IconBtn("🗑️", Ui.DangerLight, Ui.Danger);
        deleteButton.Clicked += async (s, e) => await DeleteAsync(exercise);

        var rrLabel = Ui.Lbl("Ring rows (RR) option", 13, false, Ui.Muted);
        rrLabel.VerticalOptions = LayoutOptions.Center;
        var rrSwitch = new Switch
        {
            IsToggled = exercise.AllowsRingRows,
            OnColor = Ui.Accent,
            VerticalOptions = LayoutOptions.Center,
        };
        rrSwitch.Toggled += (s, e) => DataStore.SetRingRows(exercise, e.Value);

        var rrRow = new HorizontalStackLayout { Spacing = 8, Children = { rrLabel, rrSwitch } };

        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
            },
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto) },
            ColumnSpacing = 8,
            RowSpacing = 0,
        };
        grid.Add(nameLabel, 0, 0);
        grid.Add(renameButton, 1, 0);
        grid.Add(deleteButton, 2, 0);
        grid.Add(rrRow, 0, 1);
        Grid.SetColumnSpan(rrRow, 3);

        return Ui.Card(grid, new Thickness(14, 8));
    }

    async Task AddAsync()
    {
        var name = (_nameEntry.Text ?? string.Empty).Trim();
        if (name.Length == 0)
        {
            _nameEntry.Focus();
            return;
        }

        if (!DataStore.AddExercise(name, _newRingRowsSwitch.IsToggled))
        {
            await DisplayAlertAsync("Already added", $"A test called \"{name}\" already exists.", "OK");
            return;
        }

        _nameEntry.Text = string.Empty;
        _newRingRowsSwitch.IsToggled = false;
        _nameEntry.Unfocus();
        Rebuild();
    }

    async Task RenameAsync(Exercise exercise)
    {
        var result = await DisplayPromptAsync("Rename test", "New name:", "Save", "Cancel",
            maxLength: 40, initialValue: exercise.Name);
        if (string.IsNullOrWhiteSpace(result)) return;

        if (!DataStore.RenameExercise(exercise, result))
        {
            await DisplayAlertAsync("Name already used", "Another test already has this name.", "OK");
        }
        Rebuild();
    }

    async Task DeleteAsync(Exercise exercise)
    {
        int scoreCount = DataStore.Data.Scores.Count(r => r.ExerciseId == exercise.Id);
        var message = scoreCount > 0
            ? $"Delete \"{exercise.Name}\"? Its {scoreCount} saved score(s) in all months will also be deleted."
            : $"Delete \"{exercise.Name}\"?";

        bool confirmed = await DisplayAlertAsync("Delete test", message, "Delete", "Cancel");
        if (!confirmed) return;

        DataStore.DeleteExercise(exercise);
        Rebuild();
    }

    async Task RestoreAsync()
    {
        int added = DataStore.RestoreDefaultExercises();
        await DisplayAlertAsync("Default tests",
            added == 0 ? "All default tests are already in the list." : $"Added {added} default test(s).",
            "OK");
        Rebuild();
    }
}
