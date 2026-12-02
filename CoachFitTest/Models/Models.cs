namespace CoachFitTest.Models;

/// <summary>One student in the coach's class.</summary>
public class Student
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
}

/// <summary>One test (exercise), for example "Pull-ups".</summary>
public class Exercise
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;

    /// <summary>When true, students can do ring rows (RR) instead of this exercise.</summary>
    public bool AllowsRingRows { get; set; }
}

/// <summary>One score: how many reps a student did in one test in one month.</summary>
public class ScoreRecord
{
    /// <summary>Month key in the form "yyyy-MM", for example "2026-11".</summary>
    public string Month { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public string ExerciseId { get; set; } = string.Empty;
    public int Value { get; set; }

    /// <summary>True when the student did ring rows instead of pull-ups.</summary>
    public bool IsRingRows { get; set; }
}

/// <summary>Dates for one monthly table.</summary>
public class MonthInfo
{
    /// <summary>Month key in the form "yyyy-MM".</summary>
    public string Month { get; set; } = string.Empty;

    /// <summary>The exact day the test was done (the coach can change it).</summary>
    public DateTime? TestDate { get; set; }

    /// <summary>Date and time a score in this table was last saved.</summary>
    public DateTime? LastSaved { get; set; }
}

/// <summary>One student who reached an all-time top score.</summary>
public class RecordHolder
{
    public string StudentId { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;

    /// <summary>Month the score was made, "yyyy-MM".</summary>
    public string Month { get; set; } = string.Empty;

    /// <summary>Test date of that month.</summary>
    public DateTime? Date { get; set; }
}

/// <summary>
/// The all-time top score of one test (or of the total). It stays until a higher score is saved,
/// and it is kept even if the student is later deleted. When several students reach exactly the
/// same top score, all of them are listed.
/// </summary>
public class RecordEntry
{
    public string ExerciseId { get; set; } = string.Empty;
    public int Value { get; set; }

    /// <summary>Everyone who reached this score (one entry per student, first time only).</summary>
    public List<RecordHolder> Holders { get; set; } = new();

    // Older saved data had only one holder. These are read once and moved into Holders.
    public string StudentId { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string Month { get; set; } = string.Empty;
    public DateTime? Date { get; set; }

    /// <summary>For example "Ali, Ahmed".</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string Names => string.Join(", ", Holders.Select(h => h.StudentName));

    /// <summary>True if this student's score in this month is (one of) the top score(s).</summary>
    public bool HeldBy(string studentId, string month) =>
        Holders.Any(h => h.StudentId == studentId && h.Month == month);
}

/// <summary>Everything the app saves on the phone.</summary>
public class AppData
{
    public List<Student> Students { get; set; } = new();
    public List<Exercise> Exercises { get; set; } = new();
    public List<ScoreRecord> Scores { get; set; } = new();
    public List<MonthInfo> Months { get; set; } = new();
    public List<RecordEntry> Records { get; set; } = new();
    public int TimerMinutes { get; set; } = 1;
    public bool TimerSound { get; set; } = true;
}
