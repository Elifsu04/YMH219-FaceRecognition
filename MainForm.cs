using System.Runtime.InteropServices;
using Emgu.CV;

namespace FaceRecognitionApp;

/// <summary>
/// Ana pencere: kameradan veya dosyadan görüntü alır, yüzleri dikdörtgenle işaretler,
/// yerel örneklerle eğitilmiş modelle etiket ve güven skorunu gösterir.
/// </summary>
public class MainForm : Form
{
    private const int MaxImageWidth = 1280;
    private const int MaxFailedReads = 50;

    private readonly FaceDataset _dataset = new();
    private readonly FaceRecognizerService _recognizer = new();
    private FaceDetector? _detector;

    private VideoCapture? _capture;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 40 };
    private int _failedReads;

    private Mat? _currentGray;                          // son işlenen görüntünün gri hali (örnek eklemek için)
    private List<FaceResult> _lastFaces = new();

    // Arayüz
    private readonly Label _lblStatus = new()
    {
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleCenter,
        Font = new Font("Segoe UI", 13, FontStyle.Bold),
        ForeColor = Color.White
    };
    private readonly Label _lblModel = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    private readonly PictureBox _pic = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black };

    private readonly Button _btnStartCamera = new() { Text = "Kamerayı Başlat", Size = new Size(290, 32) };
    private readonly Button _btnStopCamera = new() { Text = "Kamerayı Durdur", Size = new Size(290, 32) };
    private readonly Button _btnOpenImage = new() { Text = "Görüntü Seç...", Size = new Size(290, 32) };

    private readonly TextBox _txtLabel = new() { Width = 290, MaxLength = 30 };
    private readonly CheckBox _chkConsent = new()
    {
        Text = "Örnek alınan kişi gönüllüdür ve yüzünün bu bilgisayarda kaydedilmesini onaylamıştır.",
        AutoSize = false,
        Size = new Size(290, 46)
    };
    private readonly Button _btnAddSample = new() { Text = "Örnek Ekle (görüntüdeki yüz)", Size = new Size(290, 32) };
    private readonly Button _btnTrain = new() { Text = "Modeli Eğit", Size = new Size(290, 32) };
    private readonly Button _btnDeleteSamples = new() { Text = "Tüm Örnekleri Sil", Size = new Size(290, 32) };
    private readonly Label _lblDataset = new() { Size = new Size(290, 44) };
    private readonly NumericUpDown _numThreshold = new() { Minimum = 40, Maximum = 200, Value = 85, Width = 70 };

    private readonly Label _lblResult = new()
    {
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 11, FontStyle.Bold),
        Text = "Kamerayı başlatın veya bir görüntü seçin."
    };

    public MainForm()
    {
        Text = "YMH219 - OpenCV ile Yüz Algılama ve Tanıma";
        ClientSize = new Size(1120, 740);
        MinimumSize = new Size(980, 700);
        StartPosition = FormStartPosition.CenterScreen;

        BuildLayout();
        WireEvents();

        TryLoadDetector();
        RefreshDatasetSummary();

        // Önceden eklenmiş örnekler varsa model açılışta otomatik eğitilir; yetersizse sessizce geçilir.
        try { _recognizer.Train(_dataset); }
        catch (FaceAppException) { }

        UpdateUi();
    }

    // ---------- Arayüz ----------

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Padding = new Padding(10) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 340));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(_lblStatus, 0, 0);
        root.SetColumnSpan(_lblStatus, 2);
        root.Controls.Add(_lblModel, 0, 1);
        root.SetColumnSpan(_lblModel, 2);
        root.Controls.Add(_pic, 0, 2);
        root.Controls.Add(BuildSidePanel(), 1, 2);
        Controls.Add(root);
    }

    private Control BuildSidePanel()
    {
        var side = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        side.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        side.RowStyles.Add(new RowStyle(SizeType.Absolute, 395));
        side.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Kamera / görüntü
        var cameraFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        cameraFlow.Controls.AddRange(new Control[] { _btnStartCamera, _btnStopCamera, _btnOpenImage });
        var cameraGroup = new GroupBox { Text = "Kamera / Görüntü", Dock = DockStyle.Fill };
        cameraGroup.Controls.Add(cameraFlow);

        // Örnek ve eğitim
        var thresholdRow = new FlowLayoutPanel { Size = new Size(290, 30) };
        thresholdRow.Controls.Add(new Label { Text = "Bilinmiyor eşiği (mesafe):", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        thresholdRow.Controls.Add(_numThreshold);

        var sampleFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        sampleFlow.Controls.Add(new Label { Text = "Kişi etiketi (ör. ben, arkadas1):", AutoSize = true });
        sampleFlow.Controls.Add(_txtLabel);
        sampleFlow.Controls.Add(_chkConsent);
        sampleFlow.Controls.Add(_btnAddSample);
        sampleFlow.Controls.Add(_btnTrain);
        sampleFlow.Controls.Add(_btnDeleteSamples);
        sampleFlow.Controls.Add(_lblDataset);
        sampleFlow.Controls.Add(thresholdRow);
        var sampleGroup = new GroupBox { Text = "Yerel örnekler ve eğitim", Dock = DockStyle.Fill };
        sampleGroup.Controls.Add(sampleFlow);

        // Sonuç
        var resultGroup = new GroupBox { Text = "Sonuç", Dock = DockStyle.Fill };
        resultGroup.Controls.Add(_lblResult);

        side.Controls.Add(cameraGroup, 0, 0);
        side.Controls.Add(sampleGroup, 0, 1);
        side.Controls.Add(resultGroup, 0, 2);
        return side;
    }

    private void WireEvents()
    {
        _btnStartCamera.Click += BtnStartCamera_Click;
        _btnStopCamera.Click += (_, _) => { StopCamera(); UpdateUi(); };
        _btnOpenImage.Click += BtnOpenImage_Click;
        _btnAddSample.Click += BtnAddSample_Click;
        _btnTrain.Click += BtnTrain_Click;
        _btnDeleteSamples.Click += BtnDeleteSamples_Click;
        _numThreshold.ValueChanged += (_, _) => _recognizer.Threshold = (double)_numThreshold.Value;
        _timer.Tick += Timer_Tick;
    }

    private void UpdateUi()
    {
        bool cameraOn = _capture is not null;
        _lblStatus.Text = cameraOn ? "● KAMERA AÇIK" : "● KAMERA KAPALI";
        _lblStatus.BackColor = cameraOn ? Color.SeaGreen : Color.SlateGray;
        Text = cameraOn
            ? "YMH219 - OpenCV Yüz Tanıma [KAMERA AÇIK]"
            : "YMH219 - OpenCV Yüz Tanıma [KAMERA KAPALI]";

        _btnStartCamera.Enabled = !cameraOn;
        _btnStopCamera.Enabled = cameraOn;

        string detector = _detector is not null
            ? "Yüz algılama modeli: yüklendi"
            : "Yüz algılama modeli: BULUNAMADI (models klasörüne XML dosyası ekleyin)";
        string recognizer = _recognizer.IsTrained
            ? $"Tanıma modeli: eğitildi ({_recognizer.LabelCount} kişi, {_recognizer.SampleCount} örnek)"
            : "Tanıma modeli: eğitilmedi";
        _lblModel.Text = $"{detector}   |   {recognizer}";
        _lblModel.ForeColor = _detector is null ? Color.Firebrick : Color.DimGray;
    }

    private void RefreshDatasetSummary()
    {
        var counts = _dataset.GetCounts();
        _lblDataset.Text = counts.Count == 0
            ? "Kayıtlı örnek yok."
            : "Kayıtlı örnekler: " + string.Join(", ", counts.Select(kv => $"{kv.Key} ({kv.Value})"));
    }

    // ---------- Model, kamera ----------

    private bool TryLoadDetector()
    {
        if (_detector is not null) return true;

        try
        {
            _detector = new FaceDetector();
            return true;
        }
        catch (FaceAppException ex)
        {
            ShowError(ex.Message);
            return false;
        }
    }

    private void OpenCamera()
    {
        if (_capture is not null) return;

        const string cameraError =
            "Kamera açılamadı. Kameranın bağlı olduğunu, başka bir uygulamanın kullanmadığını ve " +
            "Windows Ayarlar → Gizlilik ve güvenlik → Kamera bölümünde masaüstü uygulamalarına izin verildiğini kontrol edin.";

        VideoCapture? capture = null;
        try
        {
            capture = new VideoCapture(0, VideoCapture.API.DShow);
            if (!capture.IsOpened)
            {
                capture.Dispose();
                capture = new VideoCapture(0);
            }
            if (!capture.IsOpened)
            {
                capture.Dispose();
                throw new FaceAppException(cameraError);
            }
        }
        catch (FaceAppException)
        {
            throw;
        }
        catch (Exception ex)
        {
            capture?.Dispose();
            throw new FaceAppException($"{cameraError}\n\nAyrıntı: {ex.Message}", ex);
        }

        _capture = capture;
        _failedReads = 0;
        _timer.Start();
    }

    private void StopCamera()
    {
        _timer.Stop();
        _capture?.Dispose();
        _capture = null;
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        if (_capture is null) return;

        try
        {
            using var frame = new Mat();
            if (!_capture.Read(frame) || frame.IsEmpty)
            {
                // Tek tük boş kare normaldir; sürekli boşsa kamera kopmuş demektir.
                if (++_failedReads >= MaxFailedReads)
                {
                    StopCamera();
                    UpdateUi();
                    ShowError("Kameradan görüntü alınamıyor. Kamera bağlantısı kopmuş olabilir.");
                }
                return;
            }

            _failedReads = 0;
            ProcessAndShow(frame);
        }
        catch (Exception ex)
        {
            // OpenCV iç hataları (kendi istisna türüyle) uygulamayı çökertmesin.
            StopCamera();
            UpdateUi();
            ShowError($"Görüntü işlenirken hata oluştu: {ex.Message}");
        }
    }

    // ---------- Görüntü işleme ----------

    /// <summary>Görüntüde yüzleri bulur, modelle etiketler, üzerine çizip PictureBox'ta gösterir.</summary>
    private void ProcessAndShow(Mat image)
    {
        var gray = FaceImageHelper.ToGray(image);
        _currentGray?.Dispose();
        _currentGray = gray;

        var faces = new List<FaceResult>();
        if (_detector is not null)
        {
            foreach (Rectangle rect in _detector.Detect(gray))
            {
                Prediction? prediction = null;
                if (_recognizer.IsTrained)
                {
                    using var face = FaceImageHelper.PrepareFace(gray, rect);
                    prediction = _recognizer.Predict(face);
                }
                faces.Add(new FaceResult(rect, prediction));
            }
        }

        _lastFaces = faces;
        ShowImage(image, faces);
        UpdateResultLabel(faces);
    }

    private void ShowImage(Mat image, IReadOnlyList<FaceResult> faces)
    {
        var bitmap = image.ToBitmap();

        // Çizim GDI+ ile yapılır; Türkçe karakterler (ş, ğ, ı...) doğru görünsün.
        using (var g = Graphics.FromImage(bitmap))
        using (var font = new Font("Segoe UI", Math.Max(10f, bitmap.Width / 50f), FontStyle.Bold))
        {
            foreach (var face in faces)
            {
                Color color = face.Prediction is null ? Color.DeepSkyBlue
                    : face.Prediction.IsKnown ? Color.LimeGreen
                    : Color.OrangeRed;

                string text = face.Prediction is null ? "Yüz"
                    : face.Prediction.IsKnown ? $"{face.Prediction.Name} (%{face.Prediction.Confidence:0})"
                    : "Bilinmiyor";

                using var pen = new Pen(color, Math.Max(2f, bitmap.Width / 250f));
                g.DrawRectangle(pen, face.Box);

                SizeF size = g.MeasureString(text, font);
                float y = Math.Max(0f, face.Box.Y - size.Height);
                using var background = new SolidBrush(color);
                g.FillRectangle(background, face.Box.X, y, size.Width, size.Height);
                g.DrawString(text, font, Brushes.Black, face.Box.X, y);
            }
        }

        var old = _pic.Image;
        _pic.Image = bitmap;
        old?.Dispose();
    }

    private void UpdateResultLabel(IReadOnlyList<FaceResult> faces)
    {
        if (faces.Count == 0)
        {
            _lblResult.Text = "Yüz algılanmadı.";
            return;
        }

        var main = faces.OrderByDescending(f => f.Box.Width * f.Box.Height).First();
        string text = $"Algılanan yüz sayısı: {faces.Count}\n\n";

        if (main.Prediction is null)
            text += "Tanıma modeli eğitilmedi; yalnızca yüz algılama aktif.";
        else if (main.Prediction.IsKnown)
            text += $"Tahmin: {main.Prediction.Name}\n" +
                    $"Tahmini güven: %{main.Prediction.Confidence:0}\n" +
                    $"Mesafe: {main.Prediction.Distance:0.0} (düşük = daha benzer)";
        else
            text += $"Tahmin: Bilinmiyor\n" +
                    $"En yakın mesafe: {main.Prediction.Distance:0.0}\n" +
                    $"(eşik: {_recognizer.Threshold:0})";

        _lblResult.Text = text;
    }

    // ---------- Buton olayları ----------

    private void BtnStartCamera_Click(object? sender, EventArgs e)
    {
        if (!TryLoadDetector()) { UpdateUi(); return; }

        try
        {
            OpenCamera();
        }
        catch (FaceAppException ex)
        {
            ShowError(ex.Message);
        }
        UpdateUi();
    }

    private void BtnOpenImage_Click(object? sender, EventArgs e)
    {
        if (!TryLoadDetector()) { UpdateUi(); return; }

        using var dialog = new OpenFileDialog
        {
            Title = "Görüntü seç",
            Filter = "Görüntü dosyaları (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp|Tüm dosyalar (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        StopCamera();

        try
        {
            using var bitmap = new Bitmap(dialog.FileName);
            using var mat = bitmap.ToMat();

            using var resized = new Mat();
            Mat source = mat;
            if (mat.Width > MaxImageWidth)
            {
                double scale = (double)MaxImageWidth / mat.Width;
                CvInvoke.Resize(mat, resized, Size.Empty, scale, scale);
                source = resized;
            }

            ProcessAndShow(source);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or ExternalException or FaceAppException)
        {
            ShowError($"Görüntü açılamadı veya işlenemedi: {ex.Message}");
        }
        UpdateUi();
    }

    private void BtnAddSample_Click(object? sender, EventArgs e)
    {
        string label = FaceDataset.SanitizeLabel(_txtLabel.Text);
        if (label.Length == 0)
        {
            ShowWarning("Önce kişi etiketini yazın (harf, rakam, _ veya - kullanılabilir).");
            return;
        }
        if (!_chkConsent.Checked)
        {
            ShowWarning("Örnek kaydetmeden önce kişinin gönüllü olduğunu ve kaydı onayladığını işaretleyin.");
            return;
        }
        if (_currentGray is null || _lastFaces.Count == 0)
        {
            ShowWarning("Görüntüde yüz algılanmadı. Kamerayı başlatıp yüzünüzü gösterin veya yüz içeren bir görüntü seçin.");
            return;
        }

        var largest = _lastFaces.OrderByDescending(f => f.Box.Width * f.Box.Height).First();
        try
        {
            using var face = FaceImageHelper.PrepareFace(_currentGray, largest.Box);
            _dataset.SaveSample(label, face);
            RefreshDatasetSummary();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ExternalException or FaceAppException)
        {
            ShowError($"Örnek kaydedilemedi: {ex.Message}");
        }
    }

    private void BtnTrain_Click(object? sender, EventArgs e)
    {
        try
        {
            var summary = _recognizer.Train(_dataset);
            MessageBox.Show($"Model eğitildi: {summary.LabelCount} kişi, {summary.SampleCount} örnek.",
                "Eğitim tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (FaceAppException ex)
        {
            ShowError(ex.Message);
        }
        UpdateUi();
    }

    private void BtnDeleteSamples_Click(object? sender, EventArgs e)
    {
        var answer = MessageBox.Show(
            $"Kayıtlı tüm yüz örnekleri silinecek:\n{_dataset.RootPath}\n\nDevam edilsin mi?",
            "Örnekleri sil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (answer != DialogResult.Yes)
            return;

        try
        {
            _dataset.DeleteAll();
            _recognizer.Reset();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError($"Örnekler silinemedi: {ex.Message}");
        }
        RefreshDatasetSummary();
        UpdateUi();
    }

    // ---------- Yardımcılar ----------

    private static void ShowError(string message) =>
        MessageBox.Show(message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);

    private static void ShowWarning(string message) =>
        MessageBox.Show(message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        StopCamera();
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            _capture?.Dispose();
            _currentGray?.Dispose();
            _detector?.Dispose();
            _recognizer.Dispose();
            _pic.Image?.Dispose();
        }
        base.Dispose(disposing);
    }
}
