# Fırat Face Lab

Kamera veya dosyadan alınan görüntüde yüz algılar. Kullanıcı etiketli yerel örneklerle model eğittiğinde her bölge için bir tahmin ve LBPH uzaklığı gösterir.

**YMH219 Nesne Tabanlı Programlama** · Muhammed AHMED · 250541604

## Kullanılan teknolojiler

C#, .NET 10 ve Windows Forms. OpenCvSharp4.Windows 4.10.0.20240616, OpenCV Haar Cascade ve LBPHFaceRecognizer. İşlem cihaz üzerinde yapılır.

## Kurulum ve çalıştırma

Windows 10/11 x64 üzerinde Git ve .NET 10 SDK gerekir. SDK kurulumunu `dotnet --list-sdks` ile kontrol edebilirsiniz. [Microsoft .NET 10 indirmeleri](https://dotnet.microsoft.com/download/dotnet/10.0)

```powershell
git clone https://github.com/MuhammedAHMED7/YMH219-FaceRecognition.git
cd YMH219-FaceRecognition
dotnet restore
dotnet build -c Release
dotnet run -c Release --no-build
```

Visual Studio'da .NET 10 destekli bir sürüm ve **.NET masaüstü geliştirme** iş yüküyle `FaceRecognition.csproj` dosyasını açıp F5'e basabilirsiniz.

### OpenCV ve kamera

Haar modeli ve sentetik örnekler proje ile gelir. Modelin lisans bildirimi XML dosyasının başındadır. Windows x64 ve Microsoft Visual C++ 2015–2022 x64 çalışma zamanı gerekir. Kamera kullanımı için Windows gizlilik ayarlarında masaüstü uygulamalarının kamera erişimini açın. Kamera olmadan görüntü seçimi ve sentetik demo çalışır. [OpenCV model kaynağı](https://github.com/opencv/opencv/blob/4.10.0/data/haarcascades/haarcascade_frontalface_default.xml)

### Örnek görüntülerin kaynağı

`Assets/Demo` altındaki altı görsel bu ders projesi için yerleşik ImageGen ile üretildi ve kurgusal yetişkinleri gösteriyor. Altı karelik çıktı ayrı dosyalara bölündü. Proje dokümantasyonunda ve ders gösteriminde paylaşılabilir. Eğitim dosyalarında `egitim1` ve `egitim2`, ayrılmış test dosyalarında `test` eki bulunur.

<details><summary>Üretimde kullanılan istem</summary>

A 3-column by 2-row contact sheet of exactly SIX square studio portraits as test fixtures for a computer vision class. Top row: same entirely fictional adult woman, thick dark brows, short black bob, oval face, in three distinct photographic takes (neutral, small smile, head slightly tilted). Bottom row: same entirely fictional older adult man, broad jaw, short silver hair, full dense gray beard, in three distinct photographic takes (neutral, small smile, head slightly tilted). Each looks directly into camera with both eyes clearly visible, frontal. Center full face in each exact equally sized tile. Natural bright light, plain neutral teal-gray background, straight-on head and shoulders. No borders or gaps, no captions, no text, no actual people or famous likenesses. Wide 3:2 contact sheet.

</details>

## Temel özellikler ve kullanım

1. **Sentetik demo** dört eğitim karesini yükler. Sağda Ada ve Ege için ikişer örnek, altta “Algılama” durumu görünür. Sarı çerçeve algılanan yüzü belirtir.
2. **Modeli eğit** ile LBPH modelini üretin. Yeşil çerçeve ile birlikte altta etiket ve uzaklık görünür. **Test karesi** eğitim dışında tutulan Ada görselini açar. İkinci bağımsız test için **Görüntü seç** ile `Assets/Demo/Ege-test.jpg` dosyasını açın.
3. Kendi çalışmanız için **Yerel örnekler** düğmesine basın. Yalnız izinli bir görsel seçin veya **Kamera başlat** ile kendi kameranızı açın. Tek yüz görünen bir karede ad yazıp **Örnek ekle** düğmesine basın. **Kamera durdur** son kareyi incelemek için ekranda tutar.
4. Aynı kişi için listeden var olan adı seçip farklı bir kare ekleyin. Büyük/küçük harf ve baştaki/sondaki boşluklar ayrı etiket açmaz. Aynı normalleştirilmiş kare iki kez eklenemez. Her etiket için en az iki farklı kare ve en az iki etiket gerekir. Sağ panel kalan eksiği gösterir.
5. Yeni örnek ekleyince önceki eğitim geçersizleşir. **Modeli eğit** düğmesine yeniden basın ve eğitimde kullanılmamış bir görselle deneyin.

Her yüzün kendi çerçevesinde algılama numarası veya tahmin edilen ad ile LBPH uzaklığı gösterilir. Kamera başlatma ve kare okuma arka planda çalışır.

## Sınıflar ve sorumluluklar

`FaceLab` algılama, kırpma, 120×120 gri tonlu normalleştirme, etiketli örnekleri saklama ve LBPH eğitimini yönetir. `MainForm` kamera ömrünü, seçili görüntüyü ve algılama/tanıma durumunu yönetir. Kişisel örnekler `%LOCALAPPDATA%\YMH219\FaceLab\samples` altında saklanır. Model bellekte eğitilir. Sentetik demo ayrı bir bellek koleksiyonuyla çalışır.

## Ekran görüntüleri

![Eğitim öncesi sarı algılama çerçevesi ve iki etiket](docs/ekran-1.png)

![Eğitim dışındaki Ege karesinde tanıma sonucu](docs/ekran-2.png)

## Test ve bilinen sınırlamalar

Ada ve Ege için ikişer eğitim karesi kullanıldı. Her sınıfın üçüncü, eğitimde kullanılmamış karesi doğru etiketlendi. LBPH uzaklığı Ada için 77,3 ve Ege için 75,0 çıktı. Daha küçük uzaklık daha yakın eşleşmedir. 90 üzeri “Bilinmiyor” olarak gösterilir. Bu değer bir olasılık veya doğruluk yüzdesi değildir. İki sentetik örnekteki sonuç gerçek dünyada güvenilir kimlik doğrulama ölçümü sağlamaz.

İlk sürümde kamera başlatma, kare alma ve durdurma sınandı. Güncel sürümde iki ayrılmış test görseli doğru etiketlendi. Son fiziksel kamera denemesi sırasında Windows beklenmedik şekilde yeniden başladı. Yeni kamera okuma yolunun fiziksel aygıtla uçtan uca doğrulaması açık. Kişisel görüntü kaydedilmedi. Aynı etiketin farklı büyük/küçük harflerle girilmesi, tekrar kare engeli ve örneklerin diskte saklanıp yeniden açılması sentetik veriyle sınandı. Algılayıcı en iyi önden görülen yüzlerde çalışır.
