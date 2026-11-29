using Emgu.CV;
using Emgu.CV.CvEnum;

namespace FaceRecognitionApp;

/// <summary>Görüntü hazırlama yardımcıları: gri tonlamaya çevirme ve yüz bölgesini standart boyuta getirme.</summary>
public static class FaceImageHelper
{
    /// <summary>Tanıma ve eğitimde kullanılan sabit yüz boyutu (piksel).</summary>
    public const int FaceSize = 100;

    /// <summary>Herhangi bir kanal sayısındaki görüntüyü yeni bir gri Mat olarak döndürür. Çağıran Dispose eder.</summary>
    public static Mat ToGray(Mat source)
    {
        var gray = new Mat();
        switch (source.NumberOfChannels)
        {
            case 1:
                source.CopyTo(gray);
                break;
            case 3:
                CvInvoke.CvtColor(source, gray, ColorConversion.Bgr2Gray);
                break;
            case 4:
                CvInvoke.CvtColor(source, gray, ColorConversion.Bgra2Gray);
                break;
            default:
                gray.Dispose();
                throw new FaceAppException("Desteklenmeyen görüntü biçimi.");
        }
        return gray;
    }

    /// <summary>Yüz bölgesini kırpar, 100x100'e getirir ve histogram eşitler. Çağıran Dispose eder.</summary>
    public static Mat PrepareFace(Mat gray, Rectangle faceRect)
    {
        var safeRect = Rectangle.Intersect(faceRect, new Rectangle(0, 0, gray.Width, gray.Height));
        if (safeRect.Width < 2 || safeRect.Height < 2)
            throw new FaceAppException("Yüz bölgesi görüntünün dışında kaldı.");

        using var roi = new Mat(gray, safeRect);
        using var resized = new Mat();
        CvInvoke.Resize(roi, resized, new Size(FaceSize, FaceSize));

        var equalized = new Mat();
        CvInvoke.EqualizeHist(resized, equalized);
        return equalized;
    }
}
