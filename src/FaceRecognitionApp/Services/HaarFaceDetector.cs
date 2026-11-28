using FaceRecognitionApp.Interfaces;
using OpenCvSharp;

namespace FaceRecognitionApp.Services;

/// <summary>
/// OpenCV Haar Cascade sınıflandırıcısı kullanarak yüz tespiti yapan servis.
/// </summary>
public sealed class HaarFaceDetector : IFaceDetector
{
    private CascadeClassifier? _classifier;
    private bool _disposed;

    public string ModelPath { get; }
    public bool IsLoaded => _classifier != null && !_classifier.Empty();

    public HaarFaceDetector(string cascadeModelPath)
    {
        ModelPath = cascadeModelPath;
        LoadCascade(cascadeModelPath);
    }

    private void LoadCascade(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"Haar Cascade yüz algılama modeli bulunamadı:\n{path}\n\n" +
                "Lütfen 'Models/haarcascade_frontalface_default.xml' dosyasının mevcut olduğundan emin olun.",
                path);
        }

        _classifier = new CascadeClassifier(path);
        if (_classifier.Empty())
        {
            _classifier.Dispose();
            _classifier = null;
            throw new InvalidOperationException(
                $"Haar Cascade model dosyası yüklenemedi veya bozuk:\n{path}");
        }
    }

    public IReadOnlyList<Rect> DetectFaces(
        Mat frame,
        double scaleFactor = 1.15,
        int minNeighbors = 5,
        int minFaceSize = 50)
    {
        if (!IsLoaded || _classifier == null)
        {
            throw new InvalidOperationException("Yüz algılama modeli yüklü değil.");
        }

        if (frame == null || frame.Empty())
        {
            return Array.Empty<Rect>();
        }

        using var gray = new Mat();
        if (frame.Channels() > 1)
        {
            Cv2.CvtColor(frame, gray, ColorConversionCodes.BGR2GRAY);
        }
        else
        {
            frame.CopyTo(gray);
        }

        Cv2.EqualizeHist(gray, gray);

        int safeMinSize = Math.Max(24, minFaceSize);
        var faces = _classifier.DetectMultiScale(
            image: gray,
            scaleFactor: Math.Clamp(scaleFactor, 1.05, 1.5),
            minNeighbors: Math.Clamp(minNeighbors, 2, 12),
            flags: HaarDetectionTypes.ScaleImage,
            minSize: new OpenCvSharp.Size(safeMinSize, safeMinSize));

        // Birden fazla yüz varsa soldan sağa tutarlı sıralama sağla
        Array.Sort(faces, (a, b) => a.X.CompareTo(b.X));
        return faces;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _classifier?.Dispose();
        _classifier = null;
    }
}
