# BLOX3D

BLOX3D, 1x1x2 boyutlu bir prizma blogu kare platformlar uzerinde yuvarlayarak parlayan hedef tile'a dik sekilde ulastirmaya calistigin 3D puzzle oyunudur.

Bu surumun ana sistemleri:

- 60 oynanabilir level
- Daha kaliteli, donus ve orientation dusunmeye zorlayan level akisi
- Development mode icin tum leveller acik Level Select
- Continue / save sistemi
- Best moves, best time ve 1-3 yildiz sistemi
- Z tusu ile Undo
- Position + orientation + mechanic state takip eden Hint sistemi
- Button + Bridge
- Heavy Button
- Teleport
- Fragile Tile
- Level tema gruplari
- Turkce / English dil destegi
- Level bounds'a gore otomatik kamera auto-fit
- Level bounds'a gore otomatik genisleyen arka plan / taban zemini

## Unity'de Nasil Kurulur?

1. Unity ile projeyi ac.
2. Console'da kirmizi hata olmadigindan emin ol.
3. Ust menuden `Tools > Upgrade BLOX3D Levels` secenegine bas.
4. Ardindan `Tools > Validate BLOX3D Levels` calistir.
5. `Assets/_Project/Scenes/MainMenu.unity` sahnesini ac.
6. Play tusuna bas.

`Tools > Upgrade BLOX3D Full Game` komutu da ayni guncel sistemi kurar.

## Sahneler

- `MainMenu.unity`: Play, Continue, Level Select, How To Play, Settings ve Quit.
- `Main.unity`: Gameplay, 60 level, HUD, pause menu, complete ekranlari, mekanikler ve efektler.

Build Settings sirasi builder tarafindan otomatik ayarlanir:

1. `MainMenu`
2. `Main`

## Level Sistemi

Level verileri `LevelDatabase.cs` icinde uretilir. Her level sunlari tasir:

- Level index
- Level name
- Start position
- Start orientation
- Goal position
- Tile layout
- Special tiles
- Solution moves
- Par move count
- Difficulty
- Theme index
- Mechanic tip keys

Ilk 20 level ozellikle duz koridor hissini azaltacak sekilde guncellendi. Cozumlerde donus, pozisyon duzeltme, dar gecis ve bridge oncesi bilincli yan rota kullanilir.

## Difficulty Progression

Zorluk artik daha kademeli ilerler:

- Level 1-5: Temel hareket, 1-2 kolay donus ve basit orientation farkindaligi.
- Level 6-10: Biraz daha dusunduren ama hala kisa hareket dizileri.
- Level 11-15: Button + Bridge mekanigine yumusak giris.
- Level 16-20: Orta seviye bridge rotalari ve daha fazla pozisyon duzeltme.
- Level 21-25: Daha bilincli bridge kullanimi, ama hala okunabilir uzunluk.
- Level 26-30: Teleport baslangici.
- Level 31-40: Fragile, heavy button ve mekanik kombinasyonlari.
- Level 41-60: Daha uzun ve daha planli puzzle akisi.

Validator, ilk level bantlarinda cozumlerin fazla uzun veya fazla sert olmamasini da kontrol eder.

## Validate Sistemi

`Tools > Validate BLOX3D Levels` su kontrolleri yapar:

- 60 level verisi uretiliyor mu?
- Start tile ve goal tile gecerli mi?
- Solution moves bos mu?
- Solution moves cok kisa veya fazla duz mu?
- Solution moves uygulaninca blok hedefe dik ulasiyor mu?
- Button kullanilan levelde button gercekten aktive oluyor mu?
- Bridge kullanilan levelde bridge cozumde gercekten geciliyor mu?
- Bridge, button'dan once gecilmeye calisilmiyor mu?
- Button rotasi ana yoldan ayrilip bridge oncesi hatta geri donuyor mu?
- Button'a basmadan goal'a ulasmak mumkun mu?
- Heavy button sadece dik pozisyonda calisiyor mu?
- Teleport hedefi gecerli mi ve orientation bozulmuyor mu?
- Fragile tile solution icinde yanlis orientation ile kirilmiyor mu?
- Level bounds kamera auto-fit icin makul mu?
- Hint replay state listesi solution uzunlugu ile uyumlu mu?
- Background/base plane hesaplanan bounds'i yeterli margin ile kaplayacak mi?
- Ilk level bantlari difficulty progression'a gore fazla uzun mu?

Basarili sonuc:

`All BLOX3D levels validated successfully. Total levels: 60`

## Development Unlock

Gelistirme yaparken tum levelleri test edebilmek icin kilit sistemi gecici olarak acik:

`SaveManager.DevelopmentUnlockAllLevels = true`

Bu ayar acikken:

- Level Select'teki tum leveller tiklanabilir.
- Save/unlock sistemi silinmez.
- Continue son oynanan leveli acmaya devam eder.
- Level bitince unlock bilgisi yine PlayerPrefs'e kaydedilir.

Yayina cikmadan once kilit sistemini geri acmak icin `SaveManager.cs` icindeki bu degeri `false` yap.

## Save / Continue Sistemi

Save sistemi `PlayerPrefs` kullanir.

Kullanilan ana keyler:

- `BLOX3D_UnlockedLevelIndex`
- `BLOX3D_LastPlayedLevelIndex`
- `SelectedLanguage`
- `BLOX3D_Level_X_BestMoves`
- `BLOX3D_Level_X_BestTime`
- `BLOX3D_Level_X_Stars`

## Hint Sistemi

Hint sadece sayacla ilerlemez. Oyuncunun mevcut:

- Grid position
- Orientation
- Acik bridge group'lari
- Basilmis button group'lari
- Kirilmis fragile tile state'i

bilgisi, solution path icindeki replay state'lerle karsilastirilir. Bu replay listesi her dogru cozum adiminda yeniden kurulmus su bilgiyi tutar:

`position + orientation + bridge/button/fragile mechanic state`

Teleport kalici bir state degistirmez; teleport sonrasi position ve orientation replay state'e yazilir. Bu sayede teleport sonrasi hint eski adima takilmaz.

Eger oyuncu guided path uzerindeyse:

- English: `Next Hint: Press D`
- Turkce: `Sonraki Ipucu: D tusuna bas`

Eger oyuncu yanlis yola ciktiysa yanlis yon gostermez:

- English: `You are off the guided path. Restart for exact hints.`
- Turkce: `Rehber çözüm yolundan çıktın. Net ipuçları için bölümü yeniden başlat.`

Level degisince, restart yapilinca ve undo kullanilinca hint durumu guvenli sekilde yenilenir.

## Kamera Auto-Fit

`CameraFollow.cs`, level yuklenince level tile bounds bilgisini alir.

- Kucuk maplerde kamera fazla uzaklasmaz.
- Buyuk maplerde kamera otomatik zoom out yapar.
- Kamera sadece player'a yapismak yerine player ve level merkezi arasinda dengeli takip eder.
- Amac parkurun ekran disina tasmamasi ve goal/button/bridge gibi onemli objelerin okunabilir kalmasidir.

## Arka Plan / Taban Auto-Fit

`LevelVisualFrame.cs`, level yuklenince aktif levelin tile bounds bilgisini hesaplar.

- `minX`, `maxX`, `minZ`, `maxZ`, center, width ve depth degerlerini level tile'larindan cikarir.
- Soft void/base plane objesini level merkezine tasir.
- Plane boyutunu level genisligi + guvenli margin olacak sekilde otomatik buyutur.
- Kucuk levelde minimum estetik boyutu korur, buyuk levelde disari tasma hissini engeller.

## Mekanikler

### Button + Bridge

Button tile uzerine gelince ayni group id'ye sahip bridge tile'lar acilir. Bridge kapaliyken gecilebilir tile sayilmaz.

Yeni level tasarim kurali:

- Button ana yol uzerinde dekor gibi durmaz.
- Oyuncu button icin kisa bir yan rotaya girer.
- Bu rota tekrar bridge oncesi hatta doner.
- Bridge acilmadan hedefe giden yol tamamlanmaz.
- Validate tool, button'a basmadan goal'a ulasilabiliyorsa bunu hata kabul eder.

### Heavy Button

Heavy Button sadece blok dik pozisyondayken aktif olur.

### Teleport

Teleport tile blok dik pozisyondayken calisir. Giris tile'i oyuncuyu cikis noktasina tasir ve orientation korunur.

### Fragile Tile

Fragile tile bu surumde dik durusu cezalandirir. Solution path, bu tile'lari guvenli orientation ile kullanacak sekilde tasarlanir.

## Yildiz / Rating Sistemi

Level bitince:

- 3 yildiz: par move count veya alti
- 2 yildiz: par count'un biraz ustu
- 1 yildiz: level tamamlandi

Best moves, best time ve en iyi star sonucu PlayerPrefs ile saklanir.

## Dil Destegi

Settings panelinde dil secimi vardir:

- English
- Turkce

Secilen dil `SelectedLanguage` key'i ile kaydedilir.

## Kontroller

- `WASD` veya ok tuslari: Hareket
- `H`: Sonraki ipucu
- `Z`: Undo
- `R`: Level restart
- `ESC`: Pause
- Mouse: UI butonlari

## Dosya Ozeti

- `LevelData.cs`: Level verisi icin sade veri siniflari.
- `LevelDatabase.cs`: 60 level uretimi ve validate simulasyonu.
- `SaveManager.cs`: Unlock, last played, best moves/time, stars ve development unlock.
- `LocalizationManager.cs`: English / Turkce metin tablolari ve PlayerPrefs dil kaydi.
- `GameManager.cs`: Level yukleme, save, timer, hint, undo, mechanics ve complete akisi.
- `CameraFollow.cs`: Smooth takip ve level bounds auto-fit.
- `LevelVisualFrame.cs`: Arka plan / taban zeminini level bounds'a gore otomatik olceklendirir.
- `BlockController.cs`: Smooth hareket, input lock ve undo snapshot baglantisi.
- `Tile.cs`: Normal, Goal, Button, HeavyButton, Teleport, Fragile, Bridge tipleri.
- `ButtonTile.cs`: Button ve Heavy Button davranisi.
- `BridgeTile.cs`: Bridge acilma/kapanma ve animasyon davranisi.
- `BLOX3DPolishBuilder.cs`: Upgrade, validate ve save reset editor komutlari.

## Test Checklist

- Console'da kirmizi hata yok.
- `Tools > Upgrade BLOX3D Levels` calisiyor.
- `Tools > Validate BLOX3D Levels` basarili.
- Main Menu aciliyor.
- Play Level 1'i aciyor.
- Continue son oynanan leveli aciyor.
- Level Select 60 level gosteriyor.
- Development mode acikken tum leveller secilebiliyor.
- Level bitince siradaki level save sisteminde unlock oluyor.
- Hints dogru path uzerinde siradaki hamleyi gosteriyor.
- Off-path durumda hint yanlis yon gostermiyor.
- `Z` undo yapiyor.
- Bridge levelde button'a gitmeden finish'e ulasilamiyor.
- Button bridge aciyor.
- Teleport tasiyor.
- Fragile tile yanlis orientation'da dusuruyor.
- Kamera buyuk maplerde parkuru okunur tutuyor.
- Timer pause sirasinda duruyor.
- Music/SFX slider ve mute sistemi calisiyor.
- Dil Settings'ten degisiyor ve PlayerPrefs ile korunuyor.

## Ilk Hata Kontrolu

- Menu eskiyse: `Tools > Upgrade BLOX3D Levels` tekrar calistir.
- Level sayisi 60 degilse: `BLOX3D Levels` objesini ve `LevelDatabase.LevelCount` degerini kontrol et.
- Validate hata verirse: Console'daki level index ve hata mesajina bak.
- Harita ekrana sigmiyorsa: `CameraFollow.ConfigureLevelBounds` ve ilgili level tile bounds kontrol edilir.
- Hint yanlis gorunuyorsa: `GameManager.BuildGuidedStates` ve level `SolutionMoves` kontrol edilir.
- Bridge acilmiyorsa: `ButtonTile.GroupId` ve `BridgeTile.GroupId` ayni mi kontrol et.
- Teleport calismiyorsa: `TeleportTile.TargetGridPosition` kontrol et.
- Save calismiyorsa: `SaveManager` PlayerPrefs keylerini kontrol et.
