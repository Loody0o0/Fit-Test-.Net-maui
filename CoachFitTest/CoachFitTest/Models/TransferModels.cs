namespace CoachFitTest.Models;

// The ".fittest" file used to move results between phones and PCs.
// Students and tests are matched by NAME, because each device has its own ids.

public class TransferFile
{
    /// <summary>Always "CoachFitTest" – used to check the file is ours.</summary>
    public string App { get; set; } = string.Empty;
    public int FormatVersion { get; set; }
    public DateTime ExportedAt { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public List<TransferExercise> Exercises { get; set; } = new();
    public List<TransferStudent> Students { get; set; } = new();
    public List<TransferMonth> Months { get; set; } = new();
    public List<TransferRecord> Records { get; set; } = new();
}

public class TransferExercise
{
    public string Name { get; set; } = string.Empty;
    public bool AllowsRingRows { get; set; }
}

public class TransferStudent
{
    public string Name { get; set; } = string.Empty;
}

public class TransferMonth
{
    /// <summary>"yyyy-MM"</summary>
    public string Month { get; set; } = string.Empty;
    public DateTime? TestDate { get; set; }
    public DateTime? LastSaved { get; set; }
    public List<TransferScore> Scores { get; set; } = new();
}

public class TransferScore
{
    public string Student { get; set; } = string.Empty;
    public string Test { get; set; } = string.Empty;
    public int Value { get; set; }
    public bool IsRingRows { get; set; }
}

public class TransferRecord
{
    /// <summary>Test name (empty for the total record).</summary>
    public string Test { get; set; } = string.Empty;
    public bool IsTotal { get; set; }
    public int Value { get; set; }

    /// <summary>Everyone who reached the top score (several when it is a tie).</summary>
    public List<TransferHolder> Holders { get; set; } = new();

    // First holder again, so files can still be read by the first version of the app.
    public string Student { get; set; } = string.Empty;
    public string Month { get; set; } = string.Empty;
    public DateTime? Date { get; set; }
}

public class TransferHolder
{
    public string Student { get; set; } = string.Empty;
    public string Month { get; set; } = string.Empty;
    public DateTime? Date { get; set; }
}
