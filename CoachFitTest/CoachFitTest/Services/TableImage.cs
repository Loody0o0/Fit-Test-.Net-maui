using CoachFitTest.Models;

namespace CoachFitTest.Services;

/// <summary>
/// Draws a monthly table as a PNG picture (good for WhatsApp): the table with a Total column,
/// the all-time top scores, the leaderboard and a color key. Works on the phone and on the PC.
/// </summary>
public static class TableImage
{
    const float Pad = 36f;
    const float NameW = 300f;
    const float MinColW = 150f;
    const float HeaderH = 92f;
    const float RowH = 66f;
    const float TitleH = 214f;
    const float SectionGap = 40f;
    const float BoardTitleH = 70f;
    const float BoardRowH = 58f;
    const float BoardFootH = 50f;
    const float RecordsTitleH = 60f;
    const float RecordLineH = 38f;
    const float LegendH = 250f;
    const float MinWidth = 1000f;

    /// <summary>Makes the picture in the given folder. Returns its path, or null if pictures are not supported.</summary>
    public static string? Create(MonthReport report, string folder)
    {
        var students = report.Students;
        var exercises = report.Exercises;
        var board = report.Leaderboard;
        int cols = exercises.Count + 1; // tests + Total

        float colW = MinColW;
        float tableW = NameW + cols * colW;
        if (tableW + 2 * Pad < MinWidth)
        {
            colW = (MinWidth - 2 * Pad - NameW) / cols;
            tableW = NameW + cols * colW;
        }

        float width = tableW + 2 * Pad;
        float tableH = HeaderH + (students.Count + 2) * RowH; // header + average + top score + students
        float boardH = BoardTitleH + Math.Max(1, board.Count) * BoardRowH + BoardFootH;
        float recordsH = RecordsTitleH + (exercises.Count + 1) * RecordLineH + 10f;
        float height = Pad + TitleH + tableH + SectionGap + boardH + SectionGap + recordsH + SectionGap + LegendH + Pad;

        using var p = Painters.Create((int)Math.Ceiling(width), (int)Math.Ceiling(height));
        if (p == null) return null;

        p.Clear(Colors.White);
        float left = Pad;
        float right = Pad + tableW;
        float totalCx = left + NameW + exercises.Count * colW + colW / 2f;

        // ----- title -----
        p.Text(Fit(p, $"Fitness Test – {report.Title}", width - 2 * Pad, 46f, true), left, Pad + 30f, 46f, true, Ui.Primary, false);
        var dateLine = report.TestDate.HasValue
            ? "Test date: " + MonthReport.FormatDayLong(report.TestDate.Value)
            : "Test date: not set";
        p.Text(dateLine, left, Pad + 88f, 30f, true, Ui.Ink, false);
        p.Text($"Students tested: {report.TestedCount} of {students.Count}", left, Pad + 134f, 26f, false, Ui.Muted, false);
        var allGreenNames = report.AllGreenStudents.Select(s => s.Name).ToList();
        if (allGreenNames.Count > 0)
        {
            p.Text(Fit(p, "Green in every test: " + string.Join(", ", allGreenNames), width - 2 * Pad, 26f, true),
                left, Pad + 178f, 26f, true, Ui.GoodText, false);
        }

        // ----- header row -----
        float top = Pad + TitleH;
        p.FillRect(left, top, right, top + HeaderH, Ui.Primary);
        p.FillRect(left + NameW + exercises.Count * colW, top, right, top + HeaderH, Ui.Accent);
        p.Text("Student", left + 18f, top + HeaderH / 2f, 28f, true, Colors.White, false);
        for (int c = 0; c < exercises.Count; c++)
        {
            float cx = left + NameW + c * colW + colW / 2f;
            p.Text(Fit(p, exercises[c].Name, colW - 16f, 26f, true), cx, top + HeaderH / 2f, 26f, true, Colors.White, true);
        }
        p.Text("Total", totalCx, top + HeaderH / 2f, 26f, true, Colors.White, true);

        // ----- average row -----
        float avgTop = top + HeaderH;
        float avgCy = avgTop + RowH / 2f;
        p.FillRect(left, avgTop, right, avgTop + RowH, Ui.PrimaryLight);
        p.Text("Average", left + 18f, avgCy, 28f, true, Ui.Primary, false);
        for (int c = 0; c < exercises.Count; c++)
        {
            var stat = report.StatsFor(exercises[c]);
            float cx = left + NameW + c * colW + colW / 2f;
            if (stat.RingRowsCount > 0)
            {
                p.Text(MonthReport.AverageText(stat), cx, avgCy - 10f, 28f, true, Ui.Primary, true);
                p.Text($"+{stat.RingRowsCount} RR", cx, avgCy + 18f, 18f, false, Ui.Muted, true);
            }
            else
            {
                p.Text(MonthReport.AverageText(stat), cx, avgCy, 28f, true, Ui.Primary, true);
            }
        }
        p.Text(MonthReport.AverageTotalText(report.AverageTotal), totalCx, avgCy, 28f, true, Ui.Primary, true);

        // ----- all-time top score row -----
        float topRow = top + HeaderH + RowH;
        float topCy = topRow + RowH / 2f;
        p.FillRect(left, topRow, right, topRow + RowH, Ui.RecordBg);
        p.Text(Fit(p, "Top score (all time)", NameW - 24f, 26f, true), left + 18f, topCy, 26f, true, Ui.RecordText, false);
        for (int c = 0; c < cols; c++)
        {
            var best = c < exercises.Count ? report.RecordFor(exercises[c]) : report.TotalRecord;
            float cx = left + NameW + c * colW + colW / 2f;
            if (best == null)
            {
                p.Text("–", cx, topCy, 28f, true, Ui.EmptyText, true);
                continue;
            }
            p.Text(best.Value.ToString(), cx, topCy - 10f, 28f, true, Ui.RecordText, true);
            p.Text(ShortNames(p, best, colW - 14f), cx, topCy + 18f, 18f, false, Ui.RecordText, true);
        }

        // ----- student rows -----
        for (int i = 0; i < students.Count; i++)
        {
            var student = students[i];
            float rt = top + HeaderH + (i + 2) * RowH;
            float cy = rt + RowH / 2f;
            bool allGreen = report.IsAllGreen(student.Id);
            if (allGreen)
            {
                // highlighted row: light green with a green bar on the left
                p.FillRect(left, rt, right, rt + RowH, Ui.StarRowBg);
                p.FillRect(left, rt, left + 8f, rt + RowH, Ui.Good);
                p.Text(Fit(p, student.Name, NameW - 30f, 27f, true), left + 18f, cy, 27f, true, Ui.GoodText, false);
            }
            else
            {
                p.FillRect(left, rt, right, rt + RowH, i % 2 == 0 ? Ui.CardBg : Ui.RowAlt);
                p.Text(Fit(p, student.Name, NameW - 30f, 27f, false), left + 18f, cy, 27f, false, Ui.Ink, false);
            }

            for (int c = 0; c < exercises.Count; c++)
            {
                var exercise = exercises[c];
                var record = report.GetScore(student.Id, exercise.Id);
                float cx = left + NameW + c * colW + colW / 2f;

                if (record == null)
                {
                    p.Text("–", cx, cy, 28f, true, Ui.EmptyText, true);
                    continue;
                }

                var level = ScoreRules.GetLevel(record, report.StatsFor(exercise).Average);
                Ui.LevelColors(level, out var fg, out var bg);
                var scoreText = MonthReport.ScoreText(record);
                float pillW = Math.Min(colW - 20f, Math.Max(80f, p.Measure(scoreText, 27f, true) + 36f));
                p.FillRound(cx - pillW / 2f, cy - 22f, cx + pillW / 2f, cy + 22f, 12f, bg);
                if (report.IsRecordBox(student.Id, exercise))
                {
                    p.StrokeRound(cx - pillW / 2f, cy - 22f, cx + pillW / 2f, cy + 22f, 12f, Ui.RecordGold, 4f);
                }
                p.Text(scoreText, cx, cy, 27f, true, fg, true);
            }

            var total = report.TotalFor(student.Id);
            if (total == null)
            {
                p.Text("–", totalCx, cy, 28f, true, Ui.EmptyText, true);
            }
            else
            {
                var totalText = total.Value.ToString();
                float pillW = Math.Min(colW - 20f, Math.Max(84f, p.Measure(totalText, 28f, true) + 36f));
                p.FillRound(totalCx - pillW / 2f, cy - 22f, totalCx + pillW / 2f, cy + 22f, 12f, Ui.PrimaryLight);
                if (report.IsTotalRecordBox(student.Id))
                {
                    p.StrokeRound(totalCx - pillW / 2f, cy - 22f, totalCx + pillW / 2f, cy + 22f, 12f, Ui.RecordGold, 4f);
                }
                p.Text(totalText, totalCx, cy, 28f, true, Ui.Primary, true);
            }
        }

        // ----- grid lines -----
        float bottom = top + tableH;
        for (int r = 2; r <= students.Count + 2; r++)
        {
            float y = top + HeaderH + (r - 1) * RowH;
            p.Line(left, y, right, y, Ui.Line, 2f);
        }
        for (int c = 0; c < cols; c++)
        {
            float x = left + NameW + c * colW;
            p.Line(x, top + HeaderH, x, bottom, Ui.Line, 2f);
        }
        p.StrokeRect(left, top, right, bottom, Ui.Line, 2f);

        // ----- leaderboard -----
        float by = bottom + SectionGap;
        p.Text("Leaderboard (total score)", left, by + BoardTitleH / 2f - 6f, 36f, true, Ui.Primary, false);

        float rowsTop = by + BoardTitleH;
        if (board.Count == 0)
        {
            p.Text("No scores yet this month.", left, rowsTop + BoardRowH / 2f, 26f, false, Ui.Muted, false);
        }
        for (int i = 0; i < board.Count; i++)
        {
            var entry = board[i];
            float rt = rowsTop + i * BoardRowH;
            float cy = rt + BoardRowH / 2f;
            p.FillRect(left, rt, right, rt + BoardRowH, i % 2 == 0 ? Ui.RowAlt : Ui.CardBg);

            // place circle: gold, silver, bronze, then grey
            Color circle = entry.Rank switch
            {
                1 => Color.FromArgb("#F4B400"),
                2 => Color.FromArgb("#AEB6BF"),
                3 => Color.FromArgb("#CD7F32"),
                _ => Ui.Line,
            };
            p.FillCircle(left + 34f, cy, 21f, circle);
            p.Text(entry.Rank.ToString(), left + 34f, cy, 24f, true, entry.Rank <= 3 ? Colors.White : Ui.Ink, true);

            // name (+ "x of y tests" when some tests are missing)
            bool bold = entry.Rank <= 3;
            var nameText = Fit(p, entry.Student.Name, tableW - 330f, 28f, bold);
            p.Text(nameText, left + 72f, cy, 28f, bold, Ui.Ink, false);
            if (entry.TestsDone < exercises.Count)
            {
                float nameW = p.Measure(nameText, 28f, bold);
                p.Text($"({entry.TestsDone} of {exercises.Count} tests)", left + 84f + nameW, cy, 20f, false, Ui.Muted, false);
            }

            // total on the right
            var totalText = entry.Total.ToString();
            float pillW = Math.Max(96f, p.Measure(totalText, 30f, true) + 40f);
            float pillCx = right - 16f - pillW / 2f;
            p.FillRound(pillCx - pillW / 2f, cy - 22f, pillCx + pillW / 2f, cy + 22f, 12f, Ui.PrimaryLight);
            if (report.IsTotalRecordBox(entry.Student.Id))
            {
                p.StrokeRound(pillCx - pillW / 2f, cy - 22f, pillCx + pillW / 2f, cy + 22f, 12f, Ui.RecordGold, 4f);
            }
            p.Text(totalText, pillCx, cy, 30f, true, Ui.Primary, true);
        }

        float footTop = rowsTop + Math.Max(1, board.Count) * BoardRowH;
        p.Text("Total = all tests added up. Ring rows count half (30 RR = 15, 31 RR = 15).",
            left, footTop + 26f, 22f, false, Ui.Muted, false);

        // ----- all-time top scores (every name, also when several students share a top score) -----
        float recTop = by + boardH + SectionGap;
        p.Text("All-time top scores", left, recTop + RecordsTitleH / 2f - 6f, 32f, true, Ui.RecordText, false);
        for (int c = 0; c <= exercises.Count; c++)
        {
            bool isTotal = c == exercises.Count;
            var record = isTotal ? report.TotalRecord : report.RecordFor(exercises[c]);
            var label = isTotal ? "Total score" : exercises[c].Name;
            var line = $"{label}: {MonthReport.RecordText(record)}";
            float y = recTop + RecordsTitleH + c * RecordLineH + RecordLineH / 2f;
            p.Text(Fit(p, line, tableW, 24f, isTotal), left, y, 24f, isTotal, isTotal ? Ui.RecordText : Ui.Ink, false);
        }

        // ----- legend -----
        float ly = recTop + recordsH + SectionGap;
        float half = (width - 2 * Pad) / 2f;
        LegendItem(p, "12", Ui.GoodBg, Ui.GoodText, "Above average", left, ly + 30f, false);
        LegendItem(p, "10", Ui.AvgBg, Ui.AvgText, "Average (to 15% below)", left + half, ly + 30f, false);
        LegendItem(p, "7", Ui.LowBg, Ui.LowText, "15% or more below average", left, ly + 90f, false);
        LegendItem(p, "9 RR", Ui.RrBg, Ui.RrText, "Ring rows (not in average)", left + half, ly + 90f, false);
        LegendItem(p, "36", Ui.GoodBg, Ui.GoodText, "Gold border = all-time top score (best of all months)", left, ly + 150f, true);

        // highlighted-row sample
        p.FillRect(left, ly + 190f, left + 110f, ly + 230f, Ui.StarRowBg);
        p.FillRect(left, ly + 190f, left + 8f, ly + 230f, Ui.Good);
        p.Text("Name", left + 18f, ly + 210f, 22f, true, Ui.GoodText, false);
        p.Text("Highlighted row = green in every test", left + 124f, ly + 210f, 24f, false, Ui.Muted, false);

        Directory.CreateDirectory(folder);
        var path = System.IO.Path.Combine(folder, $"Fitness_Test_{report.Month}.png");
        p.SavePng(path);
        return path;
    }

    static void LegendItem(IPicturePainter p, string sample, Color background, Color textColor,
        string label, float x, float centerY, bool goldBorder)
    {
        float pillW = Math.Max(70f, p.Measure(sample, 24f, true) + 30f);
        p.FillRound(x, centerY - 20f, x + pillW, centerY + 20f, 10f, background);
        if (goldBorder) p.StrokeRound(x, centerY - 20f, x + pillW, centerY + 20f, 10f, Ui.RecordGold, 4f);
        p.Text(sample, x + pillW / 2f, centerY, 24f, true, textColor, true);
        p.Text(label, x + pillW + 14f, centerY, 24f, false, Ui.Muted, false);
    }

    /// <summary>Names of a top score for a small box: "Ali, Omar" or, if too long, "Ali Hassan +1".</summary>
    static string ShortNames(IPicturePainter p, RecordEntry record, float maxWidth)
    {
        var all = record.Names;
        if (p.Measure(all, 18f, false) <= maxWidth || record.Holders.Count <= 1)
        {
            return Fit(p, all, maxWidth, 18f, false);
        }
        var more = $" +{record.Holders.Count - 1}";
        return Fit(p, record.Holders[0].StudentName, maxWidth - p.Measure(more, 18f, false), 18f, false) + more;
    }

    /// <summary>Shortens text with "…" so it fits in maxWidth.</summary>
    static string Fit(IPicturePainter p, string value, float maxWidth, float size, bool bold)
    {
        if (p.Measure(value, size, bold) <= maxWidth) return value;
        var s = value;
        while (s.Length > 1 && p.Measure(s + "…", size, bold) > maxWidth)
        {
            s = s.Substring(0, s.Length - 1);
        }
        return s + "…";
    }
}
