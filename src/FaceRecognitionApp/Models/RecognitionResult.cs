using OpenCvSharp;

namespace FaceRecognitionApp.Models;

/// <summary>
/// Bir görüntü veya kamera karesinin yüz algılama ve tanıma sonucunu kapsüller.
/// </summary>
public sealed class RecognitionResult : IDisposable
{
    private bool _disposed;

    public Mat? AnnotatedFrame { get; init; }
    public IReadOnlyList<DetectedFace> Faces { get; init; } = Array.Empty<DetectedFace>();
    public IReadOnlyList<Mat> CroppedFaces { get; init; } = Array.Empty<Mat>();
    public double ProcessingTimeMs { get; init; }
    public string SourceName { get; init; } = string.Empty;
    public string StatusMessage { get; init; } = string.Empty;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        AnnotatedFrame?.Dispose();
        foreach (var crop in CroppedFaces)
        {
            crop.Dispose();
        }
    }
}
