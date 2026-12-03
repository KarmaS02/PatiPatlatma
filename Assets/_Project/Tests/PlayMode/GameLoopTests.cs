using System.Collections;
using System.Linq;
using NUnit.Framework;
using PatiPatlatma.Core;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Core.States;
using PatiPatlatma.Entities.Enemies;
using PatiPatlatma.GameFlow;
using PatiPatlatma.Level;
using PatiPatlatma.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PatiPatlatma.Tests.PlayMode
{
    /// <summary>
    /// Ana menüden kazanma/kaybetmeye tam döngü: Boot → MainMenu → Gameplay → Pause → Lose/Win → MainMenu.
    /// Her test temiz bir GameManager ile başlar; kalıcı yüksek skor testten önce saklanıp sonra geri yüklenir.
    /// </summary>
    public class GameLoopTests : InputTestFixture
    {
        private const string HighScoreKey = "PatiPatlatma.HighScore";
        private int _savedHighScore;

        private GameManager Game => GameManager.Instance;

        public override void Setup()
        {
            base.Setup();
            _savedHighScore = PlayerPrefs.GetInt(HighScoreKey, 0);
            DestroyManager();
        }

        public override void TearDown()
        {
            DestroyManager();
            Time.timeScale = 1f;
            PlayerPrefs.SetInt(HighScoreKey, _savedHighScore);
            base.TearDown();
        }

        private static void DestroyManager()
        {
            if (GameManager.Instance != null) Object.DestroyImmediate(GameManager.Instance.gameObject);
            LevelLoader.Pending = null;
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition, float timeout = 5f)
        {
            float t = 0f;
            while (!condition() && t < timeout)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.IsTrue(condition(), "Koşul zaman aşımına uğradı.");
        }

        private IEnumerator BootToMenu()
        {
            // Boot Pati Arena'ya açılır; eski bölümlü kampanya oyunda yok, testleri GameManager ile doğrudan başlatır.
            yield return SceneManager.LoadSceneAsync(GameConstants.BootSceneName, LoadSceneMode.Single);
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == PatiPatlatma.Arena.ArenaApp.SceneName);
            GameManager.Ensure().QuitToMenu();
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "MainMenu" && Game != null);
            yield return null;
        }

        private IEnumerator StartGame()
        {
            yield return BootToMenu();
            Game.StartNewGame();
            yield return WaitUntil(() => Game.States.CurrentId == GameStateId.Playing && Game.Session != null);
        }

        private T Screen<T>() where T : UIScreen => Game.GetComponentInChildren<T>(includeInactive: true);

        [UnityTest]
        public IEnumerator Boot_GoesToMainMenu_WithMenuScreenOnly()
        {
            yield return BootToMenu();

            Assert.AreEqual(GameStateId.MainMenu, Game.States.CurrentId);
            Assert.IsTrue(Screen<MainMenuScreen>().IsVisible);
            Assert.IsFalse(Screen<HudScreen>().IsVisible);
            Assert.AreEqual(1, Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Length, "Tek EventSystem.");
        }

        [UnityTest]
        public IEnumerator PlayButton_LoadsFirstLevel_AndShowsHud()
        {
            yield return BootToMenu();
            var play = Screen<MainMenuScreen>().GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.name == "PlayButton");
            play.onClick.Invoke();
            yield return WaitUntil(() => Game.States.CurrentId == GameStateId.Playing && Game.Session != null);

            Assert.AreEqual(Game.Catalog.GameplayScene, SceneManager.GetActiveScene().name);
            Assert.AreSame(Game.Catalog.First, Game.CurrentLevel);
            Assert.IsTrue(Screen<HudScreen>().IsVisible);
            Assert.IsFalse(Screen<MainMenuScreen>().IsVisible);
            Assert.AreEqual(3, Game.Channels.OnHealthChanged.LastValue);
            Assert.AreEqual(4, Game.Channels.OnEnemyKilled.LastValue, "Kalan düşman bölüm başında yayınlanır.");
            Assert.IsNotNull(Game.Channels.OnBombTypeChanged.LastValue);
        }

        [UnityTest]
        public IEnumerator Pause_FreezesWorld_AndLocksPlayer_EscapeResumes()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            yield return StartGame();
            var player = ServiceLocator.Get<LevelLoader>().Builder.Player;

            Press(keyboard.escapeKey);
            yield return null;
            Release(keyboard.escapeKey);
            yield return null;

            Assert.AreEqual(GameStateId.Paused, Game.States.CurrentId);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(player.InputLocked);
            Assert.IsTrue(Screen<PauseScreen>().IsVisible);
            float remaining = Game.Session.Timer.Remaining;

            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(remaining, Game.Session.Timer.Remaining, "Duraklatmada süre akmaz.");

            Press(keyboard.escapeKey);
            yield return null;
            Release(keyboard.escapeKey);
            yield return null;

            Assert.AreEqual(GameStateId.Playing, Game.States.CurrentId);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(player.InputLocked);
            Assert.IsFalse(Screen<PauseScreen>().IsVisible);
        }

        [UnityTest]
        public IEnumerator Death_CostsALife_ThenRespawnsAtStart()
        {
            yield return StartGame();
            var builder = ServiceLocator.Get<LevelLoader>().Builder;
            var player = builder.Player;
            player.Teleport(player.Position.Step(Grid.Direction.Right));

            player.Kill();
            Assert.AreEqual(2, Game.Lives.Lives);
            Assert.AreEqual(2, Game.Channels.OnHealthChanged.LastValue);

            yield return WaitUntil(() => player.IsAlive, Game.RespawnDelay + 1f);
            Assert.AreEqual(builder.Layout.PlayerSpawn, player.Position);
            Assert.IsTrue(player.IsInvulnerable, "Yeniden doğunca kısa dokunulmazlık.");
            Assert.AreEqual(GameStateId.Playing, Game.States.CurrentId);
        }

        [UnityTest]
        public IEnumerator LosingAllLives_ShowsLoseScreen_RetryRestoresLives()
        {
            yield return StartGame();
            var player = ServiceLocator.Get<LevelLoader>().Builder.Player;
            while (!Game.Lives.IsGameOver) // düşman da yakalayabilir: canlar bitene kadar öldür
            {
                yield return WaitUntil(() => player.IsAlive || Game.Lives.IsGameOver, Game.RespawnDelay + 3f); // tam takımda kare süreleri uzayabiliyor
                if (player.IsAlive) player.Kill();
            }

            yield return WaitUntil(() => Game.States.CurrentId == GameStateId.Lose, Game.ResultDelay + 1f);
            var result = Screen<ResultScreen>();
            Assert.IsTrue(result.IsVisible);
            Assert.AreEqual(false, result.LastOutcome);
            Assert.IsTrue(ServiceLocator.Get<LevelLoader>().Builder.Player.InputLocked);

            Game.RestartLevel();
            yield return WaitUntil(() => Game.States.CurrentId == GameStateId.Playing && Game.Session != null);
            Assert.AreEqual(3, Game.Lives.Lives, "Oyun bittiyse tekrar dene tam canla başlar.");
            Assert.IsFalse(result.IsVisible);
        }

        [UnityTest]
        public IEnumerator DefeatingAllEnemies_Wins_WithScoreAndBonus_ThenMenu()
        {
            yield return StartGame();
            var factory = ServiceLocator.Get<EnemyFactory>();
            int expected = factory.Alive.Sum(e => e.Data.ScoreValue);

            foreach (var enemy in factory.Alive.ToList()) enemy.Kill();
            Assert.AreEqual(0, Game.Channels.OnEnemyKilled.LastValue);

            yield return WaitUntil(() => Game.States.CurrentId == GameStateId.Win, Game.ResultDelay + 1f);
            Assert.GreaterOrEqual(Game.Score.Score, expected + Core.Session.ScoreRules.LevelCleared, "Düşman puanları + bölüm bonusu.");
            Assert.AreEqual(Game.Score.Score, Game.Score.HighScore, "Rekor kaydedildi.");
            Assert.AreEqual(true, Screen<ResultScreen>().LastOutcome);

            Game.QuitToMenu();
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "MainMenu");
            Assert.AreEqual(GameStateId.MainMenu, Game.States.CurrentId);
            Assert.IsTrue(Screen<MainMenuScreen>().IsVisible);
            Assert.IsFalse(Screen<ResultScreen>().IsVisible);
        }

        [UnityTest]
        public IEnumerator WinningLevel_NextLevel_LoadsSecondLevel_KeepingScore()
        {
            yield return StartGame();
            Assert.IsTrue(Game.HasNextLevel);
            foreach (var enemy in ServiceLocator.Get<EnemyFactory>().Alive.ToList()) enemy.Kill();
            yield return WaitUntil(() => Game.States.CurrentId == GameStateId.Win, Game.ResultDelay + 1f);
            int score = Game.Score.Score;

            Game.NextLevel();
            yield return WaitUntil(() => Game.States.CurrentId == GameStateId.Playing && Game.CurrentLevel.name == "Level_02");
            Assert.AreEqual(score, Game.Score.Score, "Skor bölümler arasında taşınır.");
            Assert.Greater(ServiceLocator.Get<EnemyFactory>().Alive.Count, 0);
            Assert.IsTrue(Screen<HudScreen>().IsVisible);
        }

        [UnityTest]
        public IEnumerator Audio_MenuAndGameMusic_FollowState_ResultStopsMusic()
        {
            yield return BootToMenu();
            var audio = Game.GetComponentInChildren<Audio.AudioService>(true);
            Assert.AreEqual(Audio.SoundId.MenuMusic, audio.CurrentMusic);

            Game.StartNewGame();
            yield return WaitUntil(() => Game.States.CurrentId == GameStateId.Playing && Game.Session != null);
            Assert.AreEqual(Audio.SoundId.GameMusic, audio.CurrentMusic);

            Game.FailLevel(); // kalan canlardan bağımsız: bölüm kaybı
            yield return WaitUntil(() => Game.States.CurrentId == GameStateId.Lose, Game.ResultDelay + 1f);
            Assert.AreEqual(Audio.SoundId.None, audio.CurrentMusic);
            Assert.AreEqual(Audio.SoundId.LoseJingle, audio.LastPlayed);
        }

        [UnityTest]
        public IEnumerator Feedback_BombPlacementAndExplosion_PlaySounds_AndShakeCamera()
        {
            yield return StartGame();
            var audio = Game.GetComponentInChildren<Audio.AudioService>(true);
            var player = Object.FindAnyObjectByType<Entities.Players.Player>();
            var factory = ServiceLocator.Get<Bombs.BombFactory>();

            Assert.IsTrue(factory.TrySpawn(player.Bombs.Current, player.Position, player, 1, out var bomb));
            Assert.AreEqual(Audio.SoundId.BombPlace, audio.LastPlayed);

            var shake = Camera.main.GetComponent<FX.CameraShake>();
            Assert.IsNotNull(shake, "Bölüm kamerasına sarsıntı bileşeni eklenir.");
            var camStart = Camera.main.transform.position;
            bool shook = false;
            bool exploded = false;
            ServiceLocator.Get<Bombs.ExplosionService>().Exploded += (_, _) => exploded = true;
            float t = 0f;
            while (!exploded && t < 6f) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(exploded, "Bomba patlamalı.");
            yield return null;
            shook = shake.IsShaking;
            Assert.IsTrue(shook, "Ateş patlaması kamerayı sarsar.");
            Assert.That(audio.LastPlayed, Is.EqualTo(Audio.SoundId.Explosion).Or.EqualTo(Audio.SoundId.PlayerHurt)
                .Or.EqualTo(Audio.SoundId.PlayerDeath).Or.EqualTo(Audio.SoundId.BoxBreak));

            yield return WaitUntil(() => !shake.IsShaking, 2f);
            Assert.AreEqual(camStart, Camera.main.transform.position, "Sarsıntı bitince kamera yerine döner.");
        }

        [UnityTest]
        public IEnumerator LevelSceneOpenedDirectly_StartsStandaloneSession()
        {
            yield return SceneManager.LoadSceneAsync("Level_Test", LoadSceneMode.Single);
            yield return null;

            Assert.IsNotNull(Game, "Bölüm sahnesi doğrudan açılınca yönetici kendiliğinden oluşur.");
            Assert.AreEqual(GameStateId.Playing, Game.States.CurrentId);
            Assert.IsTrue(Game.Session.Timer.IsInfinite);
            Assert.AreEqual(-1f, Game.Channels.OnTimerTick.LastValue);
        }
    }
}
