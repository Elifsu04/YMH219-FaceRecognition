using Emgu.CV;
using Emgu.CV.Face;
using Emgu.CV.Util;

namespace FaceRecognitionApp;

/// <summary>Eğitim sonucu özeti.</summary>
public record TrainingSummary(int LabelCount, int SampleCount);

/// <summary>
/// LBPH (Local Binary Patterns Histograms) yüz tanıma modeli: yerel örnek kümesiyle eğitilir,
/// yüz görüntüsü için en yakın etiketi ve mesafeyi döndürür.
/// </summary>
public class FaceRecognizerService : IDisposable
{
    private const int MinSamplesPerLabel = 3;

    private LBPHFaceRecognizer? _recognizer;
    private List<string> _labels = new();

    public bool IsTrained => _recognizer is not null;
    public int LabelCount => _labels.Count;
    public int SampleCount { get; private set; }

    /// <summary>Bu mesafenin üstündeki tahminler "Bilinmiyor" sayılır (LBPH'de düşük mesafe = daha benzer).</summary>
    public double Threshold { get; set; } = 85;

    /// <summary>Örnek kümesiyle modeli eğitir. Yetersiz veri veya hata durumunda FaceAppException fırlatır.</summary>
    public TrainingSummary Train(FaceDataset dataset)
    {
        var samples = dataset.LoadAll();
        try
        {
            var labels = samples.Select(s => s.Label).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (labels.Count < 2)
                throw new FaceAppException(
                    "Eğitim için en az 2 farklı etiket (kişi) gerekir.\n" +
                    "Her etiket için birkaç örnek ekleyin (ör. kendi yüzünüzün farklı açıları).");

            foreach (string label in labels)
            {
                int count = samples.Count(s => s.Label.Equals(label, StringComparison.OrdinalIgnoreCase));
                if (count < MinSamplesPerLabel)
                    throw new FaceAppException(
                        $"'{label}' için yalnızca {count} örnek var. Her etiket için en az {MinSamplesPerLabel} örnek ekleyin " +
                        "(farklı açı ve ışıkla 8-10 örnek daha iyi sonuç verir).");
            }

            using var images = new VectorOfMat();
            var ids = new int[samples.Count];
            for (int i = 0; i < samples.Count; i++)
            {
                images.Push(samples[i].Face);
                ids[i] = labels.FindIndex(l => l.Equals(samples[i].Label, StringComparison.OrdinalIgnoreCase));
            }
            using var idVector = new VectorOfInt(ids);

            LBPHFaceRecognizer? recognizer = null;
            try
            {
                recognizer = new LBPHFaceRecognizer(1, 8, 8, 8, double.MaxValue);
                recognizer.Train(images, idVector);
            }
            catch (Exception ex)
            {
                // OpenCV'nin kendi istisna türü olduğundan genel yakalanır ve anlaşılır mesaja çevrilir.
                recognizer?.Dispose();
                throw new FaceAppException($"Model eğitilemedi: {ex.Message}", ex);
            }

            _recognizer?.Dispose();
            _recognizer = recognizer;
            _labels = labels;
            SampleCount = samples.Count;
            return new TrainingSummary(labels.Count, samples.Count);
        }
        finally
        {
            foreach (var sample in samples)
                sample.Face.Dispose();
        }
    }

    /// <summary>Hazırlanmış (100x100 gri) yüz için en yakın etiketi bulur.</summary>
    public Prediction Predict(Mat preparedFace)
    {
        if (_recognizer is null)
            throw new FaceAppException("Tanıma modeli henüz eğitilmedi.");

        var result = _recognizer.Predict(preparedFace);

        bool known = result.Label >= 0 && result.Label < _labels.Count && result.Distance <= Threshold;
        string name = known ? _labels[result.Label] : "Bilinmiyor";
        return new Prediction(name, result.Distance, known);
    }

    /// <summary>Eğitilmiş modeli siler (örnekler silindiğinde kullanılır).</summary>
    public void Reset()
    {
        _recognizer?.Dispose();
        _recognizer = null;
        _labels = new List<string>();
        SampleCount = 0;
    }

    public void Dispose() => Reset();
}
