# Pati Arena — Sınıf Diyagramları

Diyagramlar Mermaid ile yazıldı (GitHub, VS Code ve çoğu Markdown görüntüleyici doğrudan çizer).
Okunabilirlik için sistem dört parçaya ayrıldı. Her diyagramda yalnızca mimariyi anlatan üyeler gösterilir.

Gösterim: `<|--` kalıtım, `<|..` arayüz uygulama, `*--` bileşim (composition), `o--` birleştirme (aggregation), `-->` ilişki / kullanım, `..>` bağımlılık (olay ya da oluşturma).

Kodun tamamı `Assets/_Project/Scripts/Arena/` altındadır ve `PatiPatlatma.Arena` ad alanındadır.

---

## 1. Oyun modeli (Model)

Oyun kuralları Unity bileşeni olmayan yalın C# sınıflarındadır (`MonoBehaviour` yok). Ekrana çizim ayrı sınıfların işidir (bkz. 3. diyagram).

Karolar (`Tile`), zemin özellikleri (`FloorSpecial`) ve güçlendirmeler (`PowerUp`) soyut sınıflardan türer. Patlama ve hareket kodu somut türü sormaz; `StopsFlame`, `AllowsBomb`, `Apply()` gibi üyeleri çağırır (çok biçimlilik).

```mermaid
classDiagram
    direction TB

    class Match {
        +List~Player~ Players
        +List~Bomb~ Bombs
        +List~Flame~ Flames
        +List~PowerUp~ PowerUps
        +MatchRules Rules
        +Board Board
        +MatchState State
        +Player Winner
        +Player Champion
        +event Sound
        +event HudChanged
        +event RoundOver
        +NewRound()
        +Restart()
        +Update(dt)
        +DropBomb(Player)
        +Move(Player, dx, dy, dist)
    }
    class MatchRules {
        +int Wins
        +int Hp
        +int Time
        +float Drops
        +bool Curse
        +Clone() MatchRules
    }
    class ArenaDef {
        +string Id
        +string Name
        +string Mech
        +string[] Layout
        +bool IsDark
    }
    class Board {
        +ArenaDef Def
        +TileAt(c, r) Tile
        +Special(c, r) FloorSpecial
        +BreakCrate(c, r)
        +TryTunnel(c, r, out exit) bool
        +TryConveyor(c, r, out dir) bool
        +Generate(ArenaDef)$ Board
    }
    class ExplosionSystem {
        +Blast(Board, c, r, range)$ List
        +Explode(Bomb)
    }

    class Tile {
        <<abstract>>
        +int Code*
        +bool StopsFlame
    }
    class Wall {
        +Instance$
    }
    class Crate {
        +Instance$
    }
    Tile <|-- Wall
    Tile <|-- Crate

    class FloorSpecial {
        <<abstract>>
        +char Symbol*
        +bool AllowsBomb
    }
    class Water
    class Tunnel
    class Conveyor {
        +Vector2Int Dir
    }
    FloorSpecial <|-- Water
    FloorSpecial <|-- Tunnel
    FloorSpecial <|-- Conveyor

    class PowerUp {
        <<abstract>>
        +int C
        +int R
        +string Icon*
        +bool Bad
        +Apply(Player, MatchRules)*
    }
    class BombUp
    class RangeUp
    class SpeedUp
    class Heal
    class Shield
    class Kick
    class Curse
    class RemotePowerUp
    PowerUp <|-- BombUp
    PowerUp <|-- RangeUp
    PowerUp <|-- SpeedUp
    PowerUp <|-- Heal
    PowerUp <|-- Shield
    PowerUp <|-- Kick
    PowerUp <|-- Curse
    PowerUp <|-- RemotePowerUp
    class PowerUpDrops {
        <<static>>
        +Random(c, r, MatchRules)$ PowerUp
    }

    class Player {
        +string Name
        +IInputSource Input
        +float X
        +float Y
        +int Hp «private set»
        +int MaxBombs «private set»
        +int Range «private set»
        +bool Shield «private set»
        +CurseType? Curse «private set»
        +bool Alive «private set»
        +TakeHit(by) bool
        +Heal(maxHp)
        +AddBomb()
        +AddRange()
        +AddSpeed()
        +ApplyCurse(type)
    }
    class Bomb {
        +int C
        +int R
        +Player Owner
        +int Range
        +float T
    }
    class Flame {
        +int C
        +int R
        +char Kind
    }

    Match *-- MatchRules
    Match *-- Board
    Match *-- ExplosionSystem
    Match *-- "2..4" Player
    Match *-- Bomb
    Match *-- Flame
    Match *-- PowerUp
    Board --> ArenaDef
    Board o-- Tile
    Board o-- FloorSpecial
    Bomb --> Player : Owner
    ExplosionSystem ..> PowerUpDrops : kutu kırılınca
    PowerUpDrops ..> PowerUp : oluşturur
    PowerUp ..> Player : Apply
```

Notlar:

- `Wall`, `Crate` ve `Water` durumsuz olduğu için her biri tek örnekle (`Instance`) paylaşılır. 195 hücrede aynı nesne kullanılır.
- `Player` can, kalkan, menzil gibi değerleri dışarıdan yazılamaz tutar. Değerler yalnızca `TakeHit`, `Heal`, `AddRange` gibi kurallı metotlarla ve üst sınırlarla değişir.
- `RemotePowerUp`, LAN misafirinin ekranında yalnızca görünen güçlendirmedir. Etkisi ev sahibinde uygulanır, bu yüzden `Apply()` boştur.

---

## 2. Kediyi kim yönetiyor? (`IInputSource`)

Model, bir kediyi klavyenin mi, botun mu, ağdaki bir oyuncunun mu yönettiğini bilmez. Her kare `Player.Input.Read(...)` çağrılır ve bir `InputFrame` (yön + yumak bırak) döner. Yeni bir kontrol türü eklemek için yalnızca yeni bir sınıf yazılır.

```mermaid
classDiagram
    direction LR
    class IInputSource {
        <<interface>>
        +Read(Player self, Match match, float dt) InputFrame
    }
    class InputFrame {
        <<struct>>
        +int Dx
        +int Dy
        +bool Bomb
    }
    class KeyboardInput {
        -int scheme
        +Read(...) InputFrame
        +ReadDir(scheme, order)$
    }
    class BotBrain {
        +Read(...) InputFrame
        -TryBomb(...)$
    }
    class NetInput {
        +int Dx
        +int Dy
        +int Bc
        +Read(...) InputFrame
    }
    class Difficulty {
        +string Name
        +float ThinkMin
        +float ThinkMax
        +float Mistake
        +float Aggr
        +float BombP
        +Get(i)$ Difficulty
    }
    class BotPathing {
        <<static>>
        +DangerMap(Match, extraCell, extraRange)$
        +Bfs(Match, start, goal)$
        +Escape(Match, start, map, spd)$
    }
    class Player

    IInputSource <|.. KeyboardInput
    IInputSource <|.. BotBrain
    IInputSource <|.. NetInput
    IInputSource ..> InputFrame
    Player o-- IInputSource : Input
    BotBrain ..> Difficulty : Get(player.Diff)
    BotBrain ..> BotPathing
```

- `KeyboardInput`: 1. oyuncu WASD + Boşluk, 2. oyuncu yön tuşları + Enter.
- `BotBrain`: tehlike haritası (`DangerMap`) ile hangi hücrenin ne zaman alev alacağını hesaplar, kaçış yolu (`Escape`) arar, hedefe BFS ile gider. Dört seviye (Kolay, Normal, Zor, Usta) yalnızca `Difficulty` verisiyle ayrılır: düşünme süresi, hata oranı, saldırganlık, yumak bırakma olasılığı.
- `NetInput`: LAN misafirinden gelen son yön ve yumak sayacını tutar. Ev sahibi misafirin kedisini bununla yürütür.

---

## 3. Uygulama, arayüz ve çizim

`ArenaApp` sahnedeki tek giriş bileşenidir: maçı kurar, ekranları açar, her karede modeli ilerletir. Ekranlar ortak bir soyut sınıftan türer. `ArenaScreen.Create` iskeleti (karartma, tabela, içerik sütunu) kurar ve alt sınıfın `Build()` metodunu çağırır.

```mermaid
classDiagram
    direction TB
    class MonoBehaviour
    class ArenaApp {
        +Seat[] Seats
        +MatchRules Rules
        +Match Match
        +BoardView Board
        +ArenaUI UI
        +ArenaAudio Sfx
        +NetSession Net
        +QuickMatch(humans)
        +StartMatch()
        +NextRound()
        +Rematch()
        +BackToMenu()
        +TogglePause()
    }
    class BoardView {
        +Show(Match, isLocal)
        +ShowIdle()
    }
    class DarknessOverlay
    class ArenaAudio {
        +bool Muted
        +Play(id)
    }
    class ArenaUI {
        +ScreenId Current
        +Show(ScreenId)
        +RefreshHud()
    }
    class UIFactory {
        +Button(...)
        +Text(...)
        +Box(...)
        +Chip(...)
    }
    class HudPanel
    class BoardOverlay

    class ArenaScreen {
        <<abstract>>
        #ArenaApp App
        #UIFactory F
        #Vector2 SignSize*
        +Create(app, f, canvas)
        #Build()*
        +Refresh()
        +Tick(now)
    }
    class ResultScreen {
        <<abstract>>
        #string PrimaryLabel*
        #Primary()*
        #Fill(OverInfo)*
    }
    class MenuScreen
    class HelpScreen
    class ArenaSelectScreen
    class CatsScreen
    class RulesScreen
    class PauseScreen
    class LanScreen
    class LobbyScreen
    class WaitScreen
    class RoundScreen
    class MatchScreen

    MonoBehaviour <|-- ArenaApp
    MonoBehaviour <|-- BoardView
    MonoBehaviour <|-- DarknessOverlay
    MonoBehaviour <|-- ArenaAudio
    MonoBehaviour <|-- ArenaUI

    ArenaScreen <|-- MenuScreen
    ArenaScreen <|-- HelpScreen
    ArenaScreen <|-- ArenaSelectScreen
    ArenaScreen <|-- CatsScreen
    ArenaScreen <|-- RulesScreen
    ArenaScreen <|-- PauseScreen
    ArenaScreen <|-- LanScreen
    ArenaScreen <|-- LobbyScreen
    ArenaScreen <|-- WaitScreen
    ArenaScreen <|-- ResultScreen
    ResultScreen <|-- RoundScreen
    ResultScreen <|-- MatchScreen

    ArenaApp *-- ArenaUI
    ArenaApp *-- BoardView
    ArenaApp *-- ArenaAudio
    ArenaApp *-- NetSession
    ArenaApp --> Match
    ArenaUI *-- ArenaScreen
    ArenaUI *-- HudPanel
    ArenaUI *-- BoardOverlay
    ArenaUI --> UIFactory
    ArenaScreen --> UIFactory
    BoardView *-- DarknessOverlay
    BoardView ..> Match : okur
    Match ..> ArenaApp : Sound, HudChanged, RoundOver olayları
```

- **Model ile görünüm ayrı.** `Match` hiçbir görsel nesne bilmez. `BoardView` her karede modeli okuyup karoları, kedileri, yumakları ve alevleri yerleştirir. Model değişikliklerini olaylarla duyurur (`Sound`, `HudChanged`, `RoundOver`); `ArenaApp` bunlara abone olup ses çalar, künyeleri yeniler, sonuç ekranını açar.
- **Bütün çizimler koddan üretilir.** `CatArt` (12 kedi, 6 süs, 4 yön, 4 kare), `TileArt` (5 odanın zemini ve duvarları), `IconArt`, `ActorArt`. Ortak araç `PixelGrid` piksel ızgarasını sprite'a çevirir; üretilen sprite'lar önbelleğe alınır.
- **Arayüz koddan kurulur.** `UIFactory` düğme, yazı, kutu ve etiketleri aynı görünümle üretir. Sahnede hazır arayüz nesnesi yoktur.

---

## 4. LAN (yerel ağ) oyunu

Ev sahibi yetkilidir: maçın tek doğru kopyası ev sahibindedir. Misafirler yalnızca tuş bilgisini gönderir, ekranlarını ev sahibinden gelen durumla çizer.

```mermaid
classDiagram
    direction LR
    class NetSession {
        <<partial>>
        +NetRole Role
        +NetDiscovery Discovery
        +Host()
        +Join(ip)
        +HostTick()
        +GuestFrame(dt)
        +Poll()
        +Close()
        +InputFor(Player) IInputSource
    }
    class NetHost {
        +int Port = 7777
        +Dictionary Clients
        +Start(out error) bool
        +Send(id, line)
        +SendAll(line)
        +Stop()
    }
    class NetClient {
        +int State
        +Connect(host, port)
        +Send(line)
        +Close()
    }
    class LineConn {
        +int Id
        +Send(line)
        +Close()
    }
    class NetDiscovery {
        +StartListening()
        +Beacon(name, port)
        +Rooms() List~RoomInfo~
    }
    class RoomInfo {
        +string Name
        +string Ip
        +int Port
    }
    class NetMessages {
        <<JSON DTO>>
        HelloMsg, JoinMsg, LobbyMsg
        RoundMsg, StateMsg, OverMsg
    }
    class NetInput

    NetSession *-- NetDiscovery
    NetSession o-- NetHost : ev sahibiyse
    NetSession o-- NetClient : misafirse
    NetHost *-- LineConn
    NetClient *-- LineConn
    NetDiscovery ..> RoomInfo
    NetSession ..> NetMessages : JsonUtility
    NetSession ..> NetInput : misafir kedileri
```

- **Bağlantı:** TCP 7777. Her mesaj tek satırlık JSON'dur. Okuma ayrı bir iş parçacığında yapılır ve gelen satırlar kuyruğa (`ConcurrentQueue`) atılır. Oyun döngüsü kuyruğu ana iş parçacığında boşaltır, böylece Unity nesnelerine yalnızca ana iş parçacığı dokunur.
- **"Aynı ağ" listesi:** Ev sahibi UDP 7778'e saniyede bir `PATI_ARENA|oda adı|port` duyurusu yapar. Misafirler bu duyuruları dinleyip odaları listeler.
- **Mesaj türleri:** `hello`, `hosted`, `join`, `in`, `leave`, `joined`, `full`, `busy`, `lobby`, `r` (tur başlangıcı), `s` (durum, saniyede 20 kez), `over`, `end`.
- **Kopma:** Misafir oyundan çıkarsa koltuğuna Normal seviye bot oturur ve maç sürer.
