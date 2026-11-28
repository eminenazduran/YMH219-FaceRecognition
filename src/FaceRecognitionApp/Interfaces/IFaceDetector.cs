using OpenCvSharp;

namespace FaceRecognitionApp.Interfaces;

/// <summary>
/// Görüntü kareleri üzerinde yüz bölgesi tespiti yapan bileşenler için sözleşme.
/// </summary>
public interface IFaceDetector : IDisposable
{
    bool IsLoaded { get; }
    string ModelPath { get; }
    IReadOnlyList<Rect> DetectFaces(Mat frame, double scaleFactor = 1.15, int minNeighbors = 5, int minFaceSize = 50);
}
