# BLOX3D

**BLOX3D**, 1x1x2 boyutlu bir bloğu kare platformlar üzerinde yuvarlayarak hedef tile'a dik şekilde ulaştırmaya çalıştığınız 3D puzzle oyunudur. Oyun, klasik blok yuvarlama fikrini modern bir Unity/URP sunumu, ilerlemeli level sistemi, mekanik çeşitliliği, ipucu sistemi ve kayıt sistemiyle tamamlar.

Oyuncu her hamlede bloğun sadece pozisyonunu değil, yönelimini de düşünmek zorundadır. Bazı tile'lar blok dik durduğunda çalışır, bazıları yanlış yönelimde cezalandırır, bazı yollar ise buton-köprü ilişkisi veya teleport bağlantılarıyla açılır.

## Oyun Özeti

- 60 oynanabilir level
- Kademe kademe zorlaşan puzzle akışı
- Button + Bridge, Heavy Button, Teleport ve Fragile Tile mekanikleri
- Undo, restart, hint ve pause sistemleri
- Level select, continue, save ve yıldız sistemi
- Türkçe / İngilizce dil desteği
- Level boyutuna göre otomatik kamera ve arka plan ölçekleme
- Unity URP tabanlı sade ve okunabilir 3D görsel yapı

## Temel Mekanikler

**Blok yuvarlama:** Oyuncu bloğu dört yönde yuvarlar. Blok üç mantıksal durumda tutulur: `Standing`, `LyingX`, `LyingZ`. Bu sayede oyun hem fizik simülasyonuna bağımlı kalmaz hem de her hamle deterministik olur.

**Goal Tile:** Level, blok hedef tile üzerinde dik durduğunda tamamlanır. Blok hedefe yatarak gelirse level bitmez.

**Button + Bridge:** Button tile ilgili bridge grubunu açar. Bridge kapalıyken geçilebilir platform sayılmaz. Validator, bridge kullanılan level'larda butona basmadan hedefe gidilememesini kontrol eder.

**Heavy Button:** Normal button'dan farklı olarak sadece blok dik durumdayken aktive olur. Bu mekanik oyuncuya yönelim planlaması yaptırır.

**Teleport:** Teleport tile, blok dik durumdayken oyuncuyu hedef pozisyona taşır ve yönelimi korur. Validator, teleport kullanılan level'larda teleport'un gerçekten gerekli olduğunu kontrol eder.

**Fragile Tile:** Fragile tile, blok dik durduğunda kırılır ve oyuncuyu düşürür. Çözüm rotası bu tile'ları güvenli yönelimle geçecek şekilde tasarlanır.

## Kodlama Yaklaşımı

Oyunun ana fikri fizik tabanlı rastgele davranış yerine grid tabanlı, deterministik bir puzzle sistemi kurmak oldu. Böylece her level doğrulanabilir, hint sistemi doğru state üzerinden çalışabilir ve mekanikler güvenli şekilde simüle edilebilir.

### Blok Hareketi

`BlockController`, bloğun aktif grid pozisyonunu ve yönelimini tutar. Hamle geldiğinde önce mantıksal sonraki state hesaplanır, ardından görsel olarak blok pivot etrafında döndürülür.

Basitleştirilmiş akış:

```csharp
CalculateNextState(direction, out nextGridPosition, out nextOrientation);
transform.RotateAround(pivot, axis, deltaAngle);
currentGridPosition = nextGridPosition;
currentOrientation = nextOrientation;
SnapToLogicalState();
```

Bu yapı sayesinde oyun hissi smooth kalırken, asıl puzzle kuralları tamamen grid state üzerinden kontrol edilir.

### Level ve Map Üretimi

Level verileri `LevelDatabase` içinde üretilir. Her level şu bilgileri taşır:

- başlangıç pozisyonu
- başlangıç yönelimi
- hedef pozisyonu
- tile listesi
- özel tile listesi
- çözüm hamleleri
- par move count
- zorluk ve tema bilgisi
- mekanik ipucu anahtarları

Level üretiminde önce çözüm rotası oluşturulur. Sonra bu rotanın kapladığı grid pozisyonlarından tile haritası çıkarılır. Daha sonra level bandına göre bridge, teleport, fragile veya heavy button gibi mekanikler eklenir.

Bu yaklaşımın avantajı şu: Map önce görsel olarak çizilmiyor; önce oynanabilir ve çözülebilir bir rota üretiliyor, sonra sahne o rotadan kuruluyor.

### Level Validator

Projede önemli bir parça `Tools > Validate BLOX3D Levels` komutudur. Validator tüm levelleri simüle eder ve hatalı tasarımları yakalar.

Kontrol edilen başlıca şeyler:

- 60 levelin tamamı üretilebiliyor mu?
- Start ve goal tile geçerli mi?
- Çözüm hamleleri leveli gerçekten bitiriyor mu?
- Blok kapalı bridge üstünden geçmeye çalışıyor mu?
- Button kullanılmadan bridge level bitirilebiliyor mu?
- Teleport level'da teleport gerçekten gerekli mi?
- Fragile tile yanlış yönelimde kırılıyor mu?
- Hint replay state listesi çözümle uyumlu mu?
- Kamera ve arka plan level bounds'a göre güvenli mi?

Başarılı sonuç:

```text
All BLOX3D levels have safe visual framing.
All BLOX3D levels validated successfully. Total levels: 60
```

### Kamera ve Görsel Çerçeveleme

`LevelVisualFrameManager`, aktif level'in tüm X/Z bounds bilgisini hesaplar. Bu tek bounds sonucu arka plan, grid overlay ve kamera framing için kullanılır.

Arka plan bilinçli olarak levelden büyük tutulur:

```csharp
safeSize = Mathf.Max(300f, maxDimension * 8f);
```

`CameraFollow`, aynı bounds bilgisini okuyarak küçük levellerde fazla yakınlaşmadan, büyük levellerde ise parkuru ekrana sığdıracak şekilde kamera mesafesini ayarlar. Böylece geç oyun haritaları ekranda çok küçük kalmaz, küçük haritalar da gereksiz uzak görünmez.

### Save, Progression ve Dil

Progression sistemi `SaveManager` üzerinden `PlayerPrefs` ile saklanır. Oyuncu level tamamladıkça sonraki level açılır, son oynanan level kaydedilir ve en iyi sonuçlar tutulur.

Tutulan bilgiler:

- açılmış en yüksek level
- son oynanan level
- en iyi hamle sayısı
- en iyi süre
- yıldız sonucu
- seçili dil

Dil sistemi `LocalizationManager` üzerinden çalışır. UI metinleri Türkçe ve İngilizce olarak desteklenir.

## Kontroller

- `WASD` veya ok tuşları: Hareket
- `Z`: Undo
- `R`: Restart
- `H`: Hint
- `ESC`: Pause
- Mouse: UI butonları

## Proje Yapısı

```text
Assets/_Project/Scenes
MainMenu ve gameplay sahneleri

Assets/_Project/Scripts/Gameplay
Level data, level database, tile mekanikleri

Assets/_Project/Scripts/Managers
Save, localization ve scene yönetimi

Assets/_Project/Scripts/UI
Main menu, pause menu, settings ve gameplay UI

Assets/_Project/Scripts/Effects
Kamera, visual frame, win/fall feedback ve hint görselleri

Assets/_Project/Materials
Tile, player, theme ve efekt materialleri
```

## Unity'de Açma

Önerilen Unity sürümü:

```text
Unity 6000.0.72f1
```

Kurulum:

1. Repoyu clone'layın veya indirin.
2. Unity Hub ile proje klasörünü açın.
3. Unity ilk açılışta `Library` klasörünü yeniden oluşturacaktır.
4. `Assets/_Project/Scenes/MainMenu.unity` sahnesini açın.
5. Play tuşuna basın.

Level sistemi veya sahneler yeniden kurulacaksa:

```text
Tools > Upgrade BLOX3D Levels
Tools > Validate BLOX3D Levels
```

## Yayın Notu

Repo, Unity kaynak projesini içerir. `Library`, `Logs`, `obj`, build klasörleri ve zip dosyaları bilinçli olarak GitHub'a eklenmez. Bu klasörler Unity tarafından yerelde yeniden oluşturulur.

Oyuncuya direkt çalıştırılabilir sürüm vermek için ayrıca Windows, WebGL veya Android build alınmalı ve GitHub Releases bölümüne yüklenmelidir.
