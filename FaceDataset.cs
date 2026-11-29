using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Emgu.CV;
using Emgu.CV.CvEnum;

namespace FaceRecognitionApp;

/// <summary>
/// Yerel örnek yüz kümesi: faces/&lt;etiket&gt;/*.png biçiminde saklanır.
/// Klasör Belgeler içindedir; GitHub deposuna girmez.
/// </summary>
public class FaceDataset
{
    public string RootPath { get; }

    public FaceDataset(string? rootPath = null)
    {
        RootPath = rootPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "YMH219-FaceRecognition", "faces");
    }

    /// <summary>Etiketi temizler: boşluklar '_' olur, harf/rakam/_/- dışındakiler atılır, en çok 30 karakter.</summary>
    public static string SanitizeLabel(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";

        var chars = raw.Trim().Replace(' ', '_')
            .Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-')
            .Take(30)
            .ToArray();
        return new string(chars);
    }

    /// <summary>Hazırlanmış (100x100 gri) yüzü PNG olarak kaydeder ve dosya yolunu döndürür.</summary>
    public string SaveSample(string label, Mat preparedGrayFace)
    {
        string dir = Path.Combine(RootPath, label);
        Directory.CreateDirectory(dir);

        string path = Path.Combine(dir, $"{DateTime.Now:yyyyMMdd_HHmmss_fff}.png");

        // 24 bit renkli olarak kaydedilir; böylece geri okuma en yaygın biçimle yapılır.
        using var bgr = new Mat();
        CvInvoke.CvtColor(preparedGrayFace, bgr, ColorConversion.Gray2Bgr);
        using var bitmap = bgr.ToBitmap();
        bitmap.Save(path, ImageFormat.Png);
        return path;
    }

    /// <summary>Etiket başına örnek sayısı (dosyalar yüklenmeden).</summary>
    public SortedDictionary<string, int> GetCounts()
    {
        var counts = new SortedDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(RootPath)) return counts;

        foreach (string dir in Directory.GetDirectories(RootPath))
            counts[Path.GetFileName(dir)] = Directory.GetFiles(dir, "*.png").Length;

        return counts;
    }

    /// <summary>Tüm örnekleri gri Mat olarak yükler. Dönen Mat'lerin Dispose edilmesi çağırana aittir.</summary>
    public List<(string Label, Mat Face)> LoadAll()
    {
        var samples = new List<(string, Mat)>();
        if (!Directory.Exists(RootPath)) return samples;

        foreach (string dir in Directory.GetDirectories(RootPath).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
        {
            string label = Path.GetFileName(dir);
            foreach (string file in Directory.GetFiles(dir, "*.png"))
            {
                try
                {
                    using var bitmap = new Bitmap(file);
                    using var mat = bitmap.ToMat();
                    samples.Add((label, FaceImageHelper.ToGray(mat)));
                }
                catch (Exception ex) when (ex is ArgumentException or IOException or ExternalException or FaceAppException)
                {
                    // Bozuk bir örnek dosyası tüm eğitimi durdurmamalı; atlanır.
                }
            }
        }
        return samples;
    }

    /// <summary>Tüm yerel örnekleri siler.</summary>
    public void DeleteAll()
    {
        if (Directory.Exists(RootPath))
            Directory.Delete(RootPath, recursive: true);
    }
}
