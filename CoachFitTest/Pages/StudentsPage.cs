using CoachFitTest.Models;
using CoachFitTest.Services;

namespace CoachFitTest.Pages;

/// <summary>Add, rename and delete students. The list is always A to Z.</summary>
public class StudentsPage : BasePage
{
    readonly Entry _nameEntry;
    readonly Label _countLabel;
    readonly VerticalStackLayout _list;

    public StudentsPage()
    {
        Title = "Students";

        _nameEntry = Ui.TextEntry("Student name");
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

        var tip = Ui.Lbl("Tip: add many at once by separating names with commas.", 12, false, Ui.Muted);

        var addCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 6,
            Children = { Ui.Lbl("Add a student", 16, true), addRow, tip },
        });

        _countLabel = Ui.Lbl(string.Empty, 14, true, Ui.Muted);
        _list = new VerticalStackLayout { Spacing = 8 };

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
                Spacing = 8,
                Padding = new Thickness(0, 0, 0, 16),
                Children = { _countLabel, _list },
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
        var students = DataStore.SortedStudents();
        _countLabel.Text = students.Count == 1 ? "1 student (A to Z)" : $"{students.Count} students (A to Z)";
        _list.Children.Clear();

        if (students.Count == 0)
        {
            _list.Children.Add(Ui.Lbl("No students yet. Type a name above and press Add.", 14, false, Ui.Muted));
            return;
        }

        for (int i = 0; i < students.Count; i++)
        {
            _list.Children.Add(Row(students[i], i + 1));
        }
    }

    View Row(Student student, int number)
    {
        var numberLabel = Ui.Lbl($"{number}.", 14, false, Ui.Muted);
        numberLabel.VerticalTextAlignment = TextAlignment.Center;
        numberLabel.MinimumWidthRequest = 26;

        var nameLabel = Ui.Lbl(student.Name, 17, true);
        nameLabel.VerticalTextAlignment = TextAlignment.Center;
        nameLabel.LineBreakMode = LineBreakMode.TailTruncation;

        var renameButton = Ui.IconBtn("✏️", Ui.PrimaryLight, Ui.Primary);
        renameButton.Clicked += async (s, e) => await RenameAsync(student);

        var deleteButton = Ui.IconBtn("🗑️", Ui.DangerLight, Ui.Danger);
        deleteButton.Clicked += async (s, e) => await DeleteAsync(student);

        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
            },
            ColumnSpacing = 8,
        };
        grid.Add(numberLabel, 0, 0);
        grid.Add(nameLabel, 1, 0);
        grid.Add(renameButton, 2, 0);
        grid.Add(deleteButton, 3, 0);

        return Ui.Card(grid, new Thickness(12, 8));
    }

    async Task AddAsync()
    {
        var raw = _nameEntry.Text ?? string.Empty;
        var names = raw.Split(new[] { ',', ';', '،', '\n' },
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (names.Length == 0)
        {
            _nameEntry.Focus();
            return;
        }

        var alreadyThere = new List<string>();
        foreach (var name in names)
        {
            if (!DataStore.AddStudent(name)) alreadyThere.Add(name);
        }

        _nameEntry.Text = string.Empty;
        Rebuild();

        if (alreadyThere.Count > 0)
        {
            await DisplayAlertAsync("Already in the list",
                "These names were already added: " + string.Join(", ", alreadyThere), "OK");
        }
        else
        {
            _nameEntry.Focus();
        }
    }

    async Task RenameAsync(Student student)
    {
        var result = await DisplayPromptAsync("Rename student", "New name:", "Save", "Cancel",
            maxLength: 60, initialValue: student.Name);
        if (string.IsNullOrWhiteSpace(result)) return;

        if (!DataStore.RenameStudent(student, result))
        {
            await DisplayAlertAsync("Name already used", "Another student already has this name.", "OK");
        }
        Rebuild();
    }

    async Task DeleteAsync(Student student)
    {
        int scoreCount = DataStore.Data.Scores.Count(r => r.StudentId == student.Id);
        var message = scoreCount > 0
            ? $"Delete {student.Name}? Their {scoreCount} saved score(s) will also be deleted."
            : $"Delete {student.Name}?";
        if (DataStore.Data.Records.Any(r => r.Holders.Any(h => h.StudentId == student.Id)))
        {
            message += " Their 🏆 all-time top scores are kept.";
        }

        bool confirmed = await DisplayAlertAsync("Delete student", message, "Delete", "Cancel");
        if (!confirmed) return;

        DataStore.DeleteStudent(student);
        Rebuild();
    }
}
