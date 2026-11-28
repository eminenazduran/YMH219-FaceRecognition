using OpenCvSharp;

namespace FaceRecognitionApp.Interfaces;

/// <summary>
/// Yüz tanıma modelinin eğitimi, tahmini ve kalıcı olarak saklanması için sözleşme.
/// </summary>
public interface IFaceRecognizer : IDisposable
{
    bool IsTrained { get; }
    IReadOnlyDictionary<int, string> Labels { get; }

    void Train(IReadOnlyList<Mat> faceImages, IReadOnlyList<int> labels, IDictionary<int, string> labelMap);
    (string Label, double Distance, double ConfidencePercent, bool IsRecognized) Predict(Mat faceGray, double threshold);
    void SaveModel(string modelPath, string labelsPath);
    bool TryLoadModel(string modelPath, string labelsPath, out string statusMessage);
}
