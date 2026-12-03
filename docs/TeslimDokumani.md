# Pati Arena — Teslim Dokümanı

Kedi temalı, ızgara tabanlı, 2D yukarıdan bakışlı bir arena oyunu. 1-2 kişi aynı bilgisayarda botlara karşı ya da 4 kişiye kadar yerel ağda (LAN) oynanır. Oyun Unity 6000.6.11f1 (URP 2D) ile Windows x64 için geliştirildi.

Proje bir nesne yönelimli programlama dersi için hazırlandı. Oyun, tarayıcıda çalışan bir referans sürümün (JavaScript) C#'a çevrilmiş hâlidir; kurallar, çizimler ve bot davranışı aslına sadık kalınarak taşındı.

Bütün görseller (12 kedi, 6 süs, 5 oda, güçlendirmeler, arayüz) ve sesler çalışırken **koddan üretilir**. Projede dışarıdan alınmış bir görsel ya da ses dosyası yoktur. Tek hazır varlık, yine koddan üretilmiş piksel yazı tipidir (`Fonts/PatiPixel`).

Sınıf diyagramları: [SinifDiyagrami.md](SinifDiyagrami.md)

---

## 1. Oyun

| | |
|---|---|
| Amaç | Yumak bırak, kutuları dağıt, rakipleri patlamaya yakala. Son ayakta kalan kedi turu alır; belirlenen sayıda turu ilk alan maçı kazanır. |
| Oyuncular | 4 koltuk. 1 ya da 2 kişi aynı klavyede, boş koltuklarda bot. LAN'da misafirler boş koltuklara oturur. |
| Kediler | 12 kedi, 6 süs (aksesuar). Her koltuk kendi kedisini ve süsünü seçer. |
| Botlar | 4 seviye: Kolay, Normal, Zor, Usta. |
| Odalar | **Salon** (klasik), **Mutfak** (kaygan su: suya basan kedi bir şeye çarpana kadar kayar), **Bahçe** (kedi tünelleri: aynı renkli tünele giren öbür uçtan çıkar), **Çatı katı** (karanlık: yalnızca kedilerin ve yumakların çevresi aydınlık), **Çamaşırhane** (yürüyen bant: kedileri ve yumakları ok yönünde taşır). İstenirse her tur sıradaki odaya geçilir. |
| Güçlendirmeler | Yumak (aynı anda bir yumak daha), Menzil (patlama bir kare uzar), Balık (hız), Kalp (bir can), Kalkan (bir vuruşu emer), Tekme (yumağı ittirme), Tüy yumağı (8 sn rastgele lanet: ters yön, uyuşukluk, yumak yok ya da hapşırık). |
| Ani ölüm | Süre dolunca oda dışarıdan içeri doğru sarmal biçimde duvarla dolar; duvarın altında kalan kedi elenir. |
| Ayarlanabilir kurallar | Maçı kazanmak için 1 / 3 / 5 tur, başlangıç canı 1 / 2 / 3, ani ölüme kadar 60 / 90 / 120 sn, güçlendirme sıklığı Az / Normal / Bol, lanetli tüy yumağı açık / kapalı. |

**Kontroller**

| Tuş | İşlev |
|---|---|
| WASD + Boşluk | 1. oyuncu: hareket + yumak bırak |
| Yön tuşları + Enter | 2. oyuncu: hareket + yumak bırak |
| P / Esc | Duraklat / devam et |
| M | Sesi aç / kapat |
| Fare | Menüler |

---

## 2. Çalıştırma

**Kurulum dosyası (önerilen)**

`Builds/Installer/PatiArena_Setup.exe` çalıştırılır. Türkçe kurulum sihirbazı oyunu kurar, masaüstüne ve Başlat menüsüne "Pati Arena" kısayolu koyar ve LAN için Windows Güvenlik Duvarı izni ekler. Ayarlar > Uygulamalar'dan normal bir program gibi kaldırılır.

Kurulum dosyası imzasız olduğu için Windows "Bilgisayarınız korundu" uyarısı gösterebilir: "Ek bilgi" > "Yine de çalıştır".

**Zip**

`Builds/PatiArena.zip` açılır ve klasördeki `PatiPatlatma.exe` çalıştırılır. Klasördeki diğer dosyalar (`PatiPatlatma_Data`, `MonoBleedingEdge`, `D3D12`, `UnityPlayer.dll`, ...) exe ile birlikte durmalıdır.

**Editörden**

1. Projeyi Unity 6000.6.11f1 ile açın.
2. `Assets/_Project/Scenes/Boot.unity` sahnesini açıp Play'e basın.

**Yeniden derleme**

Unity'nin üst menüsünde **Pati Arena** altında:

| Menü | İşlev |
|---|---|
| Windows derlemesi al | `Builds/Windows/PatiPatlatma.exe` üretir. Derlemeye yalnızca Boot ve Arena sahneleri girer. Pencere 1440×810 açılır (480×270 piksel çözünürlüğün tam 3 katı). |
| Sahneleri kur (Boot + Arena) | İki sahneyi koddan baştan kurar ve derleme listesine ekler. |
| Oyun simgesini üret | Menüdeki turuncu kediden 256×256 simge üretir. |
| Piksel yazı tipini üret | `PatiPixel` yazı tipini koddan üretir. |

Kurulum dosyası, Windows derlemesi alındıktan sonra Inno Setup 6 ile üretilir:

```
ISCC.exe Installer\PatiArena.iss
```

---

## 3. Mimari özeti

### 3.1 Klasörler

```
Assets/_Project/
  Scripts/Core/          GameBootstrap (açılış), GameConstants, ServiceLocator
  Scripts/Arena/
    Model/               Match, Board, Player, Bomb, Flame, Tile, FloorSpecial, PowerUp, ExplosionSystem, kurallar ve oda tanımları
    AI/                  BotBrain, BotPathing (tehlike haritası, BFS, kaçış), Difficulty
    Input/               KeyboardInput
    Net/                 NetSession, NetHost / NetClient (TCP), NetDiscovery (UDP), mesaj sınıfları
    View/                BoardView (karolar, kediler, yumaklar, alevler), DarknessOverlay
    UI/                  ArenaUI, UIFactory, ArenaScreen ve ekranlar, künye paneli
    Art/                 PixelGrid, CatArt, TileArt, IconArt, ActorArt (koddan piksel çizim)
    Audio/               ArenaAudio (sesleri çalışırken sentezler)
    App/                 ArenaApp (sahnedeki tek giriş bileşeni)
  Editor/                derleme, simge, sahne kurucu, yazı tipi üreteci
  Scenes/                Boot, Arena
  Tests/                 EditMode ve PlayMode testleri
Installer/               Inno Setup kurulum betiği
```

Akış: `Boot` sahnesi açılır → `GameBootstrap` `Arena` sahnesini yükler → `ArenaApp` kedi evi menüsünü gösterir → oda, kedi ve kural seçimi → maç.

### 3.2 Model ve görünüm ayrımı

Oyun kuralları (`Match`, `Board`, `Player`, `ExplosionSystem`, botlar) Unity bileşeni olmayan yalın C# sınıflarıdır. Görsel hiçbir nesne bilmezler. `BoardView` her karede modeli okuyup ekrana çizer, arayüz de modelin olaylarını dinler.

Bu ayrım sayesinde LAN misafiri, kendi ekranında modeli çalıştırmadan ev sahibinden gelen durumu aynı `BoardView` ile çizer.

### 3.3 OOP ilkeleri

**Soyutlama.** Patlama ve hareket kodu hücredeki karonun ya da zemin özelliğinin somut türünü bilmez. `Tile.StopsFlame`, `FloorSpecial.AllowsBomb` gibi soyut üyeleri kullanır. Model, bir kediyi kimin yönettiğini de bilmez; yalnızca `IInputSource` arayüzünü çağırır.

**Kalıtım.**

- `Tile` → `Wall`, `Crate`
- `FloorSpecial` → `Water`, `Tunnel`, `Conveyor`
- `PowerUp` → `BombUp`, `RangeUp`, `SpeedUp`, `Heal`, `Shield`, `Kick`, `Curse`, `RemotePowerUp`
- `ArenaScreen` → 9 ekran ve `ResultScreen` → `RoundScreen`, `MatchScreen`

**Çok biçimlilik.**

- Kedi güçlendirmenin üstüne yürüdüğünde aynı `powerUp.Apply(player, rules)` çağrısı, türüne göre yumak, menzil, hız, can, kalkan, tekme ya da lanet verir.
- Aynı `player.Input.Read(...)` çağrısı klavyeden okur (`KeyboardInput`), bot kararı verir (`BotBrain`) ya da ağdan gelen tuşu döndürür (`NetInput`).

**Kapsülleme.** `Player`'ın can, kalkan, menzil, hız, lanet ve yaşam bilgileri dışarıdan yazılamaz (`private set`). Değerler yalnızca kurallı metotlarla değişir: `TakeHit` kalkanı önce tüketir ve dokunulmazlık verir, `AddRange` en fazla 7'ye, `AddBomb` en fazla 6'ya çıkar.

### 3.4 SOLID

| İlke | Projede |
|---|---|
| **S** — Tek sorumluluk | `Board` yalnızca ızgarayı, `ExplosionSystem` yalnızca patlamayı, `BotPathing` yalnızca yol ve tehlike hesabını, `BoardView` yalnızca çizimi, `NetHost` / `NetClient` yalnızca bağlantıyı yönetir. Büyük sınıflar `partial` ile konuya göre bölündü (`Match.Physics`, `NetSession.Guest`, `BoardView.Actors`). |
| **O** — Açık/kapalı | Yeni bir güçlendirme için `PowerUp`'tan türeyen bir sınıf yazılır ve düşme tablosuna (`PowerUpDrops`) bir satır eklenir; patlama ve toplama kodu değişmez. Yeni bir kontrol türü (ör. gamepad) için `IInputSource`'u uygulayan bir sınıf yeter. |
| **L** — Liskov | Her `IInputSource` birbirinin yerine geçer: LAN misafiri oyundan çıkınca koltuğundaki `NetInput` bir `BotBrain` ile değiştirilir ve maç hiçbir şey değişmeden sürer. |
| **I** — Arayüz ayrımı | `IInputSource` tek metotludur (`Read`). Bot, klavye ve ağ girdisi yalnızca bunu uygular. |
| **D** — Bağımlılığın ters çevrilmesi | `Match` ve `Player` somut girdi sınıflarına değil `IInputSource` soyutlamasına bağlıdır. Koltuğa hangi girdinin takılacağına `ArenaApp` ve `NetSession` karar verir. |

### 3.5 Tasarım desenleri

| Desen | Nerede | Hangi ihtiyaç |
|---|---|---|
| **Strategy** | `IInputSource` (`KeyboardInput`, `BotBrain`, `NetInput`) | Aynı kedi klavyeyle, botla ya da ağdan yönetilebilsin; çalışma anında değiştirilebilsin. |
| **Template Method** | `ArenaScreen.Create` iskeleti kurar, alt sınıf `Build()` ile içeriği ekler; `ResultScreen` ortak sonuç ekranını kurar, `RoundScreen` / `MatchScreen` yalnızca `Fill()` ve düğmeyi değiştirir. | 11 ekranın ortak görünümü tek yerde. |
| **Factory** | `PowerUpDrops.Random` (ağırlıklı tablo ile güçlendirme üretir), `FloorSpecials.FromSymbol`, `Board.Generate`, `UIFactory` | Oluşturma bilgisi tek noktada; oda haritası metinden kurulur. |
| **Observer** | `Match` olayları: `Sound`, `HudChanged`, `RoundOver` | Model ses ve arayüzü bilmez; `ArenaApp` dinler. LAN'da ev sahibi aynı ses olaylarını misafirlere iletir. |
| **Flyweight** | `Wall.Instance`, `Crate.Instance`, `Water.Instance` | Durumsuz karolar tek örnekle paylaşılır. |
| **Önbellek** | `CatArt`, `TileArt`, `IconArt`, `ActorArt` | Koddan çizilen sprite'lar bir kez üretilir, yok edilmişse yeniden üretilir. |
| **Üretici-tüketici kuyruğu** | `NetHost` / `NetClient`: ağ okuma iş parçacığı satırları `ConcurrentQueue`'ya koyar, oyun döngüsü boşaltır | Unity nesnelerine yalnızca ana iş parçacığı dokunur. |

### 3.6 Bot yapay zekâsı

`BotBrain` referans oyundaki bot mantığının birebir çevirisidir:

1. **Tehlike haritası:** Sahnedeki her yumağın patlama zamanı ve alev alanı hesaplanır; zincirleme patlamalar da hesaba katılır. Sonuç, her hücrenin ne zaman alev alacağıdır.
2. **Kaçış:** Bot tehlikedeyse, alev gelmeden ulaşabileceği güvenli bir hücreyi BFS ile arar.
3. **Saldırı ve toplama:** Güvendeyse rakibe, kutuya ya da güçlendirmeye yönelir. Yumak bırakmadan önce, bıraktıktan sonra kaçabileceğini aynı haritayla sınar.
4. **Seviye:** Kolay, Normal, Zor ve Usta yalnızca `Difficulty` verisinde ayrılır: düşünme aralığı, hata oranı, saldırganlık, yumak bırakma olasılığı.

### 3.7 LAN

Ev sahibi yetkilidir; maçın tek doğru kopyası ondadır.

- Bağlantı TCP 7777 üzerinden, satır başına bir JSON mesajıyla yapılır.
- Ev sahibi UDP 7778'e saniyede bir oda duyurusu yapar; misafirler "Aynı ağ" listesinde odayı görür ya da ev sahibinin adresini yazar.
- Misafir yalnızca tuş bilgisini (`in`) gönderir. Ev sahibi oyun durumunu (`s`) saniyede 20 kez yollar; misafir kedilerin yerini yumuşak geçişle (enterpolasyon) günceller.
- Misafir koparsa koltuğuna Normal bot oturur.

---

## 4. Testler

| Paket | Sayı | Kapsam |
|---|---|---|
| EditMode – `PlayerRulesTests` | 10 | Kalkan, dokunulmazlık, eleme puanı, ezilme, güçlendirme sınırları, kalp, 7 güçlendirmenin aynı `Apply` çağrısıyla uygulanması (çok biçimlilik), lanet süresi, lanet kapalıyken düşmemesi |
| EditMode – `ExplosionTests` | 6 | Alevin duvarda / kutuda durması, kutu kırma, alevdeki kedinin can kaybı, zincirleme patlama, yumak hakkı ve hücre başına tek yumak |
| EditMode – `MatchFlowTests` | 5 | Son kalan kazanır, şampiyonluk ve `RoundOver` olayı, yeni turda sıfırlama, ani ölüm, geri sayımda hareketsizlik |
| EditMode – `RoomMechanicsTests` | 8 | Su kayması, tünel ışınlanması, tünele yumak konmaması, yürüyen bandın kediyi ve yumağı taşıması, 3 lanet (Ters, Yasak, Otomatik) |
| EditMode – `BotAndInputTests` | 6 | Tehlike haritası ve zincir zamanlaması, botun kendi yumağından kaçması, maç ortasında girdinin bota devredilmesi (`IInputSource`), 4 zorluk seviyesi, LAN harita kodlama/çözme |
| EditMode – `ServiceLocatorTests` | 4 | Kayıt ve çözme, kayıtsız servis hatası, çift kayıt hatası, kayıt silme |
| PlayMode – `BootSceneTests` | 1 | Boot sahnesi → Arena sahnesi açılır, menü gösterilir, kamera pixel-perfect ayarlıdır |

Toplam 40 test (39 EditMode + 1 PlayMode), hepsi geçiyor. Unity Test Runner'dan (`Window > General > Test Runner`) çalıştırılır.

Oyun testleri `Tests/EditMode/Arena/ArenaTestKit.cs` ile kurulur: klavye yerine `ScriptedInput` (bir `IInputSource`) kullanılır, harita metinden oluşturulur ve maç saniye saniye ilerletilir. Böylece ekran açmadan oyun kuralları denetlenir; bu, model ile görünümün ayrı olmasının sağladığı bir kazançtır.

**Derlenmiş oyunda elle doğrulananlar:**

- menü → oda / kedi / kural seçimi → maç → tur sonu → sonraki tur → maç sonu tablosu → rövanş / menü
- 2 kişi aynı klavyede (WASD + Boşluk, yön tuşları + Enter), 4 bot seviyesi
- 5 odanın mekanikleri (su, tünel, karanlık, yürüyen bant)
- duraklatma, ses aç/kapa
- LAN: aynı bilgisayarda iki kopya ile oda kurma, "Aynı ağ" listesinden katılma, maçta eşzamanlama, misafir çıkınca botun devralması
- kurulum dosyası: kurulum, kısayoldan açılış, kaldırma

---

## 5. Bilinen sınırlamalar

- **Arayüz ve LAN otomatik test edilmiyor.** Oyun kuralları, bot ve harita kodlaması testli; menü ekranları ve ağ bağlantısı elle oynanarak doğrulandı.
- **LAN yalnızca aynı ağda çalışır.** İnternet üzerinden oynama yoktur. LAN iki ayrı bilgisayarda henüz denenmedi; aynı bilgisayarda iki kopya ile doğrulandı.
- **`ServiceLocator` şu an kullanılmıyor.** Önceki sürümden kaldı; `GameBootstrap` yalnızca açılışta sıfırlar. Pati Arena servislerini `ArenaApp` üzerinden birbirine bağlar.
- **Kısayollar oyunu Gezgin üzerinden açar.** Unity 6000.6.11f1 oynatıcısı Windows kısayolundan (.lnk) doğrudan açıldığında başlangıçta gizli pencerede takılıyor. Kurulumun kısayolları bu yüzden oyunu `explorer.exe` ile açar; bu exe'ye çift tıklamakla aynıdır.
- **Gamepad desteği yoktur.** Oyun klavye ve fare ile oynanır.
- Kurulum dosyası imzasızdır; Windows ilk açılışta uyarı gösterebilir.
