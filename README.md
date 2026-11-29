# YMH219-FaceRecognition

Nesne Tabanlı Programlama (YMH219) dersi için geliştirilmiş, **OpenCV (Emgu CV)** ile yüz algılama ve küçük bir yerel örnek kümesi üzerinde temel yüz tanıma/etiketleme demonstrasyonu yapan Windows Forms uygulaması.

**Öğrenci:** Elif su KANSU

**Öğrenci No:** 250541004

## Kapsam ve Güvenlik Sınırı

Bu çalışma **yalnızca ders kapsamında, yerel ve gönüllü örneklerle** yapılmıştır:

- Örnekler yalnızca öğrencinin kendisinden veya onayını veren gönüllülerden alınır; örnek eklerken onay kutusu işaretlenmek zorundadır.
- Örnek görüntüler bu bilgisayarda `Belgeler\YMH219-FaceRecognition\faces` klasöründe saklanır, **GitHub deposuna eklenmez** ve ağ üzerinden gönderilmez.
- Kamerada izinsiz kimlik takibi, gizli görüntü toplama veya uzaktan izleme yapılmaz; kamera yalnızca kullanıcı **Kamerayı Başlat** dediğinde açılır ve arayüzde **KAMERA AÇIK** olarak gösterilir.
- **Tüm Örnekleri Sil** butonuyla kayıtlı örnekler tek adımda silinebilir.

## Proje Amacı

Harici bir kütüphane (Emgu CV) kullanarak kameradan veya dosyadan görüntü almak, yüz bölgesini tespit etmek ve küçük bir yerel örnek kümesiyle etiket tahmini yapmak; sınıf/metot tasarımı, hata yönetimi ve arayüz güncellemesini (PictureBox) uygulamak.

## Kullanılan Teknolojiler

- C# / .NET 10 (`net10.0-windows`), Windows Forms
- **Emgu CV** (OpenCV'nin .NET sarmalayıcısı): `Emgu.CV`, `Emgu.CV.Bitmap`, `Emgu.CV.runtime.windows` (NuGet)
- **Haar cascade** (`haarcascade_frontalface_default.xml`) ile yüz algılama
- **LBPH** (`LBPHFaceRecognizer`) ile yüz tanıma
- Visual Studio 2026

## Kurulum ve Çalıştırma

1. Depoyu klonlayın: `git clone https://github.com/Elifsu04/YMH219-FaceRecognition.git`
2. **Model dosyasını ekleyin:** `haarcascade_frontalface_default.xml` dosyasını [OpenCV deposundan](https://github.com/opencv/opencv/tree/4.x/data/haarcascades) indirip projedeki `models` klasörüne koyun (ayrıntı: `models/NASIL_EKLENIR.txt`). Dosya yoksa uygulama bunu hata mesajıyla bildirir.
3. `YMH219-FaceRecognition.csproj` dosyasını Visual Studio ile açın. NuGet paketleri ilk derlemede otomatik indirilir (internet gerekir).
4. `F5` ile çalıştırın.

Gereksinimler: Windows, .NET 10 SDK, web kamerası (kamera yoksa **Görüntü Seç** ile dosyadan denenebilir).

## Kullanım

1. **Kamerayı Başlat** ile görüntüyü açın; yüz algılanınca etrafında dikdörtgen çizilir (mavi: algılandı, yeşil: tanındı, kırmızı: bilinmiyor). Kamera yoksa **Görüntü Seç...** ile bir resim açın.
2. **Örnek ekleme:** Kişi etiketini yazın (ör. `ben`), gönüllülük onay kutusunu işaretleyin ve yüz görünürken **Örnek Ekle** butonuna basın. Her etiket için farklı açı ve ışıkla 8-10 örnek ekleyin.
3. **En az iki farklı etiketle** (iki gönüllü ya da kendi yüzünüzün iki farklı örnek grubu) **Modeli Eğit**'e basın.
4. Eğitimden sonra algılanan yüzlerin üzerinde **etiket ve tahmini güven**, sağ panelde mesafe değeri görünür. *Bilinmiyor eşiği* ayarıyla duyarlılık değiştirilebilir (LBPH'de düşük mesafe = daha benzer).

## Temel Özellikler

- Kamera görüntüsü veya seçilen resim uygulama içinde (PictureBox) gösterilir
- Yüz bölgesi dikdörtgenle işaretlenir
- En az iki etiketle yerel LBPH tanıma; etiket, güven ve mesafe gösterilir
- Kamera Başlat / Durdur ve Görüntü Seç işlevleri
- Kamera veya model dosyası bulunamazsa, kamera koparsa, resim açılamazsa veya eğitim verisi yetersizse anlaşılır hata mesajı (uygulama kapanmaz)
- Aktif durum bandı: **KAMERA AÇIK / KAMERA KAPALI**; model durumu (algılama modeli yüklendi mi, tanıma modeli eğitildi mi)

## Sınıf Yapısı

| Sınıf | Görev |
|---|---|
| `FaceDetector` | Haar cascade modelini yükler, görüntüdeki yüz dikdörtgenlerini bulur |
| `FaceRecognizerService` | LBPH modelini eğitir, yüz için en yakın etiketi ve mesafeyi verir |
| `FaceDataset` | Yerel örnek klasörünü yönetir (kaydetme, yükleme, sayma, silme) |
| `FaceImageHelper` | Gri tonlama, yüz kırpma/boyutlandırma/histogram eşitleme |
| `Prediction`, `FaceResult`, `TrainingSummary` | Sonuç veri tipleri (`record`) |
| `FaceAppException` | Kullanıcıya gösterilecek anlaşılır hata |
| `MainForm` | Arayüz, kamera döngüsü (`Timer`), çizim |

## Ekran Görüntüleri

![Yüz algılama 1](screenshots/algilama1.png)
![Yüz algılama 2](screenshots/algilama2.png)
![Yüz tanıma 1 (etiket ve güven)](screenshots/tanima1.png)
![Yüz tanıma 2 (etiket ve güven)](screenshots/tanima2.png)

## Bilinen Sınırlamalar / Geliştirme Notları

- Haar cascade yalnızca karşıdan bakan, iyi aydınlatılmış yüzlerde iyi çalışır; LBPH az örnekle ve ışık değişiminde hata yapabilir. Bu bir **demonstrasyondur**, güvenilir kimlik doğrulama sistemi değildir.
- "Güven yüzdesi" LBPH mesafesinden türetilen yaklaşık bir gösterimdir (`100 - mesafe`).
- Tanıma modeli diske kaydedilmez; uygulama açılışında yerel örneklerden yeniden eğitilir.
- Ekran görüntülerinde yalnızca kendiniz veya onay veren gönüllüler görünmelidir.
