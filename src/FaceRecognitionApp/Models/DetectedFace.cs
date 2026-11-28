using OpenCvSharp;

namespace FaceRecognitionApp.Models;

/// <summary>
/// Tek bir kare içinde algılanan ve tanıma işleminden geçirilen yüz bilgisini temsil eder.
/// </summary>
public sealed class DetectedFace
{
    public int Index { get; init; }
    public Rect BoundingBox { get; init; }
    public string Label { get; init; } = "Bilinmeyen";
    public double RawDistance { get; init; }
    public double ConfidencePercent { get; init; }
    public bool IsRecognized { get; init; }
    public DateTime DetectedAt { get; init; } = DateTime.Now;

    public string StatusText => IsRecognized ? "Tanındı" : "Bilinmeyen";

    public string FormattedConfidence =>
        IsRecognized || ConfidencePercent > 0
            ? $"%{ConfidencePercent:0.0}"
            : "-";
}
