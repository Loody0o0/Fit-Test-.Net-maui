using CoachFitTest.Models;

namespace CoachFitTest.Services;

public enum ScoreLevel
{
    Empty,      // no score yet
    Good,       // above the average  -> green
    Average,    // average, or less than 15% below it -> yellow
    Low,        // 15% or more below the average -> red
    RingRows,   // did ring rows instead of pull-ups -> no color
}

public sealed class ExerciseStats
{
    /// <summary>Average of normal scores (ring rows are NOT counted). Null when nobody has a score.</summary>
    public double? Average { get; set; }

    /// <summary>How many normal scores were used for the average.</summary>
    public int Count { get; set; }

    /// <summary>How many students did ring rows instead.</summary>
    public int RingRowsCount { get; set; }
}

public static class ScoreRules
{
    /// <summary>A score at or below 85% of the average (15% lower) is red.</summary>
    public const double LowFactor = 0.85;

    const double Epsilon = 1e-9;

    public static ExerciseStats Compute(string month, string exerciseId)
    {
        var studentIds = new HashSet<string>(DataStore.Data.Students.Select(s => s.Id));
        var records = DataStore.Data.Scores
            .Where(r => r.Month == month && r.ExerciseId == exerciseId && studentIds.Contains(r.StudentId))
            .ToList();

        var normal = records.Where(r => !r.IsRingRows).Select(r => (double)r.Value).ToList();

        return new ExerciseStats
        {
            Average = normal.Count > 0 ? normal.Average() : (double?)null,
            Count = normal.Count,
            RingRowsCount = records.Count(r => r.IsRingRows),
        };
    }

    public static ScoreLevel GetLevel(ScoreRecord? record, double? average)
    {
        if (record == null) return ScoreLevel.Empty;
        if (record.IsRingRows) return ScoreLevel.RingRows;
        if (average == null || average.Value <= 0) return ScoreLevel.Average;

        double avg = average.Value;
        if (record.Value > avg + Epsilon) return ScoreLevel.Good;
        if (record.Value <= avg * LowFactor + Epsilon) return ScoreLevel.Low;
        return ScoreLevel.Average;
    }
}
