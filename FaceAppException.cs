namespace FaceRecognitionApp;

/// <summary>Kamera, model dosyası veya eğitim sırasında oluşan, kullanıcıya gösterilecek anlaşılır hata.</summary>
public class FaceAppException : Exception
{
    public FaceAppException(string message) : base(message) { }

    public FaceAppException(string message, Exception inner) : base(message, inner) { }
}
