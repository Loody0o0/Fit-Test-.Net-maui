using System.Globalization;
using CoachFitTest.Models;
using Microsoft.Maui.Devices;

namespace CoachFitTest.Services;

/// <summary>What a received file contains / what was added from it.</summary>
public sealed class ImportSummary
{
    public List<string> Months { get; } = new();
    public int NewStudents { get; set; }
    public int NewTests { get; set; }
    public int Scores { get; set; }
    public int NewScores { get; set; }
    public int SameScores { get; set; }
    public int DifferentScores { get; set; }
    public int TopScoresUpdated { get; set; }
}

/// <summary>Sending and receiving results between phones and PCs (the ".fittest" file).</summary>
public static partial class DataStore
{
    public const string TransferAppName = "CoachFitTest";
    public const int TransferVersion = 1;

    // ---------- send ----------

    /// <summary>Makes a file with all students, all tests, the top scores and the given months.</summary>
    public static TransferFile BuildTransfer(IEnumerable<string> months)
    {
        var studentsById = Data.Students.ToDictionary(s => s.Id);
        var exercisesById = Data.Exercises.ToDictionary(e => e.Id);

        var file = new TransferFile
        {
            App = TransferAppName,
            FormatVersion = TransferVersion,
            ExportedAt = DateTime.Now,
            DeviceName = SafeDeviceName(),
        };

        foreach (var exercise in Data.Exercises)
        {
            file.Exercises.Add(new TransferExercise { Name = exercise.Name, AllowsRingRows = exercise.AllowsRingRows });
        }
        foreach (var student in Data.Students)
        {
            file.Students.Add(new TransferStudent { Name = student.Name });
        }

        foreach (var month in months.Distinct().OrderBy(m => m, StringComparer.Ordinal))
        {
            var info = GetMonthInfo(month);
            var transferMonth = new TransferMonth
            {
                Month = month,
                TestDate = info?.TestDate,
                LastSaved = info?.LastSaved,
            };
            foreach (var score in Data.Scores.Where(r => r.Month == month))
            {
                if (!studentsById.TryGetValue(score.StudentId, out var owner)) continue;
                if (!exercisesById.TryGetValue(score.ExerciseId, out var test)) continue;
                transferMonth.Scores.Add(new TransferScore
                {
                    Student = owner.Name,
                    Test = test.Name,
                    Value = score.Value,
                    IsRingRows = score.IsRingRows,
                });
            }
            file.Months.Add(transferMonth);
        }

        foreach (var record in Data.Records)
        {
            bool isTotal = record.ExerciseId == TotalRecordId;
            string testName = string.Empty;
            if (!isTotal)
            {
                if (!exercisesById.TryGetValue(record.ExerciseId, out var recordTest)) continue;
                testName = recordTest.Name;
            }
            var transferRecord = new TransferRecord
            {
                Test = testName,
                IsTotal = isTotal,
                Value = record.Value,
            };
            foreach (var h in record.Holders)
            {
                transferRecord.Holders.Add(new TransferHolder { Student = h.StudentName, Month = h.Month, Date = h.Date });
            }
            var first = record.Holders.FirstOrDefault();
            if (first != null)
            {
                transferRecord.Student = first.StudentName;
                transferRecord.Month = first.Month;
                transferRecord.Date = first.Date;
            }
            file.Records.Add(transferRecord);
        }
        return file;
    }

    static string SafeDeviceName()
    {
        try { return DeviceInfo.Current.Name ?? string.Empty; }
        catch { return string.Empty; }
    }

    // ---------- receive ----------

    static bool IsValidMonthKey(string? key) =>
        !string.IsNullOrEmpty(key) &&
        DateTime.TryParseExact(key, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    static Student? FindStudentByName(string name) =>
        Data.Students.FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.CurrentCultureIgnoreCase));

    static Exercise? FindExerciseByName(string name) =>
        Data.Exercises.FirstOrDefault(e => string.Equals(e.Name, name, StringComparison.CurrentCultureIgnoreCase));

    /// <summary>Fixes missing lists in a file that was read from disk.</summary>
    static void NormalizeTransfer(TransferFile file)
    {
        file.Exercises ??= new List<TransferExercise>();
        file.Students ??= new List<TransferStudent>();
        file.Months ??= new List<TransferMonth>();
        file.Records ??= new List<TransferRecord>();
        file.Exercises.RemoveAll(e => e == null);
        file.Students.RemoveAll(s => s == null);
        file.Months.RemoveAll(m => m == null);
        file.Records.RemoveAll(r => r == null);
        foreach (var month in file.Months)
        {
            month.Scores ??= new List<TransferScore>();
            month.Scores.RemoveAll(s => s == null);
        }
    }

    /// <summary>Looks at a received file without changing anything.</summary>
    public static ImportSummary PreviewImport(TransferFile file)
    {
        NormalizeTransfer(file);
        var summary = new ImportSummary();
        var newStudents = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
        var newTests = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);

        foreach (var s in file.Students)
        {
            var name = CleanName(s.Name);
            if (name.Length > 0 && FindStudentByName(name) == null) newStudents.Add(name);
        }
        foreach (var e in file.Exercises)
        {
            var name = CleanName(e.Name);
            if (name.Length > 0 && FindExerciseByName(name) == null) newTests.Add(name);
        }

        foreach (var month in file.Months)
        {
            if (!IsValidMonthKey(month.Month)) continue;
            if (!summary.Months.Contains(month.Month)) summary.Months.Add(month.Month);

            foreach (var score in month.Scores)
            {
                var studentName = CleanName(score.Student);
                var testName = CleanName(score.Test);
                if (studentName.Length == 0 || testName.Length == 0) continue;

                var student = FindStudentByName(studentName);
                var test = FindExerciseByName(testName);
                if (student == null) newStudents.Add(studentName);
                if (test == null) newTests.Add(testName);
                summary.Scores++;

                var local = student != null && test != null ? GetScore(month.Month, student.Id, test.Id) : null;
                int value = Math.Clamp(score.Value, 0, 999);
                if (local == null) summary.NewScores++;
                else if (local.Value == value && local.IsRingRows == score.IsRingRows) summary.SameScores++;
                else summary.DifferentScores++;
            }
        }

        summary.NewStudents = newStudents.Count;
        summary.NewTests = newTests.Count;
        return summary;
    }

    /// <summary>
    /// Adds a received file to this device: missing tests and students are added automatically,
    /// then the scores and dates of each month. When a score is different from the one on this
    /// device, useFileWhenDifferent decides which one is kept. Top scores are kept or raised.
    /// </summary>
    public static ImportSummary ImportTransfer(TransferFile file, bool useFileWhenDifferent)
    {
        NormalizeTransfer(file);
        var summary = new ImportSummary();

        // 1. Tests and students (added automatically, matched by name).
        foreach (var e in file.Exercises)
        {
            EnsureExercise(e.Name, e.AllowsRingRows, summary);
        }
        foreach (var s in file.Students)
        {
            EnsureStudent(s.Name, summary);
        }

        // 2. Months: dates and scores.
        foreach (var month in file.Months)
        {
            if (!IsValidMonthKey(month.Month)) continue;
            if (!summary.Months.Contains(month.Month)) summary.Months.Add(month.Month);

            var info = EnsureMonthInfo(month.Month);
            if (month.TestDate.HasValue && (info.TestDate == null || useFileWhenDifferent))
            {
                info.TestDate = month.TestDate.Value.Date;
            }
            if (info.TestDate == null) info.TestDate = DateTime.Today;
            foreach (var holder in Data.Records.SelectMany(r => r.Holders).Where(h => h.Month == month.Month))
            {
                holder.Date = info.TestDate;
            }

            foreach (var score in month.Scores)
            {
                var test = EnsureExercise(score.Test, score.IsRingRows, summary);
                var student = EnsureStudent(score.Student, summary);
                if (test == null || student == null) continue;

                int value = Math.Clamp(score.Value, 0, 999);
                summary.Scores++;

                var local = GetScore(month.Month, student.Id, test.Id);
                if (local != null)
                {
                    if (local.Value == value && local.IsRingRows == score.IsRingRows)
                    {
                        summary.SameScores++;
                        continue;
                    }
                    summary.DifferentScores++;
                    if (!useFileWhenDifferent) continue;
                    local.Value = value;
                    local.IsRingRows = score.IsRingRows;
                }
                else
                {
                    local = new ScoreRecord
                    {
                        Month = month.Month,
                        StudentId = student.Id,
                        ExerciseId = test.Id,
                        Value = value,
                        IsRingRows = score.IsRingRows,
                    };
                    Data.Scores.Add(local);
                    summary.NewScores++;
                }

                UpdateRecordAfterChange(month.Month, student.Id, test.Id, local);
                UpdateTotalRecordAfterChange(month.Month, student.Id);
            }

            info.LastSaved = Later(Later(info.LastSaved, month.LastSaved), DateTime.Now);
        }

        // 3. Top scores from the other device: a higher one replaces ours,
        //    the same score adds the other device's names next to ours.
        foreach (var fileRecord in file.Records)
        {
            string? id = fileRecord.IsTotal
                ? TotalRecordId
                : FindExerciseByName(CleanName(fileRecord.Test))?.Id;
            if (id == null) continue;

            var fileHolders = (fileRecord.Holders ?? new List<TransferHolder>()).Where(h => h != null).ToList();
            if (fileHolders.Count == 0 && CleanName(fileRecord.Student).Length > 0)
            {
                // file from the first version of the app (one name only)
                fileHolders.Add(new TransferHolder { Student = fileRecord.Student, Month = fileRecord.Month, Date = fileRecord.Date });
            }
            if (fileHolders.Count == 0) continue;

            var current = GetRecord(id);
            if (current != null && fileRecord.Value < current.Value) continue;

            RecordEntry target;
            if (current == null || fileRecord.Value > current.Value)
            {
                Data.Records.RemoveAll(r => r.ExerciseId == id);
                target = new RecordEntry { ExerciseId = id, Value = fileRecord.Value };
                Data.Records.Add(target);
            }
            else
            {
                target = current; // same score: add the missing names
            }

            bool added = false;
            foreach (var fh in fileHolders)
            {
                var name = CleanName(fh.Student);
                if (name.Length == 0) continue;
                if (target.Holders.Any(h => string.Equals(h.StudentName, name, StringComparison.CurrentCultureIgnoreCase))) continue;
                var local = FindStudentByName(name);
                target.Holders.Add(new RecordHolder
                {
                    StudentId = local?.Id ?? string.Empty,
                    StudentName = name,
                    Month = fh.Month ?? string.Empty,
                    Date = fh.Date,
                });
                added = true;
            }
            if (target.Holders.Count == 0)
            {
                Data.Records.Remove(target);
                continue;
            }
            SortHolders(target);
            if (added) summary.TopScoresUpdated++;
        }

        Save();
        return summary;
    }

    static DateTime? Later(DateTime? a, DateTime? b)
    {
        if (a == null) return b;
        if (b == null) return a;
        return a.Value >= b.Value ? a : b;
    }

    static Exercise? EnsureExercise(string? rawName, bool allowsRingRows, ImportSummary summary)
    {
        var name = CleanName(rawName);
        if (name.Length == 0) return null;
        var exercise = FindExerciseByName(name);
        if (exercise == null)
        {
            exercise = new Exercise { Name = name, AllowsRingRows = allowsRingRows };
            Data.Exercises.Add(exercise);
            summary.NewTests++;
        }
        else if (allowsRingRows && !exercise.AllowsRingRows)
        {
            exercise.AllowsRingRows = true;
        }
        return exercise;
    }

    static Student? EnsureStudent(string? rawName, ImportSummary summary)
    {
        var name = CleanName(rawName);
        if (name.Length == 0) return null;
        var student = FindStudentByName(name);
        if (student == null)
        {
            student = new Student { Name = name };
            Data.Students.Add(student);
            summary.NewStudents++;
        }
        return student;
    }
}
