using System.Diagnostics;
using System.Drawing;
using FaceRecognitionApp.Interfaces;
using FaceRecognitionApp.Models;
using FaceRecognitionApp.Services;
using OpenCvSharp;

namespace FaceRecognitionApp.UI;

/// <summary>
/// OpenCV ile Yüz Algılama ve Tanıma uygulamasının ana masaüstü arayüzü.
/// </summary>
public sealed class MainForm : Form
{
    private readonly AppSettings _settings;
    private FaceRecognitionEngine? _engine;
    private readonly IVideoSource _videoSource;
    private readonly System.Windows.Forms.Timer _cameraTimer;

    private Mat? _currentStaticFrame;
    private RecognitionResult? _lastResult;
    private string _currentSourceLabel = "Hazır";
    private bool _isProcessingFrame;

    // Header kontrolleri
    private StatusPill _statusPill = null!;
    private RoundedButton _btnEthics = null!;
    private RoundedButton _btnOpenTraining = null!;

    // Sol görüntü alanı
    private Label _lblViewportTitle = null!;
    private Label _lblViewportPerf = null!;
    private PictureBox _pbViewport = null!;
    private Label _lblEmptyHint = null!;

    // Sağ kontrol paneli
    private RoundedButton _btnCameraToggle = null!;
    private ComboBox _cmbCameraIndex = null!;
    private RoundedButton _btnSelectImage = null!;
    private RoundedButton _btnSaveFaces = null!;
    private RoundedButton _btnOpenSavedFolder = null!;
    private TrackBar _trkThreshold = null!;
    private Label _lblThresholdValue = null!;
    private CheckBox _chkAutoSave = null!;
    private RoundedButton _btnRetrainQuick = null!;

    // Canlı sonuç metrikleri & liste
    private Label _lblMetricFaces = null!;
    private Label _lblMetricClasses = null!;
    private Label _lblMetricMs = null!;
    private ListView _lvDetectedFaces = null!;

    // Alt durum çubuğu
    private Label _lblFooterStatus = null!;

    public MainForm()
    {
        _settings = new AppSettings();
        _videoSource = new WebcamService();
        _cameraTimer = new System.Windows.Forms.Timer { Interval = 45 };
        _cameraTimer.Tick += CameraTimer_Tick;

        InitializeLayout();
        InitializeEngine();
    }

    private void InitializeLayout()
    {
        Text = "YMH219 · OpenCV Yüz Algılama ve Tanıma";
        Size = new System.Drawing.Size(1280, 800);
        MinimumSize = new System.Drawing.Size(1120, 720);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background;
        ForeColor = Theme.TextPrimary;
        Font = Theme.BodyFont;

        // 1. Üst Başlık Çubuğu
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 68,
            BackColor = Theme.Surface,
            Padding = new Padding(20, 10, 20, 10)
        };
        header.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Border, 1);
            e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
        };

        var titleStack = new Panel
        {
            Dock = DockStyle.Left,
            Width = 440,
            BackColor = Color.Transparent
        };
        var lblTitle = new Label
        {
            Text = "OpenCV Yüz Algılama ve Tanıma",
            Font = Theme.TitleFont,
            ForeColor = Theme.TextPrimary,
            Location = new System.Drawing.Point(0, 2),
            AutoSize = true
        };
        var lblSub = new Label
        {
            Text = "YMH 219 Nesne Tabanlı Programlama · Haar Cascade + LBPH",
            Font = Theme.SubtitleFont,
            ForeColor = Theme.TextSecondary,
            Location = new System.Drawing.Point(1, 29),
            AutoSize = true
        };
        titleStack.Controls.Add(lblTitle);
        titleStack.Controls.Add(lblSub);
        header.Controls.Add(titleStack);

        var headerRight = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 540,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 8, 0, 0)
        };

        _btnOpenTraining = new RoundedButton
        {
            Text = "＋ Eğitim / Veri Ekle",
            Size = new System.Drawing.Size(166, 34),
            NormalColor = Theme.Primary,
            HoverColor = Theme.PrimaryHover,
            Margin = new Padding(8, 0, 0, 0)
        };
        _btnOpenTraining.Click += BtnOpenTraining_Click;

        _btnEthics = new RoundedButton
        {
            Text = "🔒 Yerel & Gönüllü Mod",
            Size = new System.Drawing.Size(172, 34),
            NormalColor = Theme.SurfaceElevated,
            HoverColor = Theme.Border,
            BorderColor = Theme.Border,
            Margin = new Padding(8, 0, 0, 0)
        };
        _btnEthics.Click += BtnEthics_Click;

        _statusPill = new StatusPill
        {
            Size = new System.Drawing.Size(156, 30),
            Margin = new Padding(8, 2, 0, 0)
        };
        _statusPill.SetState("HAZIR", Theme.Success, Theme.SuccessDark);

        headerRight.Controls.Add(_btnOpenTraining);
        headerRight.Controls.Add(_btnEthics);
        headerRight.Controls.Add(_statusPill);
        header.Controls.Add(headerRight);
        Controls.Add(header);

        // 2. Alt Durum Çubuğu
        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 32,
            BackColor = Theme.Surface,
            Padding = new Padding(18, 0, 18, 0)
        };
        footer.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Border, 1);
            e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
        };

        _lblFooterStatus = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Uygulama başlatılıyor...",
            ForeColor = Theme.TextSecondary,
            TextAlign = ContentAlignment.MiddleLeft
        };
        var lblStudentCredit = new Label
        {
            Dock = DockStyle.Right,
            Width = 370,
            Text = "Yerel İşleme · Ağ Aktarımı Yok · Emine Naz Duran (235541093)",
            ForeColor = Theme.TextMuted,
            TextAlign = ContentAlignment.MiddleRight
        };
        footer.Controls.Add(_lblFooterStatus);
        footer.Controls.Add(lblStudentCredit);
        Controls.Add(footer);

        // 3. Ana İçerik Alanı (Sol Viewport + Sağ Sidebar)
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(16, 14, 16, 14),
            BackColor = Theme.Background
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 384f));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // Sol Kart: Görüntü & Kamera Alanı
        var viewportCard = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 14, 0),
            Padding = new Padding(16)
        };

        var vpHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 32,
            BackColor = Color.Transparent
        };
        _lblViewportTitle = new Label
        {
            Text = "Görüntü ve Canlı Algılama Alanı",
            Font = Theme.SectionFont,
            ForeColor = Theme.TextPrimary,
            Dock = DockStyle.Left,
            AutoSize = true
        };
        _lblViewportPerf = new Label
        {
            Text = "0 Yüz · 0.0 ms",
            Font = Theme.BodyBoldFont,
            ForeColor = Theme.Accent,
            Dock = DockStyle.Right,
            AutoSize = true
        };
        vpHeader.Controls.Add(_lblViewportTitle);
        vpHeader.Controls.Add(_lblViewportPerf);

        var vpContainer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.ViewportBg,
            Padding = new Padding(2)
        };
        _pbViewport = new PictureBox
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.ViewportBg,
            SizeMode = PictureBoxSizeMode.Zoom
        };
        _lblEmptyHint = new Label
        {
            Text = "Kamerayı Başlatın veya Analiz İçin Bir Görüntü Seçin\n\nHaar Cascade yüz algılama ve LBPH yüz tanıma modeli hazır.\nBirden fazla yüz aynı karede otomatik olarak işaretlenir.",
            ForeColor = Theme.TextSecondary,
            Font = new Font("Segoe UI", 10.5f),
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent
        };
        _pbViewport.Controls.Add(_lblEmptyHint);
        vpContainer.Controls.Add(_pbViewport);

        viewportCard.Controls.Add(vpContainer);
        viewportCard.Controls.Add(vpHeader);
        body.Controls.Add(viewportCard, 0, 0);

        // Sağ Sidebar (3 kart)
        var sidebar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };
        sidebar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 206f));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 168f));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        sidebar.Controls.Add(BuildSourceCard(), 0, 0);
        sidebar.Controls.Add(BuildSettingsCard(), 0, 1);
        sidebar.Controls.Add(BuildResultsCard(), 0, 2);

        body.Controls.Add(sidebar, 1, 0);
        Controls.Add(body);
        body.BringToFront();
    }

    private Control BuildSourceCard()
    {
        var card = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 12)
        };

        var lblHeader = new Label
        {
            Text = "Kaynak ve İşlem Kontrolleri",
            Font = Theme.SectionFont,
            ForeColor = Theme.TextPrimary,
            Location = new System.Drawing.Point(16, 12),
            AutoSize = true
        };
        card.Controls.Add(lblHeader);

        _btnCameraToggle = new RoundedButton
        {
            Text = "▶ Kamerayı Başlat",
            Location = new System.Drawing.Point(16, 42),
            Size = new System.Drawing.Size(222, 38),
            NormalColor = Theme.Primary,
            HoverColor = Theme.PrimaryHover
        };
        _btnCameraToggle.Click += BtnCameraToggle_Click;
        card.Controls.Add(_btnCameraToggle);

        _cmbCameraIndex = new ComboBox
        {
            Location = new System.Drawing.Point(248, 46),
            Size = new System.Drawing.Size(116, 30),
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Theme.SurfaceElevated,
            ForeColor = Theme.TextPrimary,
            FlatStyle = FlatStyle.Flat
        };
        _cmbCameraIndex.Items.AddRange(new object[] { "Kamera #0", "Kamera #1", "Kamera #2" });
        _cmbCameraIndex.SelectedIndex = 0;
        _cmbCameraIndex.SelectedIndexChanged += (_, _) => _settings.CameraIndex = _cmbCameraIndex.SelectedIndex;
        card.Controls.Add(_cmbCameraIndex);

        _btnSelectImage = new RoundedButton
        {
            Text = "🖼 Görüntü Seç ve Analiz Et",
            Location = new System.Drawing.Point(16, 90),
            Size = new System.Drawing.Size(348, 38),
            NormalColor = Theme.Accent,
            HoverColor = Theme.AccentHover
        };
        _btnSelectImage.Click += BtnSelectImage_Click;
        card.Controls.Add(_btnSelectImage);

        _btnSaveFaces = new RoundedButton
        {
            Text = "💾 Yüzleri Kaydet",
            Location = new System.Drawing.Point(16, 138),
            Size = new System.Drawing.Size(196, 36),
            NormalColor = Theme.SurfaceElevated,
            HoverColor = Theme.Border,
            BorderColor = Theme.Border,
            Enabled = false
        };
        _btnSaveFaces.Click += BtnSaveFaces_Click;
        card.Controls.Add(_btnSaveFaces);

        _btnOpenSavedFolder = new RoundedButton
        {
            Text = "📂 Klasörü Aç",
            Location = new System.Drawing.Point(222, 138),
            Size = new System.Drawing.Size(142, 36),
            NormalColor = Theme.SurfaceElevated,
            HoverColor = Theme.Border,
            BorderColor = Theme.Border
        };
        _btnOpenSavedFolder.Click += BtnOpenSavedFolder_Click;
        card.Controls.Add(_btnOpenSavedFolder);

        return card;
    }

    private Control BuildSettingsCard()
    {
        var card = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 12)
        };

        var lblHeader = new Label
        {
            Text = "Tanıma ve Kayıt Ayarları",
            Font = Theme.SectionFont,
            ForeColor = Theme.TextPrimary,
            Location = new System.Drawing.Point(16, 12),
            AutoSize = true
        };
        card.Controls.Add(lblHeader);

        _lblThresholdValue = new Label
        {
            Text = $"LBPH Tanıma Eşiği: {_settings.ConfidenceThreshold:0}",
            ForeColor = Theme.TextSecondary,
            Location = new System.Drawing.Point(16, 40),
            AutoSize = true
        };
        card.Controls.Add(_lblThresholdValue);

        _trkThreshold = new TrackBar
        {
            Location = new System.Drawing.Point(12, 60),
            Size = new System.Drawing.Size(356, 34),
            Minimum = 45,
            Maximum = 120,
            Value = (int)_settings.ConfidenceThreshold,
            TickFrequency = 10,
            BackColor = Theme.Surface
        };
        _trkThreshold.ValueChanged += (_, _) =>
        {
            _settings.ConfidenceThreshold = _trkThreshold.Value;
            _lblThresholdValue.Text = $"LBPH Tanıma Eşiği: {_settings.ConfidenceThreshold:0} (düşük = daha sıkı)";
            if (!_videoSource.IsRunning && _currentStaticFrame != null && !_currentStaticFrame.Empty())
            {
                AnalyzeAndRenderFrame(_currentStaticFrame, _currentSourceLabel, allowAutoSave: false);
            }
        };
        card.Controls.Add(_trkThreshold);

        _chkAutoSave = new CheckBox
        {
            Text = "Algılanan yüzleri ayrı klasöre otomatik kaydet",
            ForeColor = Theme.TextSecondary,
            Location = new System.Drawing.Point(16, 98),
            Size = new System.Drawing.Size(350, 22)
        };
        _chkAutoSave.CheckedChanged += (_, _) => _settings.AutoSaveDetectedFaces = _chkAutoSave.Checked;
        card.Controls.Add(_chkAutoSave);

        _btnRetrainQuick = new RoundedButton
        {
            Text = "🔄 Veri Setinden Modeli Yeniden Eğit",
            Location = new System.Drawing.Point(16, 124),
            Size = new System.Drawing.Size(348, 30),
            NormalColor = Theme.SurfaceElevated,
            HoverColor = Theme.Border,
            BorderColor = Theme.Border
        };
        _btnRetrainQuick.Click += BtnRetrainQuick_Click;
        card.Controls.Add(_btnRetrainQuick);

        return card;
    }

    private Control BuildResultsCard()
    {
        var card = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0),
            Padding = new Padding(14)
        };

        var lblHeader = new Label
        {
            Text = "Algılanan Yüzler ve Güven Skorları",
            Font = Theme.SectionFont,
            ForeColor = Theme.TextPrimary,
            Dock = DockStyle.Top,
            Height = 24
        };

        // 3 Mini Metrik Kutusu
        var metricsGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 62,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 6, 0, 8)
        };
        metricsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
        metricsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
        metricsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.4f));

        metricsGrid.Controls.Add(CreateMetricTile("Yüz", out _lblMetricFaces, Theme.Accent), 0, 0);
        metricsGrid.Controls.Add(CreateMetricTile("Sınıf", out _lblMetricClasses, Theme.Success), 1, 0);
        metricsGrid.Controls.Add(CreateMetricTile("Süre (ms)", out _lblMetricMs, Theme.Primary), 2, 0);

        _lvDetectedFaces = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            BackColor = Theme.ViewportBg,
            ForeColor = Theme.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            HeaderStyle = ColumnHeaderStyle.Nonclickable,
            OwnerDraw = true
        };
        _lvDetectedFaces.DrawColumnHeader += DarkListViewHelper.DrawColumnHeader;
        _lvDetectedFaces.DrawSubItem += DarkListViewHelper.DrawSubItem;
        _lvDetectedFaces.Columns.Add("#", 32);
        _lvDetectedFaces.Columns.Add("Etiket", 140);
        _lvDetectedFaces.Columns.Add("Güven", 76, HorizontalAlignment.Right);
        _lvDetectedFaces.Columns.Add("Durum", 92);

        card.Controls.Add(_lvDetectedFaces);
        card.Controls.Add(metricsGrid);
        card.Controls.Add(lblHeader);

        return card;
    }

    private static Control CreateMetricTile(string caption, out Label valueLabel, Color accentColor)
    {
        var tile = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            FillColor = Theme.ViewportBg,
            BorderColor = Theme.Border,
            CornerRadius = 8,
            Margin = new Padding(3, 4, 3, 6)
        };

        valueLabel = new Label
        {
            Text = "0",
            Font = Theme.MetricValueFont,
            ForeColor = accentColor,
            Dock = DockStyle.Top,
            Height = 28,
            TextAlign = ContentAlignment.BottomCenter
        };

        var lblCap = new Label
        {
            Text = caption,
            Font = Theme.MetricLabelFont,
            ForeColor = Theme.TextSecondary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.TopCenter
        };

        tile.Controls.Add(lblCap);
        tile.Controls.Add(valueLabel);
        return tile;
    }

    private void InitializeEngine()
    {
        try
        {
            var detector = new HaarFaceDetector(_settings.CascadeModelPath);
            var recognizer = new LbphFaceRecognizerService();
            var datasetManager = new DatasetManager(_settings.DatasetDirectory, _settings.DetectedFacesDirectory);
            _engine = new FaceRecognitionEngine(_settings, detector, recognizer, datasetManager);

            string initMsg = _engine.InitializeModel();
            UpdateDatasetMetrics();
            SetFooterStatus(initMsg);
        }
        catch (FileNotFoundException ex)
        {
            DisableDetectionControls();
            _statusPill.SetState("MODEL EKSİK", Theme.Danger, Color.FromArgb(127, 29, 29));
            SetFooterStatus("Hata: Haar Cascade yüz algılama modeli bulunamadı.");
            MessageBox.Show(ex.Message, "Model Dosyası Bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            DisableDetectionControls();
            _statusPill.SetState("BAŞLATMA HATASI", Theme.Danger, Color.FromArgb(127, 29, 29));
            SetFooterStatus($"Başlatma hatası: {ex.Message}");
            MessageBox.Show($"Motor başlatılırken hata oluştu:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DisableDetectionControls()
    {
        _btnCameraToggle.Enabled = false;
        _btnSelectImage.Enabled = false;
        _btnOpenTraining.Enabled = false;
        _btnRetrainQuick.Enabled = false;
    }

    private void UpdateDatasetMetrics()
    {
        if (_engine == null) return;
        int classCount = _engine.Recognizer.IsTrained
            ? _engine.Recognizer.Labels.Count
            : _engine.DatasetManager.GetDatasetSummary().Count(s => s.SampleCount > 0);
        _lblMetricClasses.Text = classCount.ToString();
    }

    private void BtnCameraToggle_Click(object? sender, EventArgs e)
    {
        if (_engine == null) return;

        if (_videoSource.IsRunning)
        {
            StopCamera();
            return;
        }

        try
        {
            _videoSource.Start(_settings.CameraIndex);
            _cameraTimer.Start();
            _lblEmptyHint.Visible = false;
            _currentSourceLabel = $"Kamera #{_settings.CameraIndex}";
            _lblViewportTitle.Text = $"Canlı Kamera Akışı ({_currentSourceLabel})";
            _btnCameraToggle.Text = "■ Kamerayı Durdur";
            _btnCameraToggle.NormalColor = Theme.Danger;
            _btnCameraToggle.HoverColor = Theme.DangerHover;
            _cmbCameraIndex.Enabled = false;
            _statusPill.SetState("KAMERA AKTİF", Theme.Danger, Color.FromArgb(127, 29, 29));
            SetFooterStatus($"{_currentSourceLabel} başlatıldı. Canlı yüz algılama ve tanıma çalışıyor.");
        }
        catch (Exception ex)
        {
            _statusPill.SetState("KAMERA HATASI", Theme.Warning, Theme.WarningDark);
            SetFooterStatus("Kamera açılamadı.");
            MessageBox.Show(ex.Message, "Kamera Bulunamadı / Açılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void StopCamera()
    {
        _cameraTimer.Stop();
        _videoSource.Stop();
        _btnCameraToggle.Text = "▶ Kamerayı Başlat";
        _btnCameraToggle.NormalColor = Theme.Primary;
        _btnCameraToggle.HoverColor = Theme.PrimaryHover;
        _cmbCameraIndex.Enabled = true;
        _statusPill.SetState("HAZIR", Theme.Success, Theme.SuccessDark);
        SetFooterStatus("Kamera durduruldu.");
    }

    private void CameraTimer_Tick(object? sender, EventArgs e)
    {
        if (_isProcessingFrame || _engine == null || !_videoSource.IsRunning)
        {
            return;
        }

        _isProcessingFrame = true;
        try
        {
            using var frame = _videoSource.CaptureFrame();
            if (frame == null || frame.Empty())
            {
                return;
            }

            AnalyzeAndRenderFrame(frame, _currentSourceLabel, allowAutoSave: true);
        }
        catch (Exception ex)
        {
            StopCamera();
            SetFooterStatus($"Kamera okuma hatası: {ex.Message}");
        }
        finally
        {
            _isProcessingFrame = false;
        }
    }

    private void BtnSelectImage_Click(object? sender, EventArgs e)
    {
        if (_engine == null) return;

        if (_videoSource.IsRunning)
        {
            StopCamera();
        }

        using var dialog = new OpenFileDialog
        {
            Title = "Analiz Edilecek Görüntüyü Seçin",
            Filter = "Görüntü Dosyaları|*.jpg;*.jpeg;*.png;*.bmp"
        };

        string sampleDir = Path.Combine(_settings.BaseDirectory, "Data", "SampleImages");
        if (Directory.Exists(sampleDir))
        {
            dialog.InitialDirectory = sampleDir;
        }

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        LoadAndAnalyzeImageFile(dialog.FileName);
    }

    /// <summary>
    /// Belirtilen dosya yolundaki görüntüyü yükler, analiz eder ve arayüzde gösterir.
    /// </summary>
    public void LoadAndAnalyzeImageFile(string filePath)
    {
        if (_engine == null) return;

        try
        {
            var image = Cv2.ImRead(filePath, ImreadModes.Color);
            if (image.Empty())
            {
                image.Dispose();
                MessageBox.Show("Seçilen dosya geçerli bir görüntü olarak okunamadı.", "Görüntü Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _currentStaticFrame?.Dispose();
            _currentStaticFrame = image;
            _currentSourceLabel = Path.GetFileName(filePath);
            _lblViewportTitle.Text = $"Görüntü Analizi — {_currentSourceLabel}";
            _lblEmptyHint.Visible = false;
            _statusPill.SetState("GÖRÜNTÜ ANALİZİ", Theme.Accent, Color.FromArgb(22, 78, 99));

            AnalyzeAndRenderFrame(_currentStaticFrame, _currentSourceLabel, allowAutoSave: true);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Görüntü işlenirken hata oluştu:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void AnalyzeAndRenderFrame(Mat frame, string sourceName, bool allowAutoSave)
    {
        if (_engine == null) return;

        var result = _engine.ProcessFrame(frame, sourceName, allowAutoSave);

        _lastResult?.Dispose();
        _lastResult = result;

        if (result.AnnotatedFrame != null && !result.AnnotatedFrame.Empty())
        {
            var renderedBitmap = FaceOverlayRenderer.Render(result.AnnotatedFrame, result.Faces);
            var oldImage = _pbViewport.Image;
            _pbViewport.Image = renderedBitmap;
            oldImage?.Dispose();
        }

        _lblViewportPerf.Text = $"{result.Faces.Count} Yüz · {result.ProcessingTimeMs:0.0} ms";
        _lblMetricFaces.Text = result.Faces.Count.ToString();
        _lblMetricMs.Text = $"{result.ProcessingTimeMs:0}";
        _btnSaveFaces.Enabled = result.Faces.Count > 0;

        _lvDetectedFaces.BeginUpdate();
        _lvDetectedFaces.Items.Clear();
        foreach (var face in result.Faces)
        {
            var item = new ListViewItem(face.Index.ToString());
            item.SubItems.Add(face.Label);
            item.SubItems.Add(face.FormattedConfidence);
            item.SubItems.Add(face.StatusText);
            item.ForeColor = face.IsRecognized ? Theme.Success : Theme.Warning;
            _lvDetectedFaces.Items.Add(item);
        }
        _lvDetectedFaces.EndUpdate();

        SetFooterStatus(result.StatusMessage);
    }

    private void BtnSaveFaces_Click(object? sender, EventArgs e)
    {
        if (_engine == null || _lastResult == null || _lastResult.Faces.Count == 0)
        {
            return;
        }

        try
        {
            var saved = _engine.DatasetManager.SaveDetectedFaces(_lastResult.Faces, _lastResult.CroppedFaces);
            SetFooterStatus($"{saved.Count} algılanan yüz '{_settings.DetectedFacesDirectory}' klasörüne kaydedildi.");
            MessageBox.Show(
                $"{saved.Count} adet yüz kırpması başarıyla kaydedildi:\n{_settings.DetectedFacesDirectory}",
                "Yüzler Kaydedildi",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Yüzler kaydedilirken hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnOpenSavedFolder_Click(object? sender, EventArgs e)
    {
        Directory.CreateDirectory(_settings.DetectedFacesDirectory);
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = _settings.DetectedFacesDirectory,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Klasör açılamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BtnRetrainQuick_Click(object? sender, EventArgs e)
    {
        if (_engine == null) return;

        try
        {
            Cursor = Cursors.WaitCursor;
            string msg = _engine.TrainAndSaveModel();
            UpdateDatasetMetrics();
            SetFooterStatus(msg);

            if (!_videoSource.IsRunning && _currentStaticFrame != null && !_currentStaticFrame.Empty())
            {
                AnalyzeAndRenderFrame(_currentStaticFrame, _currentSourceLabel, allowAutoSave: false);
            }

            MessageBox.Show(msg, "Model Eğitildi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Eğitim Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void BtnOpenTraining_Click(object? sender, EventArgs e)
    {
        if (_engine == null) return;

        bool wasRunning = _videoSource.IsRunning;
        if (wasRunning)
        {
            StopCamera();
        }

        using var trainingForm = new TrainingForm(_engine, _videoSource);
        trainingForm.ShowDialog(this);
        UpdateDatasetMetrics();

        if (trainingForm.ModelRetrained && _currentStaticFrame != null && !_currentStaticFrame.Empty())
        {
            AnalyzeAndRenderFrame(_currentStaticFrame, _currentSourceLabel, allowAutoSave: false);
        }
    }

    private void BtnEthics_Click(object? sender, EventArgs e)
    {
        MessageBox.Show(
            "KAPSAM VE GÜVENLİK SINIRI\n\n" +
            "• Bu uygulama yalnızca YMH 219 Nesne Tabanlı Programlama dersi kapsamında yerel ve gönüllü örneklerle eğitim amaçlı geliştirilmiştir.\n" +
            "• Tüm yüz algılama (Haar Cascade) ve tanıma (LBPH) işlemleri %100 yerel olarak bu bilgisayarda yürütülür.\n" +
            "• Hiçbir görüntü veya biyometrik veri ağ üzerinden gönderilmez, gizli kayıt veya izinsiz kimlik takibi yapılmaz.\n" +
            "• Kamera aktif olduğunda üst durum çubuğunda 'KAMERA AKTİF' göstergesi her zaman görünür durumdadır.",
            "Yerel & Gönüllü Kullanım Politikası",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void SetFooterStatus(string message)
    {
        _lblFooterStatus.Text = message;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        StopCamera();
        _cameraTimer.Dispose();
        _currentStaticFrame?.Dispose();
        _lastResult?.Dispose();
        _engine?.Dispose();
        _videoSource.Dispose();
        base.OnFormClosing(e);
    }
}
