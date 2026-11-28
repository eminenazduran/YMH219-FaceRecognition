# YMH219-FaceRecognition — OpenCV ile Yüz Algılama ve Tanıma

**Nesne Tabanlı Programlama (YMH 219)** dersi kapsamında C#, .NET ve Windows Forms kullanılarak geliştirilmiş, **OpenCvSharp4** tabanlı yerel yüz algılama ve tanıma masaüstü uygulamasıdır.

Uygulama; yerel kamera akışından veya seçilen görüntü dosyalarından **Haar Cascade** ile yüz bölgelerini tespit eder, **LBPH (Local Binary Patterns Histograms)** algoritması ile yerel gönüllü örnek kümesi üzerinde tanıma/etiketleme yapar ve sonuçları güven skorlarıyla birlikte modern koyu temalı bir arayüzde sunar.

---

## Öğrenci Bilgileri

| Bilgi | Değer |
| :--- | :--- |
| **Ad Soyad** | Emine Naz Duran |
| **Öğrenci Numarası** | 235541093 |
| **Ders** | Nesne Tabanlı Programlama (YMH 219) |
| **Ödev** | 7. Ödev — OpenCV ile Yüz Algılama ve Tanıma |
| **Önerilen Depo Adı** | `YMH219-FaceRecognition` |

---

## Kısa Ekran Kaydı (Demo)

![Uygulama Kısa Ekran Kaydı](docs/media/demo_kayit.gif)

---

## Ekran Görüntüleri

### 1. Ana Ekran (Hazır Durumu)
![Ana Ekran Hazır Durumu](docs/media/01_ana_ekran_hazir.png)

### 2. Birden Fazla Yüzü Aynı Karede Algılama ve Tanıma
![Çoklu Yüz Algılama ve Tanıma](docs/media/02_coklu_yuz_tanima.png)

### 3. Tekli Görüntü Analizi ve Güven Skoru Gösterimi
![Tekli Yüz Analizi](docs/media/03_tekli_yuz_analizi.png)

### 4. Eğitim ve Yerel Veri Seti Yönetimi Ekranı
![Eğitim ve Veri Seti Ekranı](docs/media/04_egitim_veri_ekrani.png)

---

## Kullanılan Teknolojiler ve NuGet Paketleri

- **Programlama Dili:** C# 12
- **Platform / Çatı:** .NET 8.0 (`net8.0-windows`) · Windows Forms (WinForms)
- **Görüntü İşleme & Bilgisayarlı Görü:** [`OpenCvSharp4.Windows`](https://www.nuget.org/packages/OpenCvSharp4.Windows/) (`v4.10.0.20241108`)
- **Yüz Algılama Modeli:** OpenCV `haarcascade_frontalface_default.xml` (Haar Cascade Classifier)
- **Yüz Tanıma Algoritması:** OpenCV `LBPHFaceRecognizer` (Local Binary Patterns Histograms)
- **Veri Serileştirme:** `System.Text.Json` (yerel etiket haritası `Models/labels.json`)

---

## Uygulamanın Temel Özellikleri

### Asgari Gereksinimler
- **Kamera ve Dosyadan Görüntü Alma:** `Kamerayı Başlat / Durdur` (kamera indeksi seçilebilir) ve `Görüntü Seç ve Analiz Et` işlevleri.
- **Yüz Algılama ve İşaretleme:** Görüntü üzerindeki yüz bölgeleri modern köşe ayraçlı dikdörtgen ve etiket rozetleriyle işaretlenir.
- **Yerel Örnek Küme ile Tanıma:** Başlangıçta 2 sentetik gönüllü örnek sınıfı (`Aylin` ve `Kerem`) ile eğitilmiş hazır veri seti ve test görüntüleri (`Data/SampleImages/`) içerir.
- **Etiket ve Güven Skoru:** Algılanan her yüz için tahmin edilen etiket, yüzdesel güven skoru (`%`) ve tanınma durumu (`Tanındı` / `Bilinmeyen`) hem kare üzerinde hem de canlı sonuç tablosunda gösterilir.
- **Hata Yönetimi:** Kamera bulunamadığında/meşgul olduğunda veya Haar Cascade model dosyası eksik olduğunda uygulama çökmeden kullanıcıya anlaşılır hata bildirimi sunar.

### İsteğe Bağlı Geliştirmeler (Tamamı Uygulandı)
- **Birden Fazla Yüzü Aynı Karede İşaretleme:** Tek karede algılanan tüm yüzler soldan sağa indekslenerek ayrı ayrı tanınır, çerçevelenir ve sonuç listesinde gösterilir.
- **Algılanan Yüzleri Ayrı Klasöre Kaydetme:** Manuel `Yüzleri Kaydet` butonu ve `Algılanan yüzleri otomatik kaydet` seçeneği ile kırpılan yüzler tarih-saat ve etiket bilgisiyle `Data/DetectedFaces/` klasörüne kaydedilir; `Klasörü Aç` butonu ile doğrudan görüntülenebilir.
- **Eğitim ve Veri Ekleme Ekranı (`TrainingForm`):** Kameradan canlı yüz örneği çekme, dosyadan toplu gönüllü örnek ekleme, kayıtlı sınıfları listeleme/silme ve tek tıkla **LBPH modelini eğitip kaydetme** ekranı.
- **Canlı Eşik (Threshold) Ayarı:** LBPH tanıma mesafe eşiği arayüzdeki kaydırıcı üzerinden anlık olarak ayarlanabilir.

---

## Nesne Tabanlı Tasarım (OOP Mimarisi)

```text
YMH219-FaceRecognition/
├── Models/
│   └── haarcascade_frontalface_default.xml   # OpenCV Haar Cascade modeli
├── Data/
│   ├── Dataset/                              # Yerel gönüllü eğitim örnekleri (Aylin, Kerem)
│   ├── SampleImages/                         # Tekli ve çoklu yüz test görüntüleri
│   └── DetectedFaces/                        # Kaydedilen yüz kırpmaları (.gitignore ile temiz tutulur)
├── docs/media/                               # README ekran görüntüleri ve demo GIF
└── src/FaceRecognitionApp/
    ├── Interfaces/                           # Soyutlama sözleşmeleri (DIP)
    │   ├── IFaceDetector.cs
    │   ├── IFaceRecognizer.cs
    │   └── IVideoSource.cs
    ├── Models/                               # Veri ve ayar modelleri (Encapsulation)
    │   ├── AppSettings.cs
    │   ├── DetectedFace.cs
    │   ├── PersonSampleInfo.cs
    │   └── RecognitionResult.cs
    ├── Services/                             # İş mantığı ve OpenCV servisleri
    │   ├── HaarFaceDetector.cs
    │   ├── LbphFaceRecognizerService.cs
    │   ├── WebcamService.cs
    │   ├── DatasetManager.cs
    │   └── FaceRecognitionEngine.cs          # Bileşenleri koordine eden Facade sınıfı
    └── UI/                                   # Modern koyu temalı Windows Forms arayüzü
        ├── Theme.cs
        ├── ModernControls.cs
        ├── FaceOverlayRenderer.cs
        ├── MainForm.cs
        └── TrainingForm.cs
```

---

## Kurulum ve Çalıştırma Adımları

### Gereksinimler
- Windows 10 / 11 (x64)
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) veya üzeri (Visual Studio 2022 / .NET Desktop Development iş yükü önerilir)

### Visual Studio ile Çalıştırma
1. Bu depoyu bilgisayarınıza klonlayın:
   ```bash
   git clone https://github.com/<kullanici-adi>/YMH219-FaceRecognition.git
   cd YMH219-FaceRecognition
   ```
2. `YMH219-FaceRecognition.sln` çözüm dosyasını Visual Studio ile açın.
3. NuGet paketlerinin otomatik geri yüklenmesini bekleyin (`OpenCvSharp4.Windows`).
4. **F5** tuşu veya **Başlat (Start)** butonu ile uygulamayı çalıştırın.

### Komut Satırı (.NET CLI) ile Çalıştırma
```bash
dotnet restore YMH219-FaceRecognition.sln
dotnet build YMH219-FaceRecognition.sln
dotnet run --project src/FaceRecognitionApp/FaceRecognitionApp.csproj
```

> **Hızlı Deneme:** Uygulama açıldığında `Görüntü Seç ve Analiz Et` butonuna tıklayarak doğrudan açılan `Data/SampleImages/` klasöründen `grup_demo.jpg`, `aylin_test.jpg` veya `kerem_test.jpg` dosyalarını seçip çoklu/tekli yüz tanımayı anında test edebilirsiniz.

---

## Kapsam ve Güvenlik Sınırı

- Bu çalışma **yalnızca YMH 219 dersi kapsamında yerel ve gönüllü örneklerle** eğitim/demonstrasyon amacıyla geliştirilmiştir.
- Demo veri setindeki `Aylin` ve `Kerem` görselleri tamamen sentetik olarak üretilmiş örnek portrelerdir; gerçek kişilere ait izinsiz veri içermez.
- Tüm görüntü işleme, model eğitimi ve yüz kayıt işlemleri **%100 yerel** olarak kullanıcının bilgisayarında çalışır; herhangi bir ağ aktarımı, gizli kayıt veya uzaktan takip mekanizması bulunmaz.
- Kamera aktif olduğunda üst başlıkta belirgin **`KAMERA AKTİF`** durum rozeti görünür; eğitim ekranında örnek eklemeden önce gönüllülük onayı istenir.

---

## Bilinen Sınırlamalar ve Geliştirme Notları

- **Aydınlatma ve Açı Hassasiyeti:** Haar Cascade + LBPH klasik bilgisayarlı görü yöntemleri olduğundan aşırı karanlık ortamlar, sert gölgeler veya keskin yan profillerde doğruluk düşebilir; önden ve dengeli ışık altında en iyi sonucu verir.
- **Örnek Sayısı:** Kendi yüzünüzü veya yeni gönüllü sınıfları eklerken her sınıf için farklı ifade ve hafif açı değişiklikleriyle **en az 5–10 örnek** eklenmesi LBPH tanıma başarımını belirgin şekilde artırır.
- **Platform Desteği:** `OpenCvSharp4.Windows` ve Windows Forms kullanıldığı için uygulama Windows işletim sistemi için derlenmiştir.
