using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using FaceRecognitionApp.Models;
using OpenCvSharp;

namespace FaceRecognitionApp.UI;

/// <summary>
/// OpenCV karelerini yüksek kaliteli Türkçe etiketli ve modern çerçeveli Bitmap'e dönüştürür.
/// </summary>
public static class FaceOverlayRenderer
{
    public static Bitmap MatToBitmap(Mat frame)
    {
        Cv2.ImEncode(".bmp", frame, out byte[] buffer);
        using var ms = new MemoryStream(buffer);
        using var temp = new Bitmap(ms);
        return new Bitmap(temp);
    }

    public static Bitmap Render(Mat frame, IReadOnlyList<DetectedFace> faces)
    {
        var bitmap = MatToBitmap(frame);
        if (faces.Count == 0)
        {
            return bitmap;
        }

        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        float scaleFactor = Math.Clamp(bitmap.Width / 720f, 0.85f, 1.85f);
        float borderWidth = 2.2f * scaleFactor;
        float cornerLengthFactor = 0.22f;

        using var labelFont = new Font("Segoe UI", 10.5f * scaleFactor, FontStyle.Bold);

        foreach (var face in faces)
        {
            var box = new Rectangle(
                face.BoundingBox.X,
                face.BoundingBox.Y,
                face.BoundingBox.Width,
                face.BoundingBox.Height);

            Color accent = face.IsRecognized ? Theme.Success : Theme.Warning;
            Color softFill = Color.FromArgb(24, accent);

            // Hafif yarı saydam yüz vurgusu
            using (var fillBrush = new SolidBrush(softFill))
            {
                g.FillRectangle(fillBrush, box);
            }

            // İnce tam çerçeve
            using (var framePen = new Pen(Color.FromArgb(180, accent), Math.Max(1.5f, borderWidth * 0.65f)))
            {
                g.DrawRectangle(framePen, box);
            }

            // Modern köşe ayraçları (HUD brackets)
            int cornerLen = Math.Clamp((int)(Math.Min(box.Width, box.Height) * cornerLengthFactor), 12, 34);
            using (var cornerPen = new Pen(accent, borderWidth * 1.45f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                // Sol üst
                g.DrawLine(cornerPen, box.Left, box.Top, box.Left + cornerLen, box.Top);
                g.DrawLine(cornerPen, box.Left, box.Top, box.Left, box.Top + cornerLen);
                // Sağ üst
                g.DrawLine(cornerPen, box.Right, box.Top, box.Right - cornerLen, box.Top);
                g.DrawLine(cornerPen, box.Right, box.Top, box.Right, box.Top + cornerLen);
                // Sol alt
                g.DrawLine(cornerPen, box.Left, box.Bottom, box.Left + cornerLen, box.Bottom);
                g.DrawLine(cornerPen, box.Left, box.Bottom, box.Left, box.Bottom - cornerLen);
                // Sağ alt
                g.DrawLine(cornerPen, box.Right, box.Bottom, box.Right - cornerLen, box.Bottom);
                g.DrawLine(cornerPen, box.Right, box.Bottom, box.Right, box.Bottom - cornerLen);
            }

            // Etiket ve güven skoru rozeti
            string badgeText = face.ConfidencePercent > 0
                ? $"#{face.Index} {face.Label} · %{face.ConfidencePercent:0.0}"
                : $"#{face.Index} {face.Label}";

            var textSize = g.MeasureString(badgeText, labelFont);
            int padX = (int)(10 * scaleFactor);
            int padY = (int)(5 * scaleFactor);
            int pillW = (int)Math.Ceiling(textSize.Width) + padX * 2;
            int pillH = (int)Math.Ceiling(textSize.Height) + padY * 2;

            int pillX = Math.Clamp(box.Left, 6, Math.Max(6, bitmap.Width - pillW - 6));
            int pillY = box.Top - pillH - 6;
            if (pillY < 6)
            {
                pillY = Math.Min(box.Bottom + 6, Math.Max(6, bitmap.Height - pillH - 6));
            }

            var pillRect = new Rectangle(pillX, pillY, pillW, pillH);
            using var pillPath = RoundedPanel.CreateRoundedPath(pillRect, (int)(7 * scaleFactor));
            using var pillBg = new SolidBrush(Color.FromArgb(225, 15, 23, 42));
            using var pillBorder = new Pen(accent, Math.Max(1.2f, 1.4f * scaleFactor));
            using var textBrush = new SolidBrush(Theme.TextPrimary);

            g.FillPath(pillBg, pillPath);
            g.DrawPath(pillBorder, pillPath);
            g.DrawString(badgeText, labelFont, textBrush, pillX + padX, pillY + padY);
        }

        return bitmap;
    }
}
