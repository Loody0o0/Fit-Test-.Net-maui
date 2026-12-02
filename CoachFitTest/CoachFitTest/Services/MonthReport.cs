using System.Globalization;
using CoachFitTest.Models;

namespace CoachFitTest.Services;

/// <summary>One line of the month's leaderboard.</summary>
public sealed class LeaderboardEntry
{
    public int Rank { get; set; }
    public Student Student { get; set; } = new();
    public int Total { get; set; }
    public int TestsDone { get; set; }

    /// <summary>🥇 🥈 🥉 for places 1-3, otherwise "4." etc.</summary>
    public string Medal => Rank switch
    {
        1 => "🥇",
        2 => "🥈",
        3 => "🥉",
        _ => Rank + ".",
    };
}

/// <summary>Everything needed to show or share one monthly table.</summary>
public sealed class MonthReport
{
    readonly Dictionary<(string StudentId, string ExerciseId), ScoreRecord> _scores = new();
    readonly Dictionary<string, int> _totals = new();
    readonly Dictionary<string, int> _testsDone = new();
    readonly HashSet<string> _allGreen = new();

    public string Month { get; private set; } = string.Empty;
    public DateTime MonthDate { get; private set; }
    public DateTime? TestDate { get; private set; }
    public DateTime? LastSaved { get; private set; }
    public List<Student> Students { get; private set; } = new();
    public List<Exercise> Exercises { get; private set; } = new();
    public Dictionary<string, ExerciseStats> Stats { get; } = new();
    public int TestedCount { get; private set; }

    /// <summary>Average of all students' totals this month (only students with scores).</summary>
    public double? AverageTotal { get; private set; }

    /// <summary>Students with scores this month, highest total first. Equal totals share a place.</summary>
    public List<LeaderboardEntry> Leaderboard { get; } = new();

    /// <summary>For example "November 2026".</summary>
    public string Title => MonthDate.ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    public static MonthReport Build(DateTime monthDate)
    {
        var month = DataStore.MonthKey(monthDate);
        var info = DataStore.GetMonthInfo(month);

        var report = new MonthReport
        {
            Month = month,
            MonthDate = new DateTime(monthDate.Year, monthDate.Month, 1),
            TestDate = info?.TestDate,
            LastSaved = info?.LastSaved,
            Students = DataStore.SortedStudents(),
            Exercises = DataStore.Data.Exercises.ToList(),
            TestedCount = DataStore.CountTested(month),
        };

        foreach (var exercise in report.Exercises)
        {
            report.Stats[exercise.Id] = ScoreRules.Compute(month, exercise.Id);
        }
        foreach (var record in DataStore.Data.Scores)
        {
            if (record.Month == month) report._scores[(record.StudentId, record.ExerciseId)] = record;
        }

        // Totals: every test added up, ring rows count half (rounded down).
        foreach (var student in report.Students)
        {
            int total = 0;
            int done = 0;
            foreach (var exercise in report.Exercises)
            {
                var score = report.GetScore(student.Id, exercise.Id);
                if (score == null) continue;
                total += DataStore.Points(score);
                done++;
            }
            if (done > 0)
            {
                report._totals[student.Id] = total;
                report._testsDone[student.Id] = done;
            }
        }
        report.AverageTotal = report._totals.Count > 0 ? report._totals.Values.Average() : (double?)null;

        var ordered = report.Students
            .Where(st => report._totals.ContainsKey(st.Id))
            .OrderByDescending(st => report._totals[st.Id])
            .ThenBy(st => st.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        for (int i = 0; i < ordered.Count; i++)
        {
            int total = report._totals[ordered[i].Id];
            int rank = i == 0 || total != report.Leaderboard[i - 1].Total ? i + 1 : report.Leaderboard[i - 1].Rank;
            report.Leaderboard.Add(new LeaderboardEntry
            {
                Rank = rank,
                Student = ordered[i],
                Total = total,
                TestsDone = report._testsDone[ordered[i].Id],
            });
        }
        // Students who are green (above the average) in EVERY test this month.
        // A missing test or ring rows (no color) means not all green.
        if (report.Exercises.Count > 0)
        {
            foreach (var student in report.Students)
            {
                bool allGreen = true;
                foreach (var exercise in report.Exercises)
                {
                    var score = report.GetScore(student.Id, exercise.Id);
                    if (score == null ||
                        ScoreRules.GetLevel(score, report.StatsFor(exercise).Average) != ScoreLevel.Good)
                    {
                        allGreen = false;
                        break;
                    }
                }
                if (allGreen) report._allGreen.Add(student.Id);
            }
        }
        return report;
    }

    /// <summary>True when the student is green in every test this month.</summary>
    public bool IsAllGreen(string studentId) => _allGreen.Contains(studentId);

    /// <summary>Students who are green in every test this month (A to Z).</summary>
    public List<Student> AllGreenStudents => Students.Where(s => _allGreen.Contains(s.Id)).ToList();

    /// <summary>The student's total this month, or null if they have no scores.</summary>
    public int? TotalFor(string studentId) =>
        _totals.TryGetValue(studentId, out var total) ? total : (int?)null;

    /// <summary>The all-time top TOTAL score (from all months), or null.</summary>
    public RecordEntry? TotalRecord => DataStore.GetTotalRecord();

    /// <summary>True when this student's total this month IS the all-time top total.</summary>
    public bool IsTotalRecordBox(string studentId)
    {
        var record = TotalRecord;
        return record != null && record.HeldBy(studentId, Month);
    }

    /// <summary>How the student's total is made, for example "Pull-ups: 30 RR → 15".</summary>
    public string TotalBreakdown(Student student)
    {
        var lines = new List<string>();
        foreach (var exercise in Exercises)
        {
            var score = GetScore(student.Id, exercise.Id);
            if (score == null)
            {
                lines.Add($"{exercise.Name}: –");
            }
            else if (score.IsRingRows)
            {
                lines.Add($"{exercise.Name}: {score.Value} RR → {DataStore.Points(score)} (half)");
            }
            else
            {
                lines.Add($"{exercise.Name}: {score.Value}");
            }
        }
        var total = TotalFor(student.Id);
        lines.Add(string.Empty);
        lines.Add("Total: " + (total.HasValue ? total.Value.ToString(CultureInfo.InvariantCulture) : "–"));
        return string.Join("\n", lines);
    }

    public static string AverageTotalText(double? average) =>
        average.HasValue ? average.Value.ToString("0.0", CultureInfo.InvariantCulture) : "–";

    public ScoreRecord? GetScore(string studentId, string exerciseId) =>
        _scores.TryGetValue((studentId, exerciseId), out var record) ? record : null;

    public bool HasAnyScore(string studentId) =>
        Exercises.Any(e => GetScore(studentId, e.Id) != null);

    public ExerciseStats StatsFor(Exercise exercise) =>
        Stats.TryGetValue(exercise.Id, out var s) ? s : new ExerciseStats();

    /// <summary>The all-time top score for this test (from all months), or null.</summary>
    public RecordEntry? RecordFor(Exercise exercise) => DataStore.GetRecord(exercise.Id);

    /// <summary>True when this student's score in this month IS the all-time top score.</summary>
    public bool IsRecordBox(string studentId, Exercise exercise)
    {
        var record = RecordFor(exercise);
        return record != null && record.HeldBy(studentId, Month);
    }

    /// <summary>For example "36 – Ali (Nov 2026), Ahmed (Dec 2026)".</summary>
    public static string RecordText(RecordEntry? record) =>
        record == null || record.Holders.Count == 0
            ? "–"
            : $"{record.Value} – {HoldersText(record)}";

    /// <summary>For example "Ali (Nov 2026), Ahmed (Dec 2026)".</summary>
    public static string HoldersText(RecordEntry record) =>
        string.Join(", ", record.Holders.Select(h => $"{h.StudentName} ({DataStore.MonthTitleFromKey(h.Month)})"));

    /// <summary>One line per student, for example "Ali – Sun, 29 Nov 2026".</summary>
    public static string HoldersLines(RecordEntry record, bool longDate) =>
        string.Join("\n", record.Holders.Select(h =>
        {
            var when = h.Date.HasValue
                ? (longDate ? FormatDayLong(h.Date.Value) : FormatDay(h.Date.Value))
                : DataStore.MonthTitleFromKey(h.Month, longDate ? "MMMM yyyy" : "MMM yyyy");
            return $"{h.StudentName} – {when}";
        }));

    /// <summary>"12", "9 RR" or "–".</summary>
    public static string ScoreText(ScoreRecord? record)
    {
        if (record == null) return "–";
        var number = record.Value.ToString(CultureInfo.InvariantCulture);
        return record.IsRingRows ? number + " RR" : number;
    }

    public static string AverageText(ExerciseStats stat) =>
        stat.Average.HasValue ? stat.Average.Value.ToString("0.0", CultureInfo.InvariantCulture) : "–";

    /// <summary>For example "Sun, 29 Nov 2026".</summary>
    public static string FormatDay(DateTime date) =>
        date.ToString("ddd, d MMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>For example "Sunday, 29 November 2026".</summary>
    public static string FormatDayLong(DateTime date) =>
        date.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>For example "29 Nov 2026, 11:20 PM".</summary>
    public static string FormatDateTime(DateTime date) =>
        date.ToString("d MMM yyyy, h:mm tt", CultureInfo.InvariantCulture);
}
