namespace FaceRecognitionApp.Models;

/// <summary>
/// Algılama, tanıma ve yerel dosya yolları için uygulama ayarlarını tutar.
/// </summary>
public sealed class AppSettings
{
    public double ScaleFactor { get; set; } = 1.15;
    public int MinNeighbors { get; set; } = 5;
    public int MinFaceSize { get; set; } = 50;
    public double ConfidenceThreshold { get; set; } = 85.0;
    public bool AutoSaveDetectedFaces { get; set; }
    public int CameraIndex { get; set; }

    public string BaseDirectory { get; }
    public string CascadeModelPath => Path.Combine(BaseDirectory, "Models", "haarcascade_frontalface_default.xml");
    public string RecognizerModelPath => Path.Combine(BaseDirectory, "Models", "lbph_model.yml");
    public string LabelsFilePath => Path.Combine(BaseDirectory, "Models", "labels.json");
    public string DatasetDirectory => Path.Combine(BaseDirectory, "Data", "Dataset");
    public string DetectedFacesDirectory => Path.Combine(BaseDirectory, "Data", "DetectedFaces");

    public AppSettings(string? baseDirectory = null)
    {
        BaseDirectory = baseDirectory ?? ResolveProjectRoot();
    }

    /// <summary>
    /// Uygulama bin/Debug/... altından çalıştığında dahi proje kökündeki Models/Data klasörlerini bulur.
    /// </summary>
    private static string ResolveProjectRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        for (int i = 0; i < 6 && current != null; i++)
        {
            if (Directory.Exists(Path.Combine(current.FullName, "Models")) &&
                Directory.Exists(Path.Combine(current.FullName, "Data")))
            {
                return current.FullName;
            }
            current = current.Parent;
        }

        return AppContext.BaseDirectory;
    }
}
