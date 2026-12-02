namespace CoachFitTest;

/// <summary>Colors and small helpers so every screen looks the same.</summary>
public static class Ui
{
    public static readonly Color Primary = Color.FromArgb("#0D47A1");
    public static readonly Color PrimaryLight = Color.FromArgb("#E3ECFA");
    public static readonly Color Accent = Color.FromArgb("#FF6D00");
    public static readonly Color Good = Color.FromArgb("#2E7D32");
    public static readonly Color Danger = Color.FromArgb("#C62828");
    public static readonly Color DangerLight = Color.FromArgb("#FDECEC");
    public static readonly Color PageBg = Color.FromArgb("#F2F4F8");
    public static readonly Color CardBg = Colors.White;
    public static readonly Color Ink = Color.FromArgb("#1B1F2A");
    public static readonly Color Muted = Color.FromArgb("#6B7280");
    public static readonly Color Line = Color.FromArgb("#DDE2EA");
    public static readonly Color RowAlt = Color.FromArgb("#F7F9FC");

    // Score colors
    public static readonly Color GoodText = Color.FromArgb("#1B5E20");
    public static readonly Color GoodBg = Color.FromArgb("#C8E6C9");
    public static readonly Color AvgText = Color.FromArgb("#6D5300");
    public static readonly Color AvgBg = Color.FromArgb("#FFEE58");
    public static readonly Color LowText = Color.FromArgb("#B71C1C");
    public static readonly Color LowBg = Color.FromArgb("#FFCDD2");
    public static readonly Color RrText = Color.FromArgb("#37474F");
    public static readonly Color RrBg = Color.FromArgb("#E6E9ED");
    public static readonly Color EmptyText = Color.FromArgb("#B0B7C3");

    // Row of a student who is green in every test
    public static readonly Color StarRowBg = Color.FromArgb("#DDF3E0");

    // All-time top score colors
    public static readonly Color RecordText = Color.FromArgb("#7A5300");
    public static readonly Color RecordBg = Color.FromArgb("#FFF4CC");
    public static readonly Color RecordGold = Color.FromArgb("#E0A100");

    /// <summary>Gives a score pill a gold border (the all-time top score).</summary>
    public static void MarkAsRecord(Border pill)
    {
        pill.Stroke = new SolidColorBrush(RecordGold);
        pill.StrokeThickness = 2.5;
    }

    /// <summary>Text and background color for a score level (green / yellow / red / RR / empty).</summary>
    public static void LevelColors(CoachFitTest.Services.ScoreLevel level, out Color textColor, out Color background)
    {
        switch (level)
        {
            case CoachFitTest.Services.ScoreLevel.Good:
                textColor = GoodText; background = GoodBg; break;
            case CoachFitTest.Services.ScoreLevel.Average:
                textColor = AvgText; background = AvgBg; break;
            case CoachFitTest.Services.ScoreLevel.Low:
                textColor = LowText; background = LowBg; break;
            case CoachFitTest.Services.ScoreLevel.RingRows:
                textColor = RrText; background = RrBg; break;
            default:
                textColor = EmptyText; background = Colors.Transparent; break;
        }
    }

    public static Microsoft.Maui.Controls.Shapes.RoundRectangle Round(double radius) =>
        new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(radius) };

    public static Label Lbl(string text, double size = 15, bool bold = false, Color? color = null) => new Label
    {
        Text = text,
        FontSize = size,
        FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
        TextColor = color ?? Ink,
    };

    public static Button Btn(string text, Color background, Color textColor, double fontSize = 16) => new Button
    {
        Text = text,
        BackgroundColor = background,
        TextColor = textColor,
        FontSize = fontSize,
        FontAttributes = FontAttributes.Bold,
        CornerRadius = 12,
        Padding = new Thickness(14, 10),
        MinimumHeightRequest = 48,
    };

    public static Button PrimaryBtn(string text) => Btn(text, Primary, Colors.White);

    public static Button OutlineBtn(string text, Color color)
    {
        var b = Btn(text, Colors.White, color);
        b.BorderColor = color;
        b.BorderWidth = 1.5;
        return b;
    }

    public static Button IconBtn(string text, Color background, Color textColor) => new Button
    {
        Text = text,
        BackgroundColor = background,
        TextColor = textColor,
        FontSize = 18,
        CornerRadius = 10,
        Padding = new Thickness(0),
        WidthRequest = 46,
        HeightRequest = 42,
        VerticalOptions = LayoutOptions.Center,
    };

    public static Border Card(View content, Thickness? padding = null) => new Border
    {
        Content = content,
        BackgroundColor = CardBg,
        Stroke = new SolidColorBrush(Line),
        StrokeThickness = 1,
        StrokeShape = Round(14),
        Padding = padding ?? new Thickness(14),
    };

    public static Border Pill(string text, Color background, Color textColor, double fontSize = 13)
    {
        var label = Lbl(text, fontSize, true, textColor);
        label.HorizontalTextAlignment = TextAlignment.Center;
        label.VerticalTextAlignment = TextAlignment.Center;
        return new Border
        {
            BackgroundColor = background,
            StrokeThickness = 0,
            StrokeShape = Round(8),
            Padding = new Thickness(8, 3),
            Content = label,
        };
    }

    public static Entry TextEntry(string placeholder) => new Entry
    {
        Placeholder = placeholder,
        FontSize = 17,
        TextColor = Ink,
        PlaceholderColor = Muted,
        ReturnType = ReturnType.Done,
        ClearButtonVisibility = ClearButtonVisibility.WhileEditing,
    };
}
