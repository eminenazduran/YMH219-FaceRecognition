using System.Text.Json;
using FaceRecognitionApp.Interfaces;
using OpenCvSharp;
using OpenCvSharp.Face;

namespace FaceRecognitionApp.Services;

/// <summary>
/// OpenCV LBPH (Local Binary Patterns Histograms) algoritması ile yerel yüz tanıma servisi.
/// </summary>
public sealed class LbphFaceRecognizerService : IFaceRecognizer
{
    public const int StandardFaceSize = 200;

    private LBPHFaceRecognizer _recognizer;
    private Dictionary<int, string> _labels = new();
    private bool _disposed;

    public bool IsTrained { get; private set; }
    public IReadOnlyDictionary<int, string> Labels => _labels;

    public LbphFaceRecognizerService()
    {
        _recognizer = LBPHFaceRecognizer.Create(radius: 1, neighbors: 8, gridX: 8, gridY: 8);
    }

    /// <summary>
    /// Yüz bölgesini standart boyuta ve eşitlenmiş gri tona dönüştürür.
    /// </summary>
    public static Mat PreprocessFace(Mat faceImage)
    {
        using var gray = new Mat();
        if (faceImage.Channels() > 1)
        {
            Cv2.CvtColor(faceImage, gray, ColorConversionCodes.BGR2GRAY);
        }
        else
        {
            faceImage.CopyTo(gray);
        }

        var resized = new Mat();
        Cv2.Resize(gray, resized, new OpenCvSharp.Size(StandardFaceSize, StandardFaceSize));
        Cv2.EqualizeHist(resized, resized);
        return resized;
    }

    public void Train(
        IReadOnlyList<Mat> faceImages,
        IReadOnlyList<int> labels,
        IDictionary<int, string> labelMap)
    {
        if (faceImages.Count == 0 || faceImages.Count != labels.Count)
        {
            throw new ArgumentException("Eğitim için en az bir yüz örneği ve eşleşen etiket gereklidir.");
        }

        var processedImages = new List<Mat>(faceImages.Count);
        try
        {
            foreach (var img in faceImages)
            {
                processedImages.Add(PreprocessFace(img));
            }

            _recognizer.Dispose();
            _recognizer = LBPHFaceRecognizer.Create(radius: 1, neighbors: 8, gridX: 8, gridY: 8);
            _recognizer.Train(processedImages, labels);

            _labels = new Dictionary<int, string>(labelMap);
            IsTrained = true;
        }
        finally
        {
            foreach (var mat in processedImages)
            {
                mat.Dispose();
            }
        }
    }

    public (string Label, double Distance, double ConfidencePercent, bool IsRecognized) Predict(
        Mat faceGray,
        double threshold)
    {
        if (!IsTrained || _labels.Count == 0)
        {
            return ("Model Eğitilmedi", 999.0, 0.0, false);
        }

        using var prepared = PreprocessFace(faceGray);
        _recognizer.Predict(prepared, out int predictedLabel, out double distance);

        // LBPH mesafesi düşük oldukça benzerlik yüksektir (0 = birebir eşleşme)
        double confidencePercent = ConvertDistanceToConfidencePercent(distance, threshold);
        bool isRecognized = distance <= threshold && _labels.TryGetValue(predictedLabel, out var name);

        if (isRecognized && _labels.TryGetValue(predictedLabel, out var matchedName))
        {
            return (matchedName, distance, confidencePercent, true);
        }

        return ("Bilinmeyen", distance, confidencePercent, false);
    }

    public void SaveModel(string modelPath, string labelsPath)
    {
        if (!IsTrained)
        {
            throw new InvalidOperationException("Henüz eğitilmemiş bir model kaydedilemez.");
        }

        var modelDir = Path.GetDirectoryName(modelPath);
        if (!string.IsNullOrEmpty(modelDir))
        {
            Directory.CreateDirectory(modelDir);
        }

        _recognizer.Save(modelPath);

        var json = JsonSerializer.Serialize(_labels, new JsonSerializerOptions
        {
            WriteIndented = true
        });
        File.WriteAllText(labelsPath, json);
    }

    public bool TryLoadModel(string modelPath, string labelsPath, out string statusMessage)
    {
        if (!File.Exists(modelPath) || !File.Exists(labelsPath))
        {
            IsTrained = false;
            statusMessage = "Kayıtlı tanıma modeli bulunamadı. Veri setinden otomatik eğitim yapılabilir.";
            return false;
        }

        try
        {
            var json = File.ReadAllText(labelsPath);
            var loadedLabels = JsonSerializer.Deserialize<Dictionary<int, string>>(json);
            if (loadedLabels == null || loadedLabels.Count == 0)
            {
                IsTrained = false;
                statusMessage = "Etiket dosyası boş veya geçersiz.";
                return false;
            }

            _recognizer.Dispose();
            _recognizer = LBPHFaceRecognizer.Create(radius: 1, neighbors: 8, gridX: 8, gridY: 8);
            _recognizer.Read(modelPath);

            _labels = loadedLabels;
            IsTrained = true;
            statusMessage = $"LBPH tanıma modeli yüklendi ({_labels.Count} sınıf).";
            return true;
        }
        catch (Exception ex)
        {
            IsTrained = false;
            statusMessage = $"Tanıma modeli yüklenirken hata oluştu: {ex.Message}";
            return false;
        }
    }

    private static double ConvertDistanceToConfidencePercent(double distance, double threshold)
    {
        if (double.IsNaN(distance) || double.IsInfinity(distance) || distance < 0)
        {
            return 0.0;
        }

        // Mesafe 0 iken %99.5, eşik değerde ~%50, eşik*1.8 üzerinde %0'a yakınsayan sezgisel güven skoru
        double maxScale = Math.Max(threshold * 1.8, 120.0);
        double normalized = Math.Clamp(1.0 - (distance / maxScale), 0.0, 0.995);
        return Math.Round(normalized * 100.0, 1);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _recognizer.Dispose();
    }
}
