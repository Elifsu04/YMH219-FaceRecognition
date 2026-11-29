namespace FaceRecognitionApp;

/// <summary>Bir yüz için tanıma tahmini. Distance: LBPH mesafesi (düşük = daha benzer).</summary>
public record Prediction(string Name, double Distance, bool IsKnown)
{
    /// <summary>Mesafeden türetilen yaklaşık güven yüzdesi (0-100). Yalnızca gösterim içindir.</summary>
    public double Confidence => Math.Clamp(100 - Distance, 0, 100);
}

/// <summary>Görüntüde algılanan bir yüz: konumu ve (model eğitilmişse) tahmini.</summary>
public record FaceResult(Rectangle Box, Prediction? Prediction);
