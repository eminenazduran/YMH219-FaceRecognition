using OpenCvSharp;

namespace FaceRecognitionApp.Interfaces;

/// <summary>
/// Kamera akışını yöneten bileşenler için sözleşme.
/// </summary>
public interface IVideoSource : IDisposable
{
    bool IsRunning { get; }
    int CameraIndex { get; }

    void Start(int cameraIndex);
    void Stop();
    Mat? CaptureFrame();
}
