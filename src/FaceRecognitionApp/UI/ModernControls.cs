using System.Drawing;
using System.Drawing.Drawing2D;

namespace FaceRecognitionApp.UI;

/// <summary>
/// Yuvarlatılmış köşeli ve ince kenarlıklı modern kart paneli.
/// </summary>
public class RoundedPanel : Panel
{
    public int CornerRadius { get; set; } = 12;
    public Color FillColor { get; set; } = Theme.Surface;
    public Color BorderColor { get; set; } = Theme.Border;

    public RoundedPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = CreateRoundedPath(rect, CornerRadius);
        using var fillBrush = new SolidBrush(FillColor);
        using var borderPen = new Pen(BorderColor, 1f);

        e.Graphics.FillPath(fillBrush, path);
        e.Graphics.DrawPath(borderPen, path);
    }

    public static GraphicsPath CreateRoundedPath(Rectangle bounds, int radius)
    {
        int diameter = Math.Max(2, radius * 2);
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}

/// <summary>
/// Hover ve basılma durumlarını destekleyen yuvarlatılmış modern buton.
/// </summary>
public class RoundedButton : Button
{
    private bool _isHovered;
    private bool _isPressed;

    public int CornerRadius { get; set; } = 8;
    public Color NormalColor { get; set; } = Theme.Primary;
    public Color HoverColor { get; set; } = Theme.PrimaryHover;
    public Color DisabledColor { get; set; } = Theme.SurfaceElevated;
    public Color BorderColor { get; set; } = Color.Transparent;

    public RoundedButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        Font = Theme.BodyBoldFont;
        ForeColor = Theme.TextPrimary;
        SetStyle(ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _isHovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _isHovered = false;
        _isPressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        base.OnMouseDown(mevent);
        _isPressed = true;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        base.OnMouseUp(mevent);
        _isPressed = false;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        pevent.Graphics.Clear(Parent?.BackColor ?? Theme.Surface);

        Color fill = !Enabled
            ? DisabledColor
            : _isPressed
                ? ControlPaint.Dark(HoverColor, 0.08f)
                : _isHovered
                    ? HoverColor
                    : NormalColor;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = RoundedPanel.CreateRoundedPath(rect, CornerRadius);
        using var brush = new SolidBrush(fill);
        pevent.Graphics.FillPath(brush, path);

        if (BorderColor != Color.Transparent)
        {
            using var pen = new Pen(BorderColor, 1f);
            pevent.Graphics.DrawPath(pen, path);
        }

        TextRenderer.DrawText(
            pevent.Graphics,
            Text,
            Font,
            rect,
            Enabled ? ForeColor : Theme.TextMuted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}

/// <summary>
/// Durum göstergesi (rozet) bileşeni.
/// </summary>
public class StatusPill : Control
{
    public Color PillBackColor { get; set; } = Theme.SurfaceElevated;
    public Color DotColor { get; set; } = Theme.Success;

    public StatusPill()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        ForeColor = Theme.TextPrimary;
        Height = 28;
        Width = 140;
    }

    public void SetState(string text, Color dotColor, Color pillBackColor)
    {
        Text = text;
        DotColor = dotColor;
        PillBackColor = pillBackColor;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? Theme.Background);

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = RoundedPanel.CreateRoundedPath(rect, Height / 2);
        using var bgBrush = new SolidBrush(PillBackColor);
        using var borderPen = new Pen(Color.FromArgb(90, DotColor), 1f);
        e.Graphics.FillPath(bgBrush, path);
        e.Graphics.DrawPath(borderPen, path);

        using var dotBrush = new SolidBrush(DotColor);
        e.Graphics.FillEllipse(dotBrush, 12, (Height - 8) / 2, 8, 8);

        var textRect = new Rectangle(24, 0, Width - 30, Height);
        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            textRect,
            ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}

/// <summary>
/// Koyu tema ile tam uyumlu ListView başlık ve satır çizim yardımcısı.
/// </summary>
public static class DarkListViewHelper
{
    public static void DrawColumnHeader(object? sender, DrawListViewColumnHeaderEventArgs e)
    {
        using var bg = new SolidBrush(Theme.SurfaceElevated);
        using var border = new Pen(Theme.Border, 1f);
        e.Graphics.FillRectangle(bg, e.Bounds);
        e.Graphics.DrawLine(border, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);

        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        flags |= e.Header?.TextAlign == HorizontalAlignment.Right
            ? TextFormatFlags.Right
            : TextFormatFlags.Left;

        var padded = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 12), e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, e.Header?.Text ?? string.Empty, Theme.BodyBoldFont, padded, Theme.TextSecondary, flags);
    }

    public static void DrawSubItem(object? sender, DrawListViewSubItemEventArgs e)
    {
        bool selected = e.Item?.Selected == true;
        Color bgColor = selected
            ? Color.FromArgb(45, 58, 86)
            : (e.ItemIndex % 2 == 0 ? Theme.ViewportBg : Color.FromArgb(15, 22, 39));

        using var bg = new SolidBrush(bgColor);
        e.Graphics.FillRectangle(bg, e.Bounds);

        Color textColor = e.Item?.ForeColor ?? Theme.TextPrimary;
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        flags |= e.Header?.TextAlign == HorizontalAlignment.Right
            ? TextFormatFlags.Right
            : TextFormatFlags.Left;

        var padded = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 12), e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, e.SubItem?.Text ?? string.Empty, Theme.BodyFont, padded, textColor, flags);
    }
}

