using Emgu.CV;

namespace FaceRecognitionApp;

/// <summary>Haar cascade modeliyle görüntüdeki yüz bölgelerini bulur.</summary>
public class FaceDetector : IDisposable
{
    public const string ModelFileName = "haarcascade_frontalface_default.xml";

    public static string ModelPath => Path.Combine(AppContext.BaseDirectory, "models", ModelFileName);

    private readonly CascadeClassifier _cascade;

    /// <summary>Modeli yükler. Dosya yoksa veya bozuksa FaceAppException fırlatır.</summary>
    public FaceDetector()
    {
        if (!File.Exists(ModelPath))
        {
            throw new FaceAppException(
                "Yüz algılama modeli bulunamadı.\n\n" +
                $"Gerekli dosya: {ModelFileName}\n" +
                "Bu dosyayı OpenCV deposundan indirin (data/haarcascades klasörü):\n" +
                "https://github.com/opencv/opencv/tree/4.x/data/haarcascades\n\n" +
                "Proje klasöründeki 'models' klasörüne kopyalayıp uygulamayı yeniden derleyin.\n" +
                $"(Beklenen konum: {ModelPath})");
        }

        try
        {
            _cascade = new CascadeClassifier(ModelPath);
        }
        catch (Exception ex)
        {
            // OpenCV yükleme hataları için özel bir istisna türü kullanır; kullanıcıya anlaşılır mesaja çevrilir.
            throw new FaceAppException(
                $"Yüz algılama modeli yüklenemedi (dosya bozuk olabilir): {ex.Message}", ex);
        }
    }

    /// <summary>Gri görüntüdeki yüz dikdörtgenlerini döndürür.</summary>
    public Rectangle[] Detect(Mat gray)
    {
        using var equalized = new Mat();
        CvInvoke.EqualizeHist(gray, equalized);
        return _cascade.DetectMultiScale(equalized, 1.1, 5, new Size(60, 60));
    }

    public void Dispose() => _cascade.Dispose();
}
