# Pati Patlatma — Sınıf Diyagramları

Diyagramlar Mermaid ile yazıldı (GitHub, VS Code ve çoğu Markdown görüntüleyici doğrudan çizer).
Okunabilirlik için sistem dört parçaya ayrıldı. Her diyagramda yalnızca mimariyi anlatan üyeler gösterilir.

Gösterim: `<|--` kalıtım, `<|..` arayüz uygulama, `*--` bileşim (composition), `o--` birleştirme (aggregation), `-->` ilişki / kullanım, `..>` bağımlılık (olay ya da oluşturma).

---

## 1. Varlık hiyerarşisi ve arayüzler

Grid üzerindeki her nesne `GridEntity`'den türer. Patlama sistemi hücredeki nesnelerin türünü bilmez, yalnızca `IExplodable` / `IDamageable` / `IFreezable` arayüzlerini çağırır (polimorfizm).

```mermaid
classDiagram
    direction TB
    class MonoBehaviour
    class IGridOccupant {
        <<interface>>
        +GridPosition Position
    }
    class IDamageable {
        <<interface>>
        +TakeDamage(DamageInfo)
    }
    class IFreezable {
        <<interface>>
        +Freeze(float)
    }
    class IExplodable {
        <<interface>>
        +OnExplosionHit(ExplosionContext)
    }
    class IKickable {
        <<interface>>
        +Kick(Direction)
    }
    class IStepTrigger {
        <<interface>>
        +OnEntered(IGridOccupant)
    }
    class ICollectible {
        <<interface>>
        +Collect(Player)
    }
    class IAIAgent {
        <<interface>>
    }

    class GridEntity {
        <<abstract>>
        +GridPosition Position
        #GridManager Grid
        +Teleport(GridPosition)
    }
    class Character {
        <<abstract>>
        +bool IsAlive
        +bool IsInvulnerable
        +event Damaged
        +event Died
        +Kill()
        #OnDeath()*
    }
    class Player {
        +PlayerStats Stats
        +BombInventory Bombs
        +bool InputLocked
        +Respawn(GridPosition)
    }
    class Enemy {
        <<abstract>>
        +EnemyData Data
        +static event AnyDied
        #CreateStrategy()* IMovementStrategy
    }
    class WandererEnemy
    class ChaserEnemy
    class BomberEnemy
    class MapObject {
        <<abstract>>
    }
    class IndestructibleWall
    class DestructibleBlock {
        +static event AnyBroken
    }
    class ExplosiveBarrel
    class PortalTile
    class PowerUp {
        +static event AnyCollected
    }

    MonoBehaviour <|-- GridEntity
    IGridOccupant <|.. GridEntity
    GridEntity <|-- Character
    GridEntity <|-- MapObject
    GridEntity <|-- PowerUp
    GridEntity <|-- Bomb
    IDamageable <|.. Character
    IFreezable <|.. Character
    Character <|-- Player
    Character <|-- Enemy
    IAIAgent <|.. Enemy
    IGridOccupant <|-- IAIAgent
    Enemy <|-- WandererEnemy
    Enemy <|-- ChaserEnemy
    Enemy <|-- BomberEnemy
    IExplodable <|.. MapObject
    MapObject <|-- IndestructibleWall
    MapObject <|-- DestructibleBlock
    MapObject <|-- ExplosiveBarrel
    MapObject <|-- PortalTile
    IStepTrigger <|.. PortalTile
    ICollectible <|.. PowerUp
    IStepTrigger <|.. PowerUp
    IExplodable <|.. PowerUp

    class Bomb {
        <<abstract>>
    }
    IExplodable <|.. Bomb

    Character *-- GridMover : bileşim
    Player *-- PlayerStats
    Player *-- BombInventory
    Player --> PlayerInputHandler
    Enemy *-- EnemyBrain
```

---

## 2. Bombalar, patlama, fabrikalar ve havuz

**Template Method:** `Bomb` patlama akışını (kur → say → patla → temizle) tek yerde tutar. Alt sınıflar yalnızca `CreatePattern()` (şekil) ve `CreateEffect()` (etki) kancalarını değiştirir.

**Strategy:** Patlama şekli `IExplosionPattern`, etkisi `ExplosionEffect` sınıflarıdır.

**Factory + Object Pool:** Bomba, düşman ve power-up yaratma bilgisi fabrikalarda toplanır. `ExplosionService` aynı karede gelen zincir istekleri **kuyrukta** işler.

```mermaid
classDiagram
    direction LR
    class Bomb {
        <<abstract>>
        +BombData Data
        +Character Owner
        +event Finished
        +Arm(BombData, Character, int)
        +Detonate()
        #CreatePattern() IExplosionPattern
        #CreateEffect() ExplosionEffect
    }
    class FusedBomb {
        <<abstract>>
        +Kick(Direction)
    }
    class StandardBomb
    class IceBomb
    class PiercingBomb
    class Mine
    Bomb <|-- FusedBomb
    FusedBomb <|-- StandardBomb
    FusedBomb <|-- IceBomb
    FusedBomb <|-- PiercingBomb
    Bomb <|-- Mine
    IKickable <|.. FusedBomb
    IStepTrigger <|.. Mine

    class IExplosionPattern {
        <<interface>>
        +GetCells(grid, origin, range)
    }
    class CrossPattern
    class PiercingPattern
    IExplosionPattern <|.. CrossPattern
    CrossPattern <|-- PiercingPattern

    class ExplosionEffect {
        <<abstract>>
        +ExplosionVisual Visual
        +ApplyTo(target, origin, source)*
    }
    class DamageEffect
    class FreezeEffect
    ExplosionEffect <|-- DamageEffect
    ExplosionEffect <|-- FreezeEffect

    class ExplosionRequest {
        +GridPosition Origin
        +int Range
        +IExplosionPattern Pattern
        +ExplosionEffect Effect
        +object Source
    }
    class ExplosionService {
        +event Exploded
        +RequestExplosion(ExplosionRequest)
    }
    class ExplosionProcessor {
        -Queue~ExplosionRequest~ pending
    }
    ExplosionRequest o-- IExplosionPattern
    ExplosionRequest o-- ExplosionEffect
    ExplosionService *-- ExplosionProcessor
    ExplosionProcessor ..> IExplodable : OnExplosionHit
    Bomb ..> ExplosionService : istek

    class BombData {
        <<ScriptableObject>>
        +Bomb Prefab
        +float FuseTime
        +ExplosionVisual Visual
    }
    class BombFactory {
        +event BombSpawned
        +TrySpawn(BombData, cell, owner, range, out Bomb) bool
    }
    class ObjectPool~T~ {
        +Get() T
        +Release(T)
    }
    class EnemyFactory {
        +event EnemyDied
        +event AllEnemiesDefeated
    }
    class PowerUpFactory
    BombFactory *-- ObjectPool~T~
    BombFactory ..> Bomb : oluşturur
    BombFactory --> BombData
    PowerUpFactory --> LootTable
    EnemyFactory ..> Enemy : oluşturur

    class BombInventory {
        +BombData Current
        +Cycle()
    }
    BombInventory --> BombFactory

    class PowerUpEffect {
        <<abstract ScriptableObject>>
        +Apply(PlayerStats)*
    }
    PowerUpEffect <|-- SpeedEffect
    PowerUpEffect <|-- RangeEffect
    PowerUpEffect <|-- BombCountEffect
    PowerUpEffect <|-- ShieldEffect
    PowerUpEffect <|-- KickEffect
```

---

## 3. Düşman yapay zekâsı (State + Strategy)

`EnemyBrain` bir durum makinesidir (Patrol / Chase / Frozen / Dead). Hareket kararını durum değil, bir **strateji** verir. Bu sayede yeni bir düşman türü yalnızca yeni bir strateji sınıfıdır.

```mermaid
classDiagram
    direction LR
    class EnemyBrain {
        +IEnemyState Current
        +event StateChanged
        +Update(float)
    }
    class IEnemyState {
        <<interface>>
        +Enter(Enemy)
        +Tick(Enemy, float)
        +Exit(Enemy)
    }
    EnemyBrain o-- IEnemyState
    IEnemyState <|.. PatrolState
    IEnemyState <|.. ChaseState
    IEnemyState <|.. FrozenState
    IEnemyState <|.. DeadState

    class IMovementStrategy {
        <<interface>>
        +NextMove(IAIAgent, AIContext) Direction
    }
    class ITrackingStrategy {
        <<interface>>
        +IsTracking(IAIAgent, AIContext) bool
    }
    IMovementStrategy <|.. RandomWanderStrategy
    IMovementStrategy <|.. ChaseStrategy
    ITrackingStrategy <|.. ChaseStrategy
    IMovementStrategy <|.. BomberStrategy
    ITrackingStrategy <|.. BomberStrategy

    class AIContext {
        +GridModel Grid
        +DangerMap Danger
    }
    class AIService
    class Pathfinding {
        <<static>>
        +FindNearest(...)
    }
    AIContext *-- DangerMap
    ChaseStrategy ..> Pathfinding
    BomberStrategy ..> Pathfinding
    BomberStrategy ..> BombFactory
    AIService ..> AIContext
    Enemy *-- EnemyBrain
    Enemy --> IMovementStrategy
```

---

## 4. Oyun akışı, olay kanalları, arayüz ve ses (State + Observer)

`GameManager` kalıcıdır ve `GameStateMachine`'i barındırır. Bölüm kurallarını sahneyle birlikte yaşayan `LevelSession` uygular.

UI ve ses **hiçbir oyun sınıfını sorgulamaz**: yalnızca ScriptableObject olay kanallarını (`GameEvent<T>`) dinler ve komutları `IGameCommands` üzerinden verir.

`LevelFeedback` oyun olaylarını "ses çal" ve "kamera sars" kanal olaylarına çevirir.

```mermaid
classDiagram
    direction TB
    class IGameHost {
        <<interface>>
    }
    class IGameCommands {
        <<interface>>
        +StartNewGame()
        +TogglePause()
        +RestartLevel()
        +NextLevel()
        +QuitToMenu()
        +QuitApplication()
    }
    class GameManager {
        +GameStateMachine States
        +ScoreService Score
        +LifeCounter Lives
        +LevelSession Session
        +OnLevelLoaded(LevelLoader)
        +CompleteLevel(float)
        +FailLevel()
    }
    IGameHost <|.. GameManager
    IGameCommands <|.. GameManager
    GameManager *-- GameStateMachine
    GameManager *-- ScoreService
    GameManager *-- LifeCounter
    GameManager --> LevelCatalog

    class GameStateMachine {
        +IGameState Current
        +TryTransition(GameStateId) bool
    }
    class IGameState {
        <<interface>>
    }
    class GameState {
        <<abstract>>
    }
    class ResultState {
        <<abstract>>
    }
    GameStateMachine o-- IGameState
    IGameState <|.. GameState
    GameState <|-- BootState
    GameState <|-- MainMenuState
    GameState <|-- PlayingState
    GameState <|-- PausedState
    GameState <|-- ResultState
    ResultState <|-- WinState
    ResultState <|-- LoseState

    class LevelSession {
        +LevelTimer Timer
        +Begin(GameManager, LevelBuilder, LevelData)
    }
    class LevelFeedback {
        +Begin(GameEventChannels, Player)
    }
    class LevelLoader
    class LevelBuilder
    LevelLoader *-- LevelBuilder
    LevelLoader ..> GameManager : OnLevelLoaded
    GameManager ..> LevelSession : ekler
    GameManager ..> LevelFeedback : ekler
    LevelSession *-- LevelTimer
    LevelBuilder --> LevelData
    LevelBuilder --> LevelLayout

    class GameEvent~T~ {
        <<abstract ScriptableObject>>
        +T LastValue
        +Raise(T)
        +Subscribe(listener, replay)
        +Unsubscribe(listener)
    }
    class GameEventChannels {
        <<ScriptableObject>>
        +OnStateChanged
        +OnScoreChanged
        +OnHealthChanged
        +OnTimerTick
        +OnSound
        +OnCameraShake
    }
    GameEventChannels o-- GameEvent~T~
    GameManager ..> GameEventChannels : yayınlar
    LevelSession ..> GameEventChannels : yayınlar
    LevelFeedback ..> GameEventChannels : yayınlar

    class UIScreen {
        <<abstract>>
        #GameEventChannels Channels
        #IGameCommands Commands
        +Initialize(channels, commands)
        +SetVisible(bool)
        #OnInitialize()
        #Bind(Button, Action)
    }
    UIScreen <|-- MainMenuScreen
    UIScreen <|-- HudScreen
    UIScreen <|-- PauseScreen
    UIScreen <|-- ResultScreen
    ScreenRouter o-- UIScreen
    ScreenRouter ..> GameEventChannels : dinler
    UIScreen ..> GameEventChannels : dinler
    UIScreen --> IGameCommands

    class AudioService {
        +SoundId CurrentMusic
        +Play(SoundId)
        +PlayMusic(SoundId)
    }
    class SoundLibrary {
        <<ScriptableObject>>
        +TryGet(SoundId, out Entry) bool
    }
    class CameraShake {
        +Shake(float)
    }
    AudioService --> SoundLibrary
    AudioService ..> GameEventChannels : dinler
    CameraShake ..> GameEventChannels : dinler

    class ServiceLocator {
        <<static>>
        +Register(T)
        +Get() T
        +TryGet(out T) bool
    }
    class IHighScoreStore {
        <<interface>>
    }
    ScoreService --> IHighScoreStore
    IHighScoreStore <|.. PlayerPrefsHighScoreStore
    IHighScoreStore <|.. MemoryHighScoreStore
```
