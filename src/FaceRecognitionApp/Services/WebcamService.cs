using FaceRecognitionApp.Interfaces;
using OpenCvSharp;

namespace FaceRecognitionApp.Services;

/// <summary>
/// OpenCvSharp VideoCapture ile yerel kamera akışını yöneten servis.
/// </summary>
public sealed class WebcamService : IVideoSource
{
    private VideoCapture? _capture;
    private readonly object _syncRoot = new();
    private bool _disposed;

    public bool IsRunning { get; private set; }
    public int CameraIndex { get; private set; }

    public void Start(int cameraIndex)
    {
        lock (_syncRoot)
        {
            StopInternal();

            VideoCapture? capture = null;
            try
            {
                capture = new VideoCapture(cameraIndex, VideoCaptureAPIs.DSHOW);
                if (!capture.IsOpened())
                {
                    capture.Dispose();
                    capture = new VideoCapture(cameraIndex, VideoCaptureAPIs.ANY);
                }

                if (!capture.IsOpened())
                {
                    capture.Dispose();
                    throw new InvalidOperationException(
                        $"Kamera #{cameraIndex} açılamadı.\n\n" +
                        "Lütfen kameranın bilgisayara bağlı olduğundan, başka bir uygulama tarafından " +
                        "kullanılmadığından ve Windows kamera izinlerinin açık olduğundan emin olun.");
                }

                capture.Set(VideoCaptureProperties.FrameWidth, 960);
                capture.Set(VideoCaptureProperties.FrameHeight, 540);
                capture.Set(VideoCaptureProperties.Fps, 30);

                _capture = capture;
                CameraIndex = cameraIndex;
                IsRunning = true;
            }
            catch
            {
                capture?.Dispose();
                IsRunning = false;
                throw;
            }
        }
    }

    public Mat? CaptureFrame()
    {
        lock (_syncRoot)
        {
            if (!IsRunning || _capture == null || !_capture.IsOpened())
            {
                return null;
            }

            var frame = new Mat();
            if (!_capture.Read(frame) || frame.Empty())
            {
                frame.Dispose();
                return null;
            }

            return frame;
        }
    }

    public void Stop()
    {
        lock (_syncRoot)
        {
            StopInternal();
        }
    }

    private void StopInternal()
    {
        IsRunning = false;
        if (_capture != null)
        {
            try
            {
                _capture.Release();
            }
            catch
            {
                // Kaynak serbest bırakma sırasında oluşan ikincil hataları yut
            }

            _capture.Dispose();
            _capture = null;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
    }
}
