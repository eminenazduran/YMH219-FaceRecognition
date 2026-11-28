using System.Drawing;

namespace FaceRecognitionApp.UI;

/// <summary>
/// Uygulama genelinde kullanılan modern koyu tema renk paleti ve tipografi sabitleri.
/// </summary>
public static class Theme
{
    public static readonly Color Background = Color.FromArgb(15, 23, 42);        // Slate 900
    public static readonly Color Surface = Color.FromArgb(30, 41, 59);           // Slate 800
    public static readonly Color SurfaceElevated = Color.FromArgb(38, 51, 72);   // Slate 750
    public static readonly Color ViewportBg = Color.FromArgb(10, 15, 28);        // Deep Navy
    public static readonly Color Border = Color.FromArgb(51, 65, 85);            // Slate 700

    public static readonly Color Primary = Color.FromArgb(99, 102, 241);         // Indigo 500
    public static readonly Color PrimaryHover = Color.FromArgb(79, 70, 229);     // Indigo 600
    public static readonly Color Accent = Color.FromArgb(6, 182, 212);           // Cyan 500
    public static readonly Color AccentHover = Color.FromArgb(8, 145, 178);      // Cyan 600

    public static readonly Color Success = Color.FromArgb(16, 185, 129);         // Emerald 500
    public static readonly Color SuccessDark = Color.FromArgb(6, 78, 59);        // Emerald 900
    public static readonly Color Warning = Color.FromArgb(245, 158, 11);         // Amber 500
    public static readonly Color WarningDark = Color.FromArgb(120, 53, 15);      // Amber 900
    public static readonly Color Danger = Color.FromArgb(239, 68, 68);           // Rose 500
    public static readonly Color DangerHover = Color.FromArgb(220, 38, 38);      // Rose 600

    public static readonly Color TextPrimary = Color.FromArgb(248, 250, 252);    // Slate 50
    public static readonly Color TextSecondary = Color.FromArgb(148, 163, 184);  // Slate 400
    public static readonly Color TextMuted = Color.FromArgb(100, 116, 139);      // Slate 500

    public static readonly Font TitleFont = new("Segoe UI", 13.5f, FontStyle.Bold);
    public static readonly Font SubtitleFont = new("Segoe UI", 8.5f, FontStyle.Regular);
    public static readonly Font SectionFont = new("Segoe UI", 9.5f, FontStyle.Bold);
    public static readonly Font BodyFont = new("Segoe UI", 9.0f, FontStyle.Regular);
    public static readonly Font BodyBoldFont = new("Segoe UI", 9.0f, FontStyle.Bold);
    public static readonly Font MetricValueFont = new("Segoe UI", 14.0f, FontStyle.Bold);
    public static readonly Font MetricLabelFont = new("Segoe UI", 8.0f, FontStyle.Regular);
}
