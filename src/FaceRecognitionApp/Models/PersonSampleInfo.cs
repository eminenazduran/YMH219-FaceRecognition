namespace FaceRecognitionApp.Models;

/// <summary>
/// Yerel eğitim veri setindeki bir gönüllü kişi/sınıf kaydını temsil eder.
/// </summary>
public sealed class PersonSampleInfo
{
    public int LabelId { get; init; }
    public string PersonName { get; init; } = string.Empty;
    public int SampleCount { get; init; }
    public IReadOnlyList<string> SamplePaths { get; init; } = Array.Empty<string>();
}
