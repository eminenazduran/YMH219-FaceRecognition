using System.Drawing;
using FaceRecognitionApp.Interfaces;
using FaceRecognitionApp.Models;
using FaceRecognitionApp.Services;
using OpenCvSharp;

namespace FaceRecognitionApp.UI;

/// <summary>
/// Gönüllü yüz örnekleri ekleme, yerel veri setini yönetme ve LBPH modelini eğitme ekranı.
/// </summary>
public sealed class TrainingForm : Form
{
    private readonly FaceRecognitionEngine _engine;
    private readonly IVideoSource _videoSource;
    private readonly System.Windows.Forms.Timer _previewTimer;

    private PictureBox _pbPreview = null!;
    private TextBox _txtPersonName = null!;
    private CheckBox _chkConsent = null!;
    private RoundedButton _btnToggleCam = null!;
    private RoundedButton _btnCaptureSample = null!;
    private RoundedButton _btnImportFiles = null!;
    private RoundedButton _btnTrainModel = null!;
    private RoundedButton _btnDeletePerson = null!;
    private ListView _lvDataset = null!;
    private Label _lblStatus = null!;
    private Label _lblCamHint = null!;

    private Mat? _latestFrame;
    private Rect? _latestFaceRect;

    public bool ModelRetrained { get; private set; }

    public TrainingForm(FaceRecognitionEngine engine, IVideoSource videoSource)
    {
        _engine = engine;
        _videoSource = videoSource;

        _previewTimer = new System.Windows.Forms.Timer { Interval = 45 };
        _previewTimer.Tick += PreviewTimer_Tick;

        InitializeLayout();
        RefreshDatasetList();
    }

    private void InitializeLayout()
    {
        Text = "Eğitim ve Yerel Veri Seti Yönetimi — YMH219";
        Size = new System.Drawing.Size(960, 640);
        MinimumSize = new System.Drawing.Size(860, 580);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Background;
        ForeColor = Theme.TextPrimary;
        Font = Theme.BodyFont;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        // Üst etik bilgilendirme şeridi
        var banner = new RoundedPanel
        {
            Location = new System.Drawing.Point(18, 16),
            Size = new System.Drawing.Size(906, 48),
            FillColor = Color.FromArgb(30, 58, 138),
            BorderColor = Theme.Primary,
            CornerRadius = 10
        };
        var lblBanner = new Label
        {
            Text = "🔒 Etik ve Kapsam Sınırı: Yalnızca ders kapsamında gönüllü ve yerel örnekler ekleyin. Tüm yüz verileri yalnızca bu bilgisayarda saklanır.",
            ForeColor = Theme.TextPrimary,
            Font = Theme.BodyBoldFont,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(14, 0, 14, 0)
        };
        banner.Controls.Add(lblBanner);
        Controls.Add(banner);

        // Sol kart: Kamera önizleme ve örnek alma
        var leftCard = new RoundedPanel
        {
            Location = new System.Drawing.Point(18, 78),
            Size = new System.Drawing.Size(500, 480)
        };

        var lblLeftTitle = new Label
        {
            Text = "Örnek Toplama Önizlemesi",
            Font = Theme.SectionFont,
            ForeColor = Theme.TextPrimary,
            Location = new System.Drawing.Point(16, 14),
            AutoSize = true
        };
        leftCard.Controls.Add(lblLeftTitle);

        _pbPreview = new PictureBox
        {
            Location = new System.Drawing.Point(16, 44),
            Size = new System.Drawing.Size(468, 330),
            BackColor = Theme.ViewportBg,
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle
        };
        leftCard.Controls.Add(_pbPreview);

        _lblCamHint = new Label
        {
            Text = "Kameradan yüz örneği çekmek için kamerayı başlatın\nveya 'Dosyadan Örnek Ekle' ile yerel resim seçin.",
            ForeColor = Theme.TextSecondary,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.Transparent,
            Dock = DockStyle.Fill
        };
        _pbPreview.Controls.Add(_lblCamHint);

        _btnToggleCam = new RoundedButton
        {
            Text = "▶ Kamerayı Başlat",
            Location = new System.Drawing.Point(16, 388),
            Size = new System.Drawing.Size(226, 38),
            NormalColor = Theme.Primary,
            HoverColor = Theme.PrimaryHover
        };
        _btnToggleCam.Click += BtnToggleCam_Click;
        leftCard.Controls.Add(_btnToggleCam);

        _btnCaptureSample = new RoundedButton
        {
            Text = "📸 Yüz Örneği Çek",
            Location = new System.Drawing.Point(258, 388),
            Size = new System.Drawing.Size(226, 38),
            NormalColor = Theme.Accent,
            HoverColor = Theme.AccentHover,
            Enabled = false
        };
        _btnCaptureSample.Click += BtnCaptureSample_Click;
        leftCard.Controls.Add(_btnCaptureSample);

        _btnImportFiles = new RoundedButton
        {
            Text = "📁 Dosyadan Gönüllü Örnek Ekle",
            Location = new System.Drawing.Point(16, 434),
            Size = new System.Drawing.Size(468, 34),
            NormalColor = Theme.SurfaceElevated,
            HoverColor = Theme.Border,
            BorderColor = Theme.Border
        };
        _btnImportFiles.Click += BtnImportFiles_Click;
        leftCard.Controls.Add(_btnImportFiles);

        Controls.Add(leftCard);

        // Sağ kart: Kişi bilgisi, onay ve veri seti listesi
        var rightCard = new RoundedPanel
        {
            Location = new System.Drawing.Point(534, 78),
            Size = new System.Drawing.Size(390, 480)
        };

        var lblRightTitle = new Label
        {
            Text = "Kişi Etiketi ve Veri Seti",
            Font = Theme.SectionFont,
            ForeColor = Theme.TextPrimary,
            Location = new System.Drawing.Point(16, 14),
            AutoSize = true
        };
        rightCard.Controls.Add(lblRightTitle);

        var lblName = new Label
        {
            Text = "Etiket / Gönüllü Adı:",
            ForeColor = Theme.TextSecondary,
            Location = new System.Drawing.Point(16, 46),
            AutoSize = true
        };
        rightCard.Controls.Add(lblName);

        _txtPersonName = new TextBox
        {
            Location = new System.Drawing.Point(16, 68),
            Size = new System.Drawing.Size(358, 28),
            BackColor = Theme.SurfaceElevated,
            ForeColor = Theme.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10f),
            PlaceholderText = "Örn: Aylin, Kerem veya Ogrenci_1"
        };
        rightCard.Controls.Add(_txtPersonName);

        _chkConsent = new CheckBox
        {
            Text = "Eklenen örneklerin gönüllü ve ders amaçlı olduğunu onaylıyorum.",
            ForeColor = Theme.TextSecondary,
            Location = new System.Drawing.Point(16, 104),
            Size = new System.Drawing.Size(358, 38),
            Checked = true
        };
        rightCard.Controls.Add(_chkConsent);

        var lblListHeader = new Label
        {
            Text = "Kayıtlı Yerel Sınıflar",
            Font = Theme.BodyBoldFont,
            ForeColor = Theme.TextPrimary,
            Location = new System.Drawing.Point(16, 150),
            AutoSize = true
        };
        rightCard.Controls.Add(lblListHeader);

        _lvDataset = new ListView
        {
            Location = new System.Drawing.Point(16, 174),
            Size = new System.Drawing.Size(358, 198),
            View = View.Details,
            FullRowSelect = true,
            GridLines = false,
            BackColor = Theme.ViewportBg,
            ForeColor = Theme.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            MultiSelect = false,
            OwnerDraw = true
        };
        _lvDataset.DrawColumnHeader += DarkListViewHelper.DrawColumnHeader;
        _lvDataset.DrawSubItem += DarkListViewHelper.DrawSubItem;
        _lvDataset.Columns.Add("ID", 46);
        _lvDataset.Columns.Add("Etiket / Kişi Adı", 206);
        _lvDataset.Columns.Add("Örnek", 86, HorizontalAlignment.Right);
        _lvDataset.SelectedIndexChanged += (_, _) =>
        {
            if (_lvDataset.SelectedItems.Count > 0)
            {
                _txtPersonName.Text = _lvDataset.SelectedItems[0].SubItems[1].Text;
            }
        };
        rightCard.Controls.Add(_lvDataset);

        _btnDeletePerson = new RoundedButton
        {
            Text = "🗑 Seçili Sınıfı Sil",
            Location = new System.Drawing.Point(16, 382),
            Size = new System.Drawing.Size(358, 34),
            NormalColor = Theme.SurfaceElevated,
            HoverColor = Theme.DangerHover,
            BorderColor = Theme.Border
        };
        _btnDeletePerson.Click += BtnDeletePerson_Click;
        rightCard.Controls.Add(_btnDeletePerson);

        _btnTrainModel = new RoundedButton
        {
            Text = "⚡ LBPH Modelini Eğit ve Kaydet",
            Location = new System.Drawing.Point(16, 426),
            Size = new System.Drawing.Size(358, 40),
            NormalColor = Theme.Success,
            HoverColor = Color.FromArgb(5, 150, 105)
        };
        _btnTrainModel.Click += BtnTrainModel_Click;
        rightCard.Controls.Add(_btnTrainModel);

        Controls.Add(rightCard);

        // Alt durum çubuğu
        _lblStatus = new Label
        {
            Text = "Hazır. En az 2 farklı sınıf veya farklı açılardan örnekler ekleyerek modeli eğitebilirsiniz.",
            ForeColor = Theme.TextSecondary,
            Location = new System.Drawing.Point(20, 568),
            Size = new System.Drawing.Size(900, 24),
            TextAlign = ContentAlignment.MiddleLeft
        };
        Controls.Add(_lblStatus);
    }

    private void RefreshDatasetList()
    {
        _lvDataset.Items.Clear();
        var summary = _engine.DatasetManager.GetDatasetSummary();
        foreach (var item in summary)
        {
            var row = new ListViewItem(item.LabelId.ToString());
            row.SubItems.Add(item.PersonName);
            row.SubItems.Add($"{item.SampleCount} adet");
            _lvDataset.Items.Add(row);
        }
    }

    private bool ValidatePersonInput(out string personName)
    {
        personName = _txtPersonName.Text.Trim();
        if (!_chkConsent.Checked)
        {
            MessageBox.Show(
                "Devam edebilmek için eklenen görüntülerin gönüllü ve ders kapsamlı olduğunu onaylamalısınız.",
                "Etik Onay Gerekli",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return false;
        }

        if (string.IsNullOrWhiteSpace(personName))
        {
            MessageBox.Show(
                "Lütfen önce bir kişi / etiket adı girin.",
                "Etiket Gerekli",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            _txtPersonName.Focus();
            return false;
        }

        return true;
    }

    private void BtnToggleCam_Click(object? sender, EventArgs e)
    {
        if (_videoSource.IsRunning)
        {
            StopPreviewCamera();
            return;
        }

        try
        {
            _videoSource.Start(_engine.Settings.CameraIndex);
            _previewTimer.Start();
            _lblCamHint.Visible = false;
            _btnToggleCam.Text = "■ Kamerayı Durdur";
            _btnToggleCam.NormalColor = Theme.Danger;
            _btnToggleCam.HoverColor = Theme.DangerHover;
            _btnCaptureSample.Enabled = true;
            _lblStatus.Text = "Kamera aktif. Yüzünüz yeşil çerçeve içine girdiğinde 'Yüz Örneği Çek' butonuna basın.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Kamera Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _lblStatus.Text = "Kamera başlatılamadı. Dosyadan örnek ekleme seçeneğini kullanabilirsiniz.";
        }
    }

    private void PreviewTimer_Tick(object? sender, EventArgs e)
    {
        var frame = _videoSource.CaptureFrame();
        if (frame == null)
        {
            return;
        }

        _latestFrame?.Dispose();
        _latestFrame = frame;

        var faces = _engine.Detector.DetectFaces(frame, 1.15, 5, 60);
        _latestFaceRect = faces.Count > 0
            ? faces.OrderByDescending(r => r.Width * r.Height).First()
            : null;

        var previewFaces = _latestFaceRect.HasValue
            ? new[]
            {
                new DetectedFace
                {
                    Index = 1,
                    BoundingBox = _latestFaceRect.Value,
                    Label = "Kayıt İçin Hazır",
                    IsRecognized = true
                }
            }
            : Array.Empty<DetectedFace>();

        var bmp = FaceOverlayRenderer.Render(frame, previewFaces);
        var old = _pbPreview.Image;
        _pbPreview.Image = bmp;
        old?.Dispose();
    }

    private void BtnCaptureSample_Click(object? sender, EventArgs e)
    {
        if (!ValidatePersonInput(out var personName))
        {
            return;
        }

        if (_latestFrame == null || _latestFrame.Empty() || !_latestFaceRect.HasValue)
        {
            MessageBox.Show(
                "Mevcut kamera karesinde yüz algılanmadı. Lütfen kameraya doğru bakın ve tekrar deneyin.",
                "Yüz Algılanmadı",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        try
        {
            var safeRect = DatasetManager.ClampRect(_latestFaceRect.Value, _latestFrame.Width, _latestFrame.Height);
            using var crop = new Mat(_latestFrame, safeRect);
            var savedPath = _engine.DatasetManager.SaveTrainingSample(personName, crop);
            RefreshDatasetList();
            _lblStatus.Text = $"Örnek kaydedildi: {Path.GetFileName(savedPath)}";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Örnek kaydedilemedi: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnImportFiles_Click(object? sender, EventArgs e)
    {
        if (!ValidatePersonInput(out var personName))
        {
            return;
        }

        using var dialog = new OpenFileDialog
        {
            Title = "Eğitim İçin Gönüllü Yüz Görüntüleri Seçin",
            Filter = "Görüntü Dosyaları|*.jpg;*.jpeg;*.png;*.bmp",
            Multiselect = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        int added = 0;
        foreach (var file in dialog.FileNames)
        {
            try
            {
                _engine.DatasetManager.ImportSampleFromFile(personName, file, _engine.Detector);
                added++;
            }
            catch (Exception ex)
            {
                _lblStatus.Text = $"Dosya eklenemedi ({Path.GetFileName(file)}): {ex.Message}";
            }
        }

        RefreshDatasetList();
        if (added > 0)
        {
            _lblStatus.Text = $"'{personName}' sınıfına {added} yeni yüz örneği eklendi. Modeli yeniden eğitmeyi unutmayın.";
        }
    }

    private void BtnDeletePerson_Click(object? sender, EventArgs e)
    {
        if (_lvDataset.SelectedItems.Count == 0)
        {
            MessageBox.Show("Silmek için listeden bir sınıf seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string personName = _lvDataset.SelectedItems[0].SubItems[1].Text;
        var confirm = MessageBox.Show(
            $"'{personName}' sınıfı ve tüm yerel örnekleri silinsin mi?",
            "Sınıfı Sil",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        _engine.DatasetManager.DeletePerson(personName);
        RefreshDatasetList();
        _lblStatus.Text = $"'{personName}' sınıfı yerel veri setinden silindi.";
    }

    private void BtnTrainModel_Click(object? sender, EventArgs e)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            var resultMsg = _engine.TrainAndSaveModel();
            ModelRetrained = true;
            _lblStatus.Text = resultMsg;
            MessageBox.Show(resultMsg, "Model Eğitimi Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Eğitim Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _lblStatus.Text = $"Eğitim başarısız: {ex.Message}";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void StopPreviewCamera()
    {
        _previewTimer.Stop();
        _videoSource.Stop();
        _btnToggleCam.Text = "▶ Kamerayı Başlat";
        _btnToggleCam.NormalColor = Theme.Primary;
        _btnToggleCam.HoverColor = Theme.PrimaryHover;
        _btnCaptureSample.Enabled = false;
        _lblCamHint.Visible = true;
        var old = _pbPreview.Image;
        _pbPreview.Image = null;
        old?.Dispose();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        StopPreviewCamera();
        _latestFrame?.Dispose();
        _previewTimer.Dispose();
        base.OnFormClosing(e);
    }
}
