using FaceRecognitionApp.Interfaces;
using FaceRecognitionApp.Models;
using OpenCvSharp;

namespace FaceRecognitionApp.Services;

/// <summary>
/// Yerel gönüllü yüz veri setini ve algılanan yüz kayıt klasörünü yöneten sınıf.
/// </summary>
public sealed class DatasetManager
{
    private static readonly string[] SupportedExtensions = { ".png", ".jpg", ".jpeg", ".bmp" };

    public string DatasetDirectory { get; }
    public string DetectedFacesDirectory { get; }

    public DatasetManager(string datasetDirectory, string detectedFacesDirectory)
    {
        DatasetDirectory = datasetDirectory;
        DetectedFacesDirectory = detectedFacesDirectory;
        Directory.CreateDirectory(DatasetDirectory);
        Directory.CreateDirectory(DetectedFacesDirectory);
    }

    /// <summary>
    /// Veri setindeki tüm gönüllü kişi sınıflarını ve örnek sayılarını döndürür.
    /// </summary>
    public IReadOnlyList<PersonSampleInfo> GetDatasetSummary()
    {
        if (!Directory.Exists(DatasetDirectory))
        {
            return Array.Empty<PersonSampleInfo>();
        }

        var directories = Directory.GetDirectories(DatasetDirectory)
            .OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var list = new List<PersonSampleInfo>(directories.Length);
        for (int i = 0; i < directories.Length; i++)
        {
            var dir = directories[i];
            var files = Directory.GetFiles(dir)
                .Where(f => SupportedExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            list.Add(new PersonSampleInfo
            {
                LabelId = i + 1,
                PersonName = Path.GetFileName(dir),
                SampleCount = files.Length,
                SamplePaths = files
            });
        }

        return list;
    }

    /// <summary>
    /// Eğitim için veri setindeki tüm yüz örneklerini yükler.
    /// </summary>
    public (List<Mat> Images, List<int> Labels, Dictionary<int, string> LabelMap) LoadTrainingSamples(
        IFaceDetector? detector = null)
    {
        var summary = GetDatasetSummary();
        var images = new List<Mat>();
        var labels = new List<int>();
        var labelMap = new Dictionary<int, string>();

        foreach (var person in summary)
        {
            if (person.SampleCount == 0)
            {
                continue;
            }

            labelMap[person.LabelId] = person.PersonName;

            foreach (var filePath in person.SamplePaths)
            {
                using var loaded = Cv2.ImRead(filePath, ImreadModes.Color);
                if (loaded.Empty())
                {
                    continue;
                }

                Mat faceMat;
                if (detector != null && detector.IsLoaded)
                {
                    var faces = detector.DetectFaces(loaded, scaleFactor: 1.1, minNeighbors: 4, minFaceSize: 40);
                    if (faces.Count > 0)
                    {
                        var largest = faces.OrderByDescending(r => r.Width * r.Height).First();
                        var safeRect = ClampRect(largest, loaded.Width, loaded.Height);
                        faceMat = new Mat(loaded, safeRect).Clone();
                    }
                    else
                    {
                        faceMat = loaded.Clone();
                    }
                }
                else
                {
                    faceMat = loaded.Clone();
                }

                images.Add(faceMat);
                labels.Add(person.LabelId);
            }
        }

        return (images, labels, labelMap);
    }

    /// <summary>
    /// Kameradan veya görüntüden kırpılmış bir yüz karesini ilgili gönüllü sınıfın klasörüne kaydeder.
    /// </summary>
    public string SaveTrainingSample(string personName, Mat faceCrop)
    {
        var cleanName = SanitizeFileName(personName);
        if (string.IsNullOrWhiteSpace(cleanName))
        {
            throw new ArgumentException("Geçerli bir kişi/etiket adı girilmelidir.");
        }

        var personDir = Path.Combine(DatasetDirectory, cleanName);
        Directory.CreateDirectory(personDir);

        string fileName = $"{cleanName}_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png";
        string fullPath = Path.Combine(personDir, fileName);

        using var resized = new Mat();
        Cv2.Resize(faceCrop, resized, new OpenCvSharp.Size(LbphFaceRecognizerService.StandardFaceSize, LbphFaceRecognizerService.StandardFaceSize));
        Cv2.ImWrite(fullPath, resized);

        return fullPath;
    }

    /// <summary>
    /// Harici bir görüntü dosyasından yüzü kırparak ilgili gönüllü sınıfa eğitim örneği olarak ekler.
    /// </summary>
    public string ImportSampleFromFile(string personName, string sourceImagePath, IFaceDetector detector)
    {
        if (!File.Exists(sourceImagePath))
        {
            throw new FileNotFoundException("Seçilen görüntü dosyası bulunamadı.", sourceImagePath);
        }

        using var image = Cv2.ImRead(sourceImagePath, ImreadModes.Color);
        if (image.Empty())
        {
            throw new InvalidOperationException("Görüntü dosyası okunamadı. Desteklenen bir resim formatı seçin.");
        }

        var faces = detector.DetectFaces(image, scaleFactor: 1.1, minNeighbors: 4, minFaceSize: 40);
        if (faces.Count > 0)
        {
            var largest = faces.OrderByDescending(r => r.Width * r.Height).First();
            var safeRect = ClampRect(largest, image.Width, image.Height);
            using var crop = new Mat(image, safeRect);
            return SaveTrainingSample(personName, crop);
        }

        // Görüntü zaten kırpılmış yüz örneği ise doğrudan ekle
        return SaveTrainingSample(personName, image);
    }

    /// <summary>
    /// Veri setinden bir kişi/etiket klasörünü siler.
    /// </summary>
    public void DeletePerson(string personName)
    {
        var cleanName = SanitizeFileName(personName);
        var personDir = Path.Combine(DatasetDirectory, cleanName);
        if (Directory.Exists(personDir))
        {
            Directory.Delete(personDir, recursive: true);
        }
    }

    /// <summary>
    /// Algılanan yüz kırpmalarını ayrı klasöre (Data/DetectedFaces) kaydeder.
    /// </summary>
    public IReadOnlyList<string> SaveDetectedFaces(
        IReadOnlyList<DetectedFace> faces,
        IReadOnlyList<Mat> croppedFaces)
    {
        Directory.CreateDirectory(DetectedFacesDirectory);
        var savedPaths = new List<string>();
        int count = Math.Min(faces.Count, croppedFaces.Count);

        for (int i = 0; i < count; i++)
        {
            if (croppedFaces[i].Empty())
            {
                continue;
            }

            string labelTag = SanitizeFileName(faces[i].Label);
            if (string.IsNullOrWhiteSpace(labelTag))
            {
                labelTag = "Yuz";
            }

            string fileName = $"{DateTime.Now:yyyyMMdd_HHmmss_fff}_{labelTag}_{i + 1}.png";
            string fullPath = Path.Combine(DetectedFacesDirectory, fileName);
            Cv2.ImWrite(fullPath, croppedFaces[i]);
            savedPaths.Add(fullPath);
        }

        return savedPaths;
    }

    public static Rect ClampRect(Rect rect, int maxWidth, int maxHeight)
    {
        int x = Math.Clamp(rect.X, 0, Math.Max(0, maxWidth - 1));
        int y = Math.Clamp(rect.Y, 0, Math.Max(0, maxHeight - 1));
        int w = Math.Clamp(rect.Width, 1, Math.Max(1, maxWidth - x));
        int h = Math.Clamp(rect.Height, 1, Math.Max(1, maxHeight - y));
        return new Rect(x, y, w, h);
    }

    public static string SanitizeFileName(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var invalidChars = Path.GetInvalidFileNameChars();
        var cleaned = new string(input.Trim().Select(ch => invalidChars.Contains(ch) ? '_' : ch).ToArray());
        return cleaned.Replace(' ', '_');
    }
}
