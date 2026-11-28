using System.Diagnostics;
using FaceRecognitionApp.Interfaces;
using FaceRecognitionApp.Models;
using OpenCvSharp;

namespace FaceRecognitionApp.Services;

/// <summary>
/// Yüz algılama, yüz tanıma ve veri seti bileşenlerini koordine eden ana iş katmanı (Facade).
/// </summary>
public sealed class FaceRecognitionEngine : IDisposable
{
    private readonly IFaceDetector _detector;
    private readonly IFaceRecognizer _recognizer;
    private readonly DatasetManager _datasetManager;
    private DateTime _lastAutoSaveUtc = DateTime.MinValue;
    private bool _disposed;

    public AppSettings Settings { get; }
    public IFaceDetector Detector => _detector;
    public IFaceRecognizer Recognizer => _recognizer;
    public DatasetManager DatasetManager => _datasetManager;

    public FaceRecognitionEngine(
        AppSettings settings,
        IFaceDetector detector,
        IFaceRecognizer recognizer,
        DatasetManager datasetManager)
    {
        Settings = settings;
        _detector = detector;
        _recognizer = recognizer;
        _datasetManager = datasetManager;
    }

    /// <summary>
    /// Kayıtlı LBPH modelini yüklemeye çalışır; yoksa mevcut yerel veri setinden otomatik eğitir.
    /// </summary>
    public string InitializeModel()
    {
        if (_recognizer.TryLoadModel(Settings.RecognizerModelPath, Settings.LabelsFilePath, out var loadStatus))
        {
            return loadStatus;
        }

        var summary = _datasetManager.GetDatasetSummary();
        int totalSamples = summary.Sum(s => s.SampleCount);
        if (totalSamples > 0)
        {
            return TrainAndSaveModel();
        }

        return loadStatus;
    }

    /// <summary>
    /// Yerel veri setindeki tüm gönüllü örneklerle LBPH modelini yeniden eğitir ve diske kaydeder.
    /// </summary>
    public string TrainAndSaveModel()
    {
        var (images, labels, labelMap) = _datasetManager.LoadTrainingSamples(_detector);
        try
        {
            if (images.Count == 0 || labelMap.Count == 0)
            {
                throw new InvalidOperationException(
                    "Eğitim için yerel veri setinde hiç yüz örneği bulunamadı.\n" +
                    "Lütfen 'Eğitim / Veri Ekle' ekranından en az 2 örnek sınıf ekleyin.");
            }

            _recognizer.Train(images, labels, labelMap);
            _recognizer.SaveModel(Settings.RecognizerModelPath, Settings.LabelsFilePath);

            return $"Model başarıyla eğitildi: {labelMap.Count} sınıf, {images.Count} örnek.";
        }
        finally
        {
            foreach (var img in images)
            {
                img.Dispose();
            }
        }
    }

    /// <summary>
    /// Tek bir görüntü veya kamera karesi üzerinde çoklu yüz algılama ve tanıma gerçekleştirir.
    /// </summary>
    public RecognitionResult ProcessFrame(Mat frame, string sourceName, bool allowAutoSave = false)
    {
        if (frame == null || frame.Empty())
        {
            return new RecognitionResult
            {
                SourceName = sourceName,
                StatusMessage = "İşlenecek geçerli görüntü karesi bulunamadı."
            };
        }

        var sw = Stopwatch.StartNew();
        var rects = _detector.DetectFaces(
            frame,
            Settings.ScaleFactor,
            Settings.MinNeighbors,
            Settings.MinFaceSize);

        var detectedFaces = new List<DetectedFace>(rects.Count);
        var croppedFaces = new List<Mat>(rects.Count);
        var annotated = frame.Clone();

        for (int i = 0; i < rects.Count; i++)
        {
            var safeRect = DatasetManager.ClampRect(rects[i], frame.Width, frame.Height);
            var crop = new Mat(frame, safeRect).Clone();
            croppedFaces.Add(crop);

            var prediction = _recognizer.Predict(crop, Settings.ConfidenceThreshold);
            var face = new DetectedFace
            {
                Index = i + 1,
                BoundingBox = safeRect,
                Label = prediction.Label,
                RawDistance = prediction.Distance,
                ConfidencePercent = prediction.ConfidencePercent,
                IsRecognized = prediction.IsRecognized,
                DetectedAt = DateTime.Now
            };
            detectedFaces.Add(face);
        }

        sw.Stop();

        string autoSaveNote = string.Empty;
        if (allowAutoSave && Settings.AutoSaveDetectedFaces && detectedFaces.Count > 0)
        {
            if ((DateTime.UtcNow - _lastAutoSaveUtc).TotalSeconds >= 2.0)
            {
                var saved = _datasetManager.SaveDetectedFaces(detectedFaces, croppedFaces);
                _lastAutoSaveUtc = DateTime.UtcNow;
                autoSaveNote = $" ({saved.Count} yüz kaydedildi)";
            }
        }

        string status = detectedFaces.Count == 0
            ? $"{sourceName}: Yüz algılanmadı ({sw.Elapsed.TotalMilliseconds:0.0} ms)."
            : $"{sourceName}: {detectedFaces.Count} yüz algılandı ({sw.Elapsed.TotalMilliseconds:0.0} ms){autoSaveNote}.";

        return new RecognitionResult
        {
            AnnotatedFrame = annotated,
            Faces = detectedFaces,
            CroppedFaces = croppedFaces,
            ProcessingTimeMs = sw.Elapsed.TotalMilliseconds,
            SourceName = sourceName,
            StatusMessage = status
        };
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _detector.Dispose();
        _recognizer.Dispose();
    }
}
