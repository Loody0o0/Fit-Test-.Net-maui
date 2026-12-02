#if ANDROID
using AG = global::Android.Graphics;
#endif
#if WINDOWS
using SD = System.Drawing;
using SD2 = System.Drawing.Drawing2D;
#endif

namespace CoachFitTest.Services;

/// <summary>
/// Simple drawing commands used to make the shared table picture.
/// Each platform (Android phone, Windows PC) has its own painter.
/// </summary>
public interface IPicturePainter : IDisposable
{
    void Clear(Color color);
    void FillRect(float l, float t, float r, float b, Color color);
    void FillRound(float l, float t, float r, float b, float radius, Color color);
    void StrokeRound(float l, float t, float r, float b, float radius, Color color, float width);
    void StrokeRect(float l, float t, float r, float b, Color color, float width);
    void Line(float x1, float y1, float x2, float y2, Color color, float width);
    void FillCircle(float cx, float cy, float radius, Color color);
    float Measure(string text, float size, bool bold);

    /// <summary>Draws text vertically centered on centerY. center = true: centered on x, otherwise starts at x.</summary>
    void Text(string text, float x, float centerY, float size, bool bold, Color color, bool center);

    void SavePng(string path);
}

public static class Painters
{
    /// <summary>A painter for this device, or null if pictures are not supported here.</summary>
    public static IPicturePainter? Create(int width, int height)
    {
#if ANDROID
        return new AndroidPainter(width, height);
#elif WINDOWS
        return new WindowsPainter(width, height);
#else
        return null;
#endif
    }
}

#if ANDROID
sealed class AndroidPainter : IPicturePainter
{
    readonly AG.Bitmap _bitmap;
    readonly AG.Canvas _canvas;
    readonly AG.Paint _fill;
    readonly AG.Paint _stroke;
    readonly AG.Paint _text;

    public AndroidPainter(int width, int height)
    {
        _bitmap = AG.Bitmap.CreateBitmap(width, height, AG.Bitmap.Config.Argb8888!)!;
        _canvas = new AG.Canvas(_bitmap);
        _fill = new AG.Paint(AG.PaintFlags.AntiAlias);
        _stroke = new AG.Paint(AG.PaintFlags.AntiAlias);
        _stroke.SetStyle(AG.Paint.Style.Stroke);
        _text = new AG.Paint(AG.PaintFlags.AntiAlias);
    }

    static AG.Color C(Color c) =>
        AG.Color.Argb(
            (int)Math.Round(c.Alpha * 255f),
            (int)Math.Round(c.Red * 255f),
            (int)Math.Round(c.Green * 255f),
            (int)Math.Round(c.Blue * 255f));

    public void Clear(Color color) => _canvas.DrawColor(C(color));

    public void FillRect(float l, float t, float r, float b, Color color)
    {
        _fill.Color = C(color);
        _canvas.DrawRect(l, t, r, b, _fill);
    }

    public void FillRound(float l, float t, float r, float b, float radius, Color color)
    {
        _fill.Color = C(color);
        using var rect = new AG.RectF(l, t, r, b);
        _canvas.DrawRoundRect(rect, radius, radius, _fill);
    }

    public void StrokeRound(float l, float t, float r, float b, float radius, Color color, float width)
    {
        _stroke.Color = C(color);
        _stroke.StrokeWidth = width;
        using var rect = new AG.RectF(l, t, r, b);
        _canvas.DrawRoundRect(rect, radius, radius, _stroke);
    }

    public void StrokeRect(float l, float t, float r, float b, Color color, float width)
    {
        _stroke.Color = C(color);
        _stroke.StrokeWidth = width;
        _canvas.DrawRect(l, t, r, b, _stroke);
    }

    public void Line(float x1, float y1, float x2, float y2, Color color, float width)
    {
        _stroke.Color = C(color);
        _stroke.StrokeWidth = width;
        _canvas.DrawLine(x1, y1, x2, y2, _stroke);
    }

    public void FillCircle(float cx, float cy, float radius, Color color)
    {
        _fill.Color = C(color);
        _canvas.DrawCircle(cx, cy, radius, _fill);
    }

    void SetFont(float size, bool bold)
    {
        _text.TextSize = size;
        _text.SetTypeface(bold ? AG.Typeface.DefaultBold : AG.Typeface.Default);
    }

    public float Measure(string text, float size, bool bold)
    {
        SetFont(size, bold);
        return _text.MeasureText(text);
    }

    public void Text(string text, float x, float centerY, float size, bool bold, Color color, bool center)
    {
        SetFont(size, bold);
        _text.Color = C(color);
        _text.TextAlign = center ? AG.Paint.Align.Center : AG.Paint.Align.Left;
        float baseline = centerY - (_text.Descent() + _text.Ascent()) / 2f;
        _canvas.DrawText(text, x, baseline, _text);
    }

    public void SavePng(string path)
    {
        using var stream = File.Create(path);
        _bitmap.Compress(AG.Bitmap.CompressFormat.Png!, 100, stream);
    }

    public void Dispose()
    {
        _text.Dispose();
        _stroke.Dispose();
        _fill.Dispose();
        _canvas.Dispose();
        _bitmap.Recycle();
        _bitmap.Dispose();
    }
}
#endif

#if WINDOWS
sealed class WindowsPainter : IPicturePainter
{
    readonly SD.Bitmap _bitmap;
    readonly SD.Graphics _g;
    readonly Dictionary<(float Size, bool Bold), SD.Font> _fonts = new();
    readonly SD.StringFormat _leftFormat = new SD.StringFormat
    {
        Alignment = SD.StringAlignment.Near,
        LineAlignment = SD.StringAlignment.Center,
    };
    readonly SD.StringFormat _centerFormat = new SD.StringFormat
    {
        Alignment = SD.StringAlignment.Center,
        LineAlignment = SD.StringAlignment.Center,
    };

    public WindowsPainter(int width, int height)
    {
        _bitmap = new SD.Bitmap(width, height);
        _g = SD.Graphics.FromImage(_bitmap);
        _g.SmoothingMode = SD2.SmoothingMode.AntiAlias;
        _g.PixelOffsetMode = SD2.PixelOffsetMode.HighQuality;
        _g.TextRenderingHint = SD.Text.TextRenderingHint.AntiAliasGridFit;
    }

    static SD.Color C(Color c) =>
        SD.Color.FromArgb(
            (int)Math.Round(c.Alpha * 255f),
            (int)Math.Round(c.Red * 255f),
            (int)Math.Round(c.Green * 255f),
            (int)Math.Round(c.Blue * 255f));

    SD.Font Font(float size, bool bold)
    {
        var key = (size, bold);
        if (!_fonts.TryGetValue(key, out var font))
        {
            font = new SD.Font("Segoe UI", size, bold ? SD.FontStyle.Bold : SD.FontStyle.Regular, SD.GraphicsUnit.Pixel);
            _fonts[key] = font;
        }
        return font;
    }

    static SD2.GraphicsPath RoundPath(float l, float t, float r, float b, float radius)
    {
        float d = Math.Min(radius * 2f, Math.Min(r - l, b - t));
        var path = new SD2.GraphicsPath();
        path.AddArc(l, t, d, d, 180f, 90f);
        path.AddArc(r - d, t, d, d, 270f, 90f);
        path.AddArc(r - d, b - d, d, d, 0f, 90f);
        path.AddArc(l, b - d, d, d, 90f, 90f);
        path.CloseFigure();
        return path;
    }

    public void Clear(Color color) => _g.Clear(C(color));

    public void FillRect(float l, float t, float r, float b, Color color)
    {
        using var brush = new SD.SolidBrush(C(color));
        _g.FillRectangle(brush, l, t, r - l, b - t);
    }

    public void FillRound(float l, float t, float r, float b, float radius, Color color)
    {
        using var brush = new SD.SolidBrush(C(color));
        using var path = RoundPath(l, t, r, b, radius);
        _g.FillPath(brush, path);
    }

    public void StrokeRound(float l, float t, float r, float b, float radius, Color color, float width)
    {
        using var pen = new SD.Pen(C(color), width);
        using var path = RoundPath(l, t, r, b, radius);
        _g.DrawPath(pen, path);
    }

    public void StrokeRect(float l, float t, float r, float b, Color color, float width)
    {
        using var pen = new SD.Pen(C(color), width);
        _g.DrawRectangle(pen, l, t, r - l, b - t);
    }

    public void Line(float x1, float y1, float x2, float y2, Color color, float width)
    {
        using var pen = new SD.Pen(C(color), width);
        _g.DrawLine(pen, x1, y1, x2, y2);
    }

    public void FillCircle(float cx, float cy, float radius, Color color)
    {
        using var brush = new SD.SolidBrush(C(color));
        _g.FillEllipse(brush, cx - radius, cy - radius, radius * 2f, radius * 2f);
    }

    public float Measure(string text, float size, bool bold) =>
        _g.MeasureString(text, Font(size, bold), SD.PointF.Empty, SD.StringFormat.GenericTypographic).Width;

    public void Text(string text, float x, float centerY, float size, bool bold, Color color, bool center)
    {
        using var brush = new SD.SolidBrush(C(color));
        _g.DrawString(text, Font(size, bold), brush, new SD.PointF(x, centerY), center ? _centerFormat : _leftFormat);
    }

    public void SavePng(string path) => _bitmap.Save(path, SD.Imaging.ImageFormat.Png);

    public void Dispose()
    {
        foreach (var font in _fonts.Values) font.Dispose();
        _leftFormat.Dispose();
        _centerFormat.Dispose();
        _g.Dispose();
        _bitmap.Dispose();
    }
}
#endif
