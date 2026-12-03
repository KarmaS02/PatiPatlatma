# Pati Patlatma — Teslim Dokümanı

Kedi temalı, grid tabanlı, 2D top-down bir bomba oyunu. Oyun Unity 6000.6.11f1 (URP 2D) ile Windows x64 için geliştirildi.

Proje bir nesne yönelimli programlama dersi için hazırlandı. Amaç, oyunun kendisi kadar temiz bir mimari kurmaktı.

Bütün görseller (piksel sanat sprite'lar, karolar, arayüz, piksel yazı tipi), sesler, müzikler ve bölümler **koddan üretilir**. Projede dışarıdan alınmış bir varlık yoktur.

Sınıf diyagramları: [SinifDiyagrami.md](SinifDiyagrami.md)

---

## 1. Oyun

| | |
|---|---|
| Amaç | Bölümdeki bütün düşmanları bomba ile bayıltmak. Süre bitmeden ya da canlar tükenmeden. |
| Bölümler | 1. **Oturma Odası** (180 sn), 2. **Mutfak** (170 sn), 3. **Çatı Katı** (160 sn) |
| Düşmanlar | Robot süpürge (rastgele gezer), Köpek (görünce kovalar), Rakip kedi (bomba koyar ve kaçar) |
| Bombalar | Yün yumağı (standart), Buz balığı (dondurur), Delici bomba (kutuları delip geçer), Fare kapanı (üstüne basınca patlar) |
| Power-up | Hız, menzil, bomba sayısı, kalkan, tekme |
| Harita nesneleri | Kırılabilir kutu, zincirleme patlayan süt kutusu, kırılmaz koltuk ve kitaplık, eşli kedi kapıları (ışınlanma) |
| Skor | Kutu 10, power-up 50, düşman 100/200/300, bölüm sonu 500 ve kalan her saniye için 5 puan. En yüksek skor kalıcıdır. |
| Can | 3 can. Ölünce bölüm başında kısa bir dokunulmazlıkla yeniden doğulur. |

**Kontroller**

| Tuş | İşlev |
|---|---|
| WASD / Ok tuşları | Hareket |
| Boşluk | Bomba koy |
| Q / Tab | Bomba türü değiştir |
| Esc | Duraklat / devam et |
| Enter, oklar | Menülerde gezinme |

Gamepad de desteklenir.

---

## 2. Çalıştırma

**Hazır derleme**

`Builds/Windows/PatiPatlatma.exe` dosyasını çalıştırın. Bu dosyayla aynı klasördeki `PatiPatlatma_Data`, `MonoBleedingEdge`, `D3D12`, `UnityPlayer.dll` ve `UnityCrashHandler64.exe` birlikte dağıtılmalıdır.

`PatiPatlatma_BackUpThisFolder_ButDontShipItWithYourGame` klasörü dağıtıma dahil edilmez.

**Editörden**

1. Projeyi Unity 6000.6.11f1 ile açın.
2. `Assets/_Project/Scenes/Boot.unity` sahnesini açıp Play'e basın.

**Yeniden derleme**

Unity menüsünden `Tools > Cat Bomber > Build Windows x64` seçilir. Komut satırından derlemek için:

```
unity build --target StandaloneWindows64 --execute-method PatiPatlatma.Editor.Build.WindowsBuild.Perform --output Builds/Windows/PatiPatlatma.exe
```

Derlemeye yalnızca Boot, MainMenu ve Gameplay sahneleri girer. Pencere 1440×810 boyutunda açılır; bu, 480×270 piksel sanat çözünürlüğünün tam 3 katıdır.

**Varlıkları yeniden üretme**

`Tools > Cat Bomber > Generate All Assets` şunları baştan üretir:

- sprite'lar
- karolar
- prefab'lar
- bölümler
- yazı tipi
- sesler
- arayüz
- sprite atlasları

Tek istisna `Assets/_Project/Audio/Mixers/GameMixer.mixer` dosyasıdır. Unity, mikser grubu oluşturmayı koddan izin vermez; bu yüzden mikser (Master → Music, SFX, UI grupları) editörde elle oluşturuldu. Üretici, ses kaynaklarını bu gruplara bağlar.

---

## 3. Mimari özeti

### 3.1 Katmanlar ve klasörler

```
Assets/_Project/
  Scripts/            (Game.Runtime derlemesi)
    Core/             ServiceLocator, olay kanalları (Events), oyun durumları (States), skor/süre/can (Session)
    Grid/             GridModel (tek doğruluk kaynağı), GridManager, Pathfinding
    Entities/         GridEntity → Character → Player / Enemy (+ AI durumları ve stratejileri)
    Bombs/            Bomb hiyerarşisi, patlama desenleri ve etkileri, ExplosionService, BombFactory
    MapObjects/       Duvar, kutu, süt kutusu, kapı
    PowerUps/         PowerUp, PowerUpEffect (ScriptableObject stratejileri), PowerUpFactory
    Level/            LevelLayout (metin harita ayrıştırıcı), LevelBuilder, LevelLoader
    GameFlow/         GameManager, LevelSession, LevelFeedback
    UI/               UIScreen tabanı, ekranlar, ScreenRouter
    Audio/            AudioService, SoundLibrary
    FX/               CameraShake
    Data/             ScriptableObject veri sınıfları (BombData, EnemyData, LevelData, LevelCatalog, ...)
  Editor/             (Game.Editor) varlık üreticileri, ses sentezleyici, sprite atlas ve derleme betikleri
  Tests/EditMode      saf mantık testleri
  Tests/PlayMode      sahne içi davranış testleri
```

### 3.2 OOP ilkeleri

**Soyutlama.** Patlama sistemi hücredeki nesnelerin somut türünü bilmez; yalnızca `IExplodable`, `IDamageable` ve `IFreezable` çağırır. Arayüz kodu yalnızca `IGameCommands` görür.

**Kalıtım.**

- `GridEntity` → `Character` → `Player` / `Enemy` → `Wanderer` / `Chaser` / `BomberEnemy`
- `Bomb` → `FusedBomb` → `Standard` / `Ice` / `PiercingBomb`, ayrıca `Mine`
- `MapObject` → duvar / kutu / süt kutusu / kapı
- `UIScreen` → dört ekran
- `GameState` → altı durum

**Çok biçimlilik.** Aynı `OnExplosionHit` çağrısı farklı sonuçlar doğurur:

- bomba zincirleme patlar
- kutu kırılır ve power-up düşürür
- süt kutusu kendi menziliyle patlar
- duvar alevi durdurur

Bombalar `CreatePattern()` / `CreateEffect()` kancalarını, düşmanlar `CreateStrategy()` kancasını ezer.

**Kapsülleme.**

- `PlayerStats` setter'ları gizlidir; değerler yalnızca `AddRange`, `AddSpeed` gibi kurallı metotlarla değişir ve değişiklik olay yayınlar.
- `GridModel` hücre içeriğini yalnızca kendi metotlarıyla değiştirir.
- ScriptableObject veri sınıfları oyun sırasında salt okunurdur.

### 3.3 SOLID

| İlke | Projede |
|---|---|
| **S** — Tek sorumluluk | `LevelSession` bölüm kuralları, `LevelFeedback` ses ve efekt çevirisi, `AudioService` yalnızca çalma, `ScoreService` yalnızca skor. Yalın C# sınıflar (`GameStateMachine`, `LevelTimer`, `LifeCounter`, `GridModel`, `LevelLayout`, `Synth`) Unity'den bağımsız test edilir. |
| **O** — Açık/kapalı | Yeni bomba, düşman ya da power-up eklemek için yeni bir sınıf veya ScriptableObject yazılır, mevcut kod değişmez. Örnek: `IceBomb` yalnızca `CreateEffect()`'i ezer. |
| **L** — Liskov | Her `IExplosionPattern`, `IMovementStrategy` ve `PowerUpEffect` birbirinin yerine kullanılabilir. Testler aynı akışı farklı alt türlerle çalıştırır. |
| **I** — Arayüz ayrımı | Küçük arayüzler: `IKickable`, `IStepTrigger`, `ICollectible`, `IFreezable`, `ITrackingStrategy`. Her sınıf yalnızca gerçekten yaptığını uygular; örneğin `Mine` tekmelenmez. |
| **D** — Bağımlılığın ters çevrilmesi | Skor deposu `IHighScoreStore`'dur: oyunda PlayerPrefs, testte bellek kullanılır. Durum makinesi `IGameHost`'u, arayüz `IGameCommands`'ı tanır. Servisler `ServiceLocator` ile kaydolur ve testte değiştirilebilir. |

### 3.4 Tasarım desenleri ve gerekçeleri

Her desen bir mekanik ihtiyacından doğdu. İhtiyaç olmayan yere desen eklenmedi.

| Desen | Nerede | Hangi ihtiyaç |
|---|---|---|
| **Template Method** | `Bomb` (kur → say → patla → temizle), `UIScreen` (`OnInitialize` / `OnShown` / `OnTeardown`) | Dört bomba türünün ortak akışı tek yerde, yalnızca şekil ve etki değişiyor. |
| **Strategy** | `IExplosionPattern` (Cross/Piercing), `ExplosionEffect` (Hasar/Dondurma), `IMovementStrategy` (Gez/Kovala/Bombala), `PowerUpEffect` | Davranış çalışma anında seçilir; yeni davranış yeni sınıf demektir. |
| **State** | `GameStateMachine` (Boot, Menü, Oyun, Duraklat, Kazan, Kaybet), `EnemyBrain` (Devriye, Kovalama, Donmuş, Ölü) | Duraklatma, sonuç ekranı, donma gibi geçişlerin kurallı ve test edilebilir olması. |
| **Factory** | `BombFactory`, `EnemyFactory`, `PowerUpFactory` (LootTable) | Oluşturma bilgisi (prefab, konum, havuz) tek noktada toplanır. Oyuncu ve rakip kedi aynı fabrikayı kullanır. |
| **Object Pool** | Bombalar, alevler, power-up'lar | Sık oluşturulan nesnelerde çöp toplayıcı takılmalarını önler. |
| **Observer** | C# olayları (`Enemy.AnyDied`, `BombFactory.BombSpawned`, `ExplosionService.Exploded`) ve ScriptableObject olay kanalları (`GameEvent<T>`) | Arayüz ve ses oyun sınıflarını hiç sorgulamaz, kanalları dinler. Kanal son değeri saklar, böylece geç açılan bir ekran da doğru değeri gösterir. |
| **Builder** | `LevelBuilder`: metin harita → grid, duvarlar, kutular, kapılar, oyuncu, düşmanlar | Bölüm verisi (`LevelData`) ile kurulum adımları ayrı kalır; yeni bölüm yalnızca yeni veridir. |
| **Kuyruk (Command benzeri)** | `ExplosionProcessor`: aynı karedeki zincir patlama istekleri kuyruğa alınır | Özyinelemeli zincirde yığın taşmasını ve aynı bombanın çift patlamasını önler. |
| **Service Locator** (hafif) | `GridManager`, `ExplosionService`, `BombFactory`, `EnemyFactory` | Singleton yığınından kaçınılır; testte servis değiştirilebilir. Yalnızca bölüm ömürlü servisler kaydolur. |

Planda isteğe bağlı olarak yer alan **Command** deseni (girdi → `MoveCommand`) uygulanmadı. Girdi `PlayerInputHandler` olaylarıyla zaten oyuncudan ayrık. Rakip kedi doğrudan `BombFactory` kullandığı için komut nesnelerine bir ihtiyaç doğmadı.

### 3.5 Faz 6 eklemeleri

- **Ses**

  `ProceduralAudioGenerator` 14 sesi koddan sentezler. Bunlar arasında miyav, patlama, buz, lazer, power-up, menü tıklaması ve iki chiptune müzik döngüsü vardır.

  Sentez katmanlı bir yapıdadır: `Tone` dalga, perde kayması, ADSR zarfı, vibrato ve alçak geçiren süzgeç taşır; `Sequencer` adım dizicidir. Sesler `WavWriter` ile 16-bit PCM WAV olarak kaydedilir.

  `AudioService` müzik, UI ve 8 sesli efekt havuzundan oluşur. Kaynaklar mikserin Music, UI ve SFX gruplarına bağlıdır.

  Oyun sınıfları ses bilmez. `LevelFeedback` olayları `OnSound` kanalına çevirir.

- **Efekt.** `CameraShake` ateş ve lazer patlamalarında kamerayı tam piksel adımlarla sarsar. Dokunulmazlıkta yanıp sönme `CharacterAnimator` tarafından yapılır.

- **Bölümler.** Mutfak bölümünde köpekler ve koltuklar ağırlıktadır. Çatı Katı bölümünde rakip kediler, ek kitaplıklar ve iki kapı çifti vardır. Testler her bölümde bütün düşmanlara ve kapılara başlangıç noktasından ulaşılabildiğini doğrular.

- **Sprite Atlas V2.** Üç atlas üretilir: Characters, Level ve UI. Her derlemeden önce yeniden kurulurlar (`IPreprocessBuildWithReport`). Piksel sanat ayarları: Point süzme, mipmap yok, döndürme yok, sıkıştırmasız, 2 px dolgu.

- **Windows x64 derlemesi.** `WindowsBuild` betiği ile yapılır.

---

## 4. Testler

| Paket | Sayı | Kapsam |
|---|---|---|
| EditMode | 128 | grid modeli, harita ayrıştırma, patlama yayılımı, AI stratejileri, havuz, envanter, durum makinesi, skor, süre, can, olay kanalları, ses sentezi ve WAV, ses kütüphanesi, mikser bağlantıları, sprite atlas ayarları, bölüm erişilebilirliği |
| PlayMode | 38 | hareket, dört bomba türü, zincir patlama, tekme, buz, düşman davranışları, harita nesneleri, kapılar, power-up toplama; tam oyun döngüsü (menü → oyun → duraklat → ölüm ve yeniden doğma → kaybet/kazan → sonraki bölüm → menü); ses ve kamera sarsıntısı geri bildirimi |

Unity Test Runner'dan (`Window > General > Test Runner`) ya da komut satırından çalıştırılır.

**Derlenmiş oyunda elle doğrulanan akış:** menü → oyna → hareket ve bomba → duraklat → ana menü → çıkış. Oyuncu günlüğünde (Player.log) hata yoktur.

---

## 5. Bilinen sınırlamalar

- Düşmanın (rakip kedinin) bombasıyla kırılan kutular da oyuncuya puan yazar.
- Ses ve müzik testlerle doğrulandı: her kimliğin klibi var, doğru grup kullanılıyor, çalma doğru olaylarla tetikleniyor. Ses düzeyi ve tını dengesi ise kulakla ayarlanmaya açıktır. Düzeyler `Assets/_Project/Audio/SoundLibrary.asset` ve `GameMixer` grupları üzerinden değiştirilebilir.
- Kayıt ve ayarlar menüsü (ses düzeyi kaydırıcıları) yoktur. Yalnızca en yüksek skor kalıcıdır.
