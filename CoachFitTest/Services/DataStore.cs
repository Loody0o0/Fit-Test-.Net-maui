using System.Globalization;
using System.Text.Json;
using CoachFitTest.Models;
using Microsoft.Maui.Storage;

namespace CoachFitTest.Services;

/// <summary>
/// Loads and saves all app data as one JSON file in the app's private folder.
/// </summary>
public static partial class DataStore
{
    static AppData? _data;

    /// <summary>The default tests the app starts with.</summary>
    public static readonly (string Name, bool RingRows)[] DefaultExercises =
    {
        ("Pull-ups", true),
        ("Push-ups", false),
        ("Sit-ups", false),
        ("Burpees", false),
        ("Squats", false),
    };

    static string FilePath => System.IO.Path.Combine(FileSystem.AppDataDirectory, "coach_data.json");

    public static AppData Data => _data ??= Load();

    static AppData Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                var loaded = JsonSerializer.Deserialize(json, AppJsonContext.Default.AppData);
                if (loaded != null)
                {
                    Normalize(loaded);
                    return loaded;
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            // Keep a copy of the unreadable file so nothing is lost for good.
            try { File.Copy(FilePath, FilePath + ".broken", true); } catch { }
        }

        var data = new AppData();
        foreach (var (name, ringRows) in DefaultExercises)
        {
            data.Exercises.Add(new Exercise { Name = name, AllowsRingRows = ringRows });
        }
        return data;
    }

    static void Normalize(AppData data)
    {
        data.Students ??= new List<Student>();
        data.Exercises ??= new List<Exercise>();
        data.Scores ??= new List<ScoreRecord>();
        data.Months ??= new List<MonthInfo>();
        data.Students.RemoveAll(s => s == null);
        data.Exercises.RemoveAll(e => e == null);
        data.Scores.RemoveAll(r => r == null);
        data.Months.RemoveAll(m => m == null);
        data.Records ??= new List<RecordEntry>();
        data.Records.RemoveAll(r => r == null);
        foreach (var record in data.Records)
        {
            record.Holders ??= new List<RecordHolder>();
            record.Holders.RemoveAll(h => h == null);
            // Older saved data: one holder stored directly on the record.
            if (record.Holders.Count == 0 && record.StudentName.Length > 0)
            {
                record.Holders.Add(new RecordHolder
                {
                    StudentId = record.StudentId,
                    StudentName = record.StudentName,
                    Month = record.Month,
                    Date = record.Date,
                });
            }
            record.StudentId = string.Empty;
            record.StudentName = string.Empty;
            record.Month = string.Empty;
            record.Date = null;
        }
        data.TimerMinutes = Math.Clamp(data.TimerMinutes, 1, 60);

        // Older saved data had no records: work them out from the saved scores.
        foreach (var exercise in data.Exercises)
        {
            if (!data.Records.Any(r => r.ExerciseId == exercise.Id))
            {
                RecomputeRecord(data, exercise.Id);
            }
        }
        if (!data.Records.Any(r => r.ExerciseId == TotalRecordId))
        {
            RecomputeTotalRecord(data);
        }
    }

    public static void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(Data, AppJsonContext.Default.AppData);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, FilePath, true);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    // ---------- helpers ----------

    public static string MonthKey(DateTime month) =>
        month.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    public static string MonthTitleFromKey(string key, string format = "MMM yyyy")
    {
        if (DateTime.TryParseExact(key, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
        {
            return d.ToString(format, CultureInfo.InvariantCulture);
        }
        return key;
    }

    /// <summary>Trims the name and removes double spaces.</summary>
    public static string CleanName(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var parts = raw.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(' ', parts);
    }

    // ---------- students ----------

    /// <summary>All students, always sorted A to Z.</summary>
    public static List<Student> SortedStudents() =>
        Data.Students.OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

    static bool StudentNameTaken(string name, Student? except) =>
        Data.Students.Any(s => !ReferenceEquals(s, except) &&
                               string.Equals(s.Name, name, StringComparison.CurrentCultureIgnoreCase));

    public static bool AddStudent(string rawName)
    {
        var name = CleanName(rawName);
        if (name.Length == 0 || StudentNameTaken(name, null)) return false;
        Data.Students.Add(new Student { Name = name });
        Save();
        return true;
    }

    public static bool RenameStudent(Student student, string rawName)
    {
        var name = CleanName(rawName);
        if (name.Length == 0 || StudentNameTaken(name, student)) return false;
        student.Name = name;
        foreach (var holder in Data.Records.SelectMany(r => r.Holders).Where(h => h.StudentId == student.Id))
        {
            holder.StudentName = name;
        }
        Save();
        return true;
    }

    public static void DeleteStudent(Student student)
    {
        Data.Students.Remove(student);
        Data.Scores.RemoveAll(r => r.StudentId == student.Id);
        Save();
    }

    // ---------- tests (exercises) ----------

    static bool ExerciseNameTaken(string name, Exercise? except) =>
        Data.Exercises.Any(e => !ReferenceEquals(e, except) &&
                                string.Equals(e.Name, name, StringComparison.CurrentCultureIgnoreCase));

    public static bool AddExercise(string rawName, bool allowsRingRows)
    {
        var name = CleanName(rawName);
        if (name.Length == 0 || ExerciseNameTaken(name, null)) return false;
        Data.Exercises.Add(new Exercise { Name = name, AllowsRingRows = allowsRingRows });
        Save();
        return true;
    }

    public static bool RenameExercise(Exercise exercise, string rawName)
    {
        var name = CleanName(rawName);
        if (name.Length == 0 || ExerciseNameTaken(name, exercise)) return false;
        exercise.Name = name;
        Save();
        return true;
    }

    public static void SetRingRows(Exercise exercise, bool allowed)
    {
        exercise.AllowsRingRows = allowed;
        Save();
    }

    public static void DeleteExercise(Exercise exercise)
    {
        Data.Exercises.Remove(exercise);
        Data.Scores.RemoveAll(r => r.ExerciseId == exercise.Id);
        Data.Records.RemoveAll(r => r.ExerciseId == exercise.Id);
        // Totals changed: work out the top total again (holders who were deleted are kept).
        RecomputeTotalRecord(Data);
        Save();
    }

    /// <summary>Adds back any default test that is missing. Returns how many were added.</summary>
    public static int RestoreDefaultExercises()
    {
        int added = 0;
        foreach (var (name, ringRows) in DefaultExercises)
        {
            if (!ExerciseNameTaken(name, null))
            {
                Data.Exercises.Add(new Exercise { Name = name, AllowsRingRows = ringRows });
                added++;
            }
        }
        if (added > 0) Save();
        return added;
    }

    // ---------- scores ----------

    public static ScoreRecord? GetScore(string month, string studentId, string exerciseId) =>
        Data.Scores.FirstOrDefault(r => r.Month == month && r.StudentId == studentId && r.ExerciseId == exerciseId);

    /// <summary>The most recent score for this student and test before the given month.</summary>
    public static ScoreRecord? GetPreviousScore(string month, string studentId, string exerciseId) =>
        Data.Scores
            .Where(r => r.StudentId == studentId && r.ExerciseId == exerciseId &&
                        string.CompareOrdinal(r.Month, month) < 0)
            .OrderByDescending(r => r.Month, StringComparer.Ordinal)
            .FirstOrDefault();

    public static void SetScore(string month, string studentId, string exerciseId, int value, bool isRingRows)
    {
        var record = GetScore(month, studentId, exerciseId);
        if (record == null)
        {
            record = new ScoreRecord { Month = month, StudentId = studentId, ExerciseId = exerciseId };
            Data.Scores.Add(record);
        }
        record.Value = value;
        record.IsRingRows = isRingRows;
        MarkSaved(month);
        UpdateRecordAfterChange(month, studentId, exerciseId, record);
        UpdateTotalRecordAfterChange(month, studentId);
        Save();
    }

    public static void ClearScore(string month, string studentId, string exerciseId)
    {
        Data.Scores.RemoveAll(r => r.Month == month && r.StudentId == studentId && r.ExerciseId == exerciseId);
        EnsureMonthInfo(month).LastSaved = DateTime.Now;
        UpdateRecordAfterChange(month, studentId, exerciseId, null);
        UpdateTotalRecordAfterChange(month, studentId);
        Save();
    }

    // ---------- all-time top scores (records) ----------

    /// <summary>The all-time top score for this test, or null if there is none yet.</summary>
    public static RecordEntry? GetRecord(string exerciseId) =>
        Data.Records.FirstOrDefault(r => r.ExerciseId == exerciseId);

    /// <summary>
    /// A higher score (not ring rows) becomes the new top score; the SAME score adds that student's
    /// name next to the others. If one of the top-score boxes was changed or cleared (to fix a
    /// mistake), the top score is worked out again.
    /// </summary>
    static void UpdateRecordAfterChange(string month, string studentId, string exerciseId, ScoreRecord? newScore)
    {
        var current = GetRecord(exerciseId);
        if (current != null && current.HeldBy(studentId, month))
        {
            RecomputeRecord(Data, exerciseId);
            return;
        }

        if (newScore != null && !newScore.IsRingRows)
        {
            ApplyCandidate(Data, exerciseId, studentId, month, newScore.Value);
        }
    }

    /// <summary>Finds the best score ever saved for this test, with everyone who reached it.</summary>
    static void RecomputeRecord(AppData data, string exerciseId)
    {
        RecomputeFromCandidates(data, exerciseId, data.Scores
            .Where(s => s.ExerciseId == exerciseId && !s.IsRingRows)
            .Select(s => (s.StudentId, s.Month, s.Value)));
    }

    /// <summary>Compares one new result with the top score: higher replaces it, equal is added.</summary>
    static void ApplyCandidate(AppData data, string recordId, string studentId, string month, int value)
    {
        var current = data.Records.FirstOrDefault(r => r.ExerciseId == recordId);
        if (current == null || value > current.Value)
        {
            data.Records.RemoveAll(r => r.ExerciseId == recordId);
            var entry = new RecordEntry { ExerciseId = recordId, Value = value };
            AddHolder(data, entry, studentId, month);
            data.Records.Add(entry);
        }
        else if (value == current.Value)
        {
            AddHolder(data, current, studentId, month); // a tie: both names are shown
            SortHolders(current);
        }
    }

    /// <summary>
    /// Works out a top score from scratch. Holders whose student was deleted can't be checked
    /// again, so they are kept as they are.
    /// </summary>
    static void RecomputeFromCandidates(AppData data, string recordId,
        IEnumerable<(string StudentId, string Month, int Value)> candidates)
    {
        var current = data.Records.FirstOrDefault(r => r.ExerciseId == recordId);
        var studentIds = new HashSet<string>(data.Students.Select(s => s.Id));
        var deletedHolders = current == null
            ? new List<RecordHolder>()
            : current.Holders.Where(h => !studentIds.Contains(h.StudentId)).ToList();

        var list = candidates.Where(c => studentIds.Contains(c.StudentId)).ToList();
        int? top = list.Count > 0 ? list.Max(c => c.Value) : (int?)null;
        if (current != null && deletedHolders.Count > 0 && (top == null || current.Value > top.Value))
        {
            top = current.Value;
        }

        data.Records.RemoveAll(r => r.ExerciseId == recordId);
        if (top == null) return;

        var entry = new RecordEntry { ExerciseId = recordId, Value = top.Value };
        if (current != null && current.Value == top.Value)
        {
            entry.Holders.AddRange(deletedHolders);
        }
        foreach (var c in list.Where(x => x.Value == top.Value).OrderBy(x => x.Month, StringComparer.Ordinal))
        {
            AddHolder(data, entry, c.StudentId, c.Month);
        }
        SortHolders(entry);
        data.Records.Add(entry);
    }

    /// <summary>Adds a student to a top score (once per student: their first time).</summary>
    static void AddHolder(AppData data, RecordEntry entry, string studentId, string month)
    {
        if (entry.Holders.Any(h => h.StudentId == studentId)) return;
        var student = data.Students.FirstOrDefault(s => s.Id == studentId);
        var info = data.Months.FirstOrDefault(m => m.Month == month);
        entry.Holders.Add(new RecordHolder
        {
            StudentId = studentId,
            StudentName = student?.Name ?? "?",
            Month = month,
            Date = info?.TestDate,
        });
    }

    static void SortHolders(RecordEntry entry)
    {
        entry.Holders = entry.Holders
            .OrderBy(h => h.Month, StringComparer.Ordinal)
            .ThenBy(h => h.StudentName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    // ---------- total score ----------

    /// <summary>Id used for the all-time top TOTAL score record.</summary>
    public const string TotalRecordId = "__total__";

    public static RecordEntry? GetTotalRecord() => GetRecord(TotalRecordId);

    /// <summary>
    /// Points a score adds to the total. Ring rows count half, rounded down
    /// (30 RR = 15, 31 RR = 15).
    /// </summary>
    public static int Points(ScoreRecord score) => score.IsRingRows ? score.Value / 2 : score.Value;

    /// <summary>A student's total for one month, or null if they have no scores that month.</summary>
    static int? MonthTotal(AppData data, string month, string studentId)
    {
        var exerciseIds = new HashSet<string>(data.Exercises.Select(e => e.Id));
        var list = data.Scores
            .Where(s => s.Month == month && s.StudentId == studentId && exerciseIds.Contains(s.ExerciseId))
            .ToList();
        if (list.Count == 0) return null;
        return list.Sum(s => Points(s));
    }

    static void UpdateTotalRecordAfterChange(string month, string studentId)
    {
        var current = GetTotalRecord();
        if (current != null && current.HeldBy(studentId, month))
        {
            RecomputeTotalRecord(Data);
            return;
        }

        var total = MonthTotal(Data, month, studentId);
        if (total.HasValue)
        {
            ApplyCandidate(Data, TotalRecordId, studentId, month, total.Value);
        }
    }

    /// <summary>Finds the best monthly total ever, with everyone who reached it.</summary>
    static void RecomputeTotalRecord(AppData data)
    {
        var exerciseIds = new HashSet<string>(data.Exercises.Select(e => e.Id));
        RecomputeFromCandidates(data, TotalRecordId, data.Scores
            .Where(s => exerciseIds.Contains(s.ExerciseId))
            .GroupBy(s => new { s.Month, s.StudentId })
            .Select(g => (g.Key.StudentId, g.Key.Month, g.Sum(s => Points(s)))));
    }

    // ---------- monthly tables (dates) ----------

    public static MonthInfo? GetMonthInfo(string month) =>
        Data.Months.FirstOrDefault(m => m.Month == month);

    static MonthInfo EnsureMonthInfo(string month)
    {
        var info = GetMonthInfo(month);
        if (info == null)
        {
            info = new MonthInfo { Month = month };
            Data.Months.Add(info);
        }
        return info;
    }

    /// <summary>Stamps the table with the save time, and with today's date if no test date is set yet.</summary>
    static void MarkSaved(string month)
    {
        var info = EnsureMonthInfo(month);
        info.LastSaved = DateTime.Now;
        if (info.TestDate == null) info.TestDate = DateTime.Today;
    }

    public static void SetTestDate(string month, DateTime date)
    {
        EnsureMonthInfo(month).TestDate = date.Date;
        foreach (var holder in Data.Records.SelectMany(r => r.Holders).Where(h => h.Month == month))
        {
            holder.Date = date.Date;
        }
        Save();
    }

    public static DateTime MonthFromKey(string key) =>
        DateTime.TryParseExact(key, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d
            : AppState.ThisMonth;

    /// <summary>All months that have at least one saved score, newest first.</summary>
    public static List<string> MonthsWithScores()
    {
        var ids = new HashSet<string>(Data.Students.Select(s => s.Id));
        return Data.Scores
            .Where(r => ids.Contains(r.StudentId))
            .Select(r => r.Month)
            .Distinct()
            .OrderByDescending(m => m, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>How many students have at least one score in this month.</summary>
    public static int CountTested(string month)
    {
        var ids = new HashSet<string>(Data.Students.Select(s => s.Id));
        return Data.Scores
            .Where(r => r.Month == month && ids.Contains(r.StudentId))
            .Select(r => r.StudentId)
            .Distinct()
            .Count();
    }
}
