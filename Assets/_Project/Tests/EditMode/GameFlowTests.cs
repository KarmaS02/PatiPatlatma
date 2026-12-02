using System.Collections.Generic;
using NUnit.Framework;
using PatiPatlatma.Core.Events;
using PatiPatlatma.Core.Session;
using PatiPatlatma.Core.States;
using PatiPatlatma.Data;
using PatiPatlatma.UI;
using UnityEngine;

namespace PatiPatlatma.Tests.EditMode
{
    internal sealed class FakeHost : IGameHost
    {
        public float TimeScale = 1f;
        public bool InputLocked;
        public readonly List<string> Log = new();

        public void SetTimeScale(float scale)
        {
            TimeScale = scale;
            Log.Add($"time {scale}");
        }

        public void SetGameplayInputLocked(bool locked)
        {
            InputLocked = locked;
            Log.Add($"lock {locked}");
        }
    }

    public class GameStateMachineTests
    {
        private FakeHost _host;
        private GameStateMachine _machine;

        [SetUp]
        public void SetUp()
        {
            _host = new FakeHost();
            _machine = GameStateMachine.CreateDefault(_host);
        }

        [Test]
        public void StartsInBoot_AndGoesToMenu()
        {
            Assert.AreEqual(GameStateId.Boot, _machine.CurrentId);
            Assert.IsTrue(_machine.TryTransition(GameStateId.MainMenu));
            Assert.IsTrue(_host.InputLocked, "Menüde oyun girdisi kilitli.");
            Assert.AreEqual(1f, _host.TimeScale);
        }

        [Test]
        public void FullLoop_MenuPlayPauseResumeWinMenu()
        {
            var seen = new List<GameStateId>();
            _machine.Changed += (_, next) => seen.Add(next);

            Assert.IsTrue(_machine.TryTransition(GameStateId.MainMenu));
            Assert.IsTrue(_machine.TryTransition(GameStateId.Playing));
            Assert.IsFalse(_host.InputLocked);

            Assert.IsTrue(_machine.TryTransition(GameStateId.Paused));
            Assert.AreEqual(0f, _host.TimeScale, "Duraklatınca dünya donar.");
            Assert.IsTrue(_host.InputLocked);

            Assert.IsTrue(_machine.TryTransition(GameStateId.Playing));
            Assert.AreEqual(1f, _host.TimeScale);

            Assert.IsTrue(_machine.TryTransition(GameStateId.Win));
            Assert.IsTrue(_host.InputLocked);
            Assert.IsTrue(_machine.TryTransition(GameStateId.MainMenu));

            CollectionAssert.AreEqual(new[]
            {
                GameStateId.MainMenu, GameStateId.Playing, GameStateId.Paused,
                GameStateId.Playing, GameStateId.Win, GameStateId.MainMenu,
            }, seen);
        }

        [Test]
        public void IllegalTransitions_AreRejected_WithoutSideEffects()
        {
            _machine.TryTransition(GameStateId.MainMenu);
            _host.Log.Clear();

            Assert.IsFalse(_machine.TryTransition(GameStateId.Paused), "Menüden duraklatmaya geçilmez.");
            Assert.IsFalse(_machine.TryTransition(GameStateId.Win));
            Assert.IsFalse(_machine.TryTransition(GameStateId.MainMenu), "Kendine geçiş yalnızca Playing için var.");
            Assert.AreEqual(GameStateId.MainMenu, _machine.CurrentId);
            Assert.IsEmpty(_host.Log);
        }

        [Test]
        public void PausedCannotWin_ButLoseGoesThroughPlaying()
        {
            _machine.TryTransition(GameStateId.Playing);
            _machine.TryTransition(GameStateId.Paused);
            Assert.IsFalse(_machine.CanTransitionTo(GameStateId.Win));
            Assert.IsFalse(_machine.CanTransitionTo(GameStateId.Lose));
            Assert.IsTrue(_machine.CanTransitionTo(GameStateId.MainMenu));
        }

        [Test]
        public void ExitRunsBeforeEnter()
        {
            _machine.TryTransition(GameStateId.Playing);
            _machine.TryTransition(GameStateId.Paused);
            _host.Log.Clear();

            _machine.TryTransition(GameStateId.MainMenu);
            CollectionAssert.AreEqual(new[] { "time 1", "time 1", "lock True" }, _host.Log, "Paused.Exit, sonra MainMenu.Enter.");
        }
    }

    public class SessionServiceTests
    {
        [Test]
        public void Timer_CountsDown_RaisesWholeSeconds_ThenExpiresOnce()
        {
            var timer = new LevelTimer(3f);
            var seconds = new List<int>();
            int expired = 0;
            timer.SecondChanged += seconds.Add;
            timer.Expired += () => expired++;

            timer.Tick(1f);
            Assert.AreEqual(0, seconds.Count, "Başlatılmadan ilerlemez.");

            timer.Start();
            Assert.AreEqual(3, timer.DisplaySeconds);
            timer.Tick(0.5f);
            Assert.AreEqual(3, timer.DisplaySeconds, "Yukarı yuvarlanır.");
            timer.Tick(0.6f);
            timer.Tick(1f);
            timer.Tick(5f);
            timer.Tick(1f);

            CollectionAssert.AreEqual(new[] { 2, 1, 0 }, seconds);
            Assert.AreEqual(1, expired);
            Assert.IsTrue(timer.IsExpired);
            Assert.AreEqual(0f, timer.Remaining);
        }

        [Test]
        public void Timer_ZeroLimit_IsInfinite()
        {
            var timer = new LevelTimer(0f);
            bool expired = false;
            timer.Expired += () => expired = true;
            timer.Start();
            timer.Tick(9999f);
            Assert.IsTrue(timer.IsInfinite);
            Assert.IsFalse(expired);
            Assert.AreEqual(-1, timer.DisplaySeconds);
        }

        [Test]
        public void Timer_Stop_FreezesTime()
        {
            var timer = new LevelTimer(10f);
            timer.Start();
            timer.Tick(2f);
            timer.Stop();
            timer.Tick(5f);
            Assert.AreEqual(8f, timer.Remaining, 1e-4f);
        }

        [Test]
        public void Lives_CountDownToGameOver()
        {
            var lives = new LifeCounter(3);
            var seen = new List<int>();
            lives.Changed += seen.Add;

            Assert.IsTrue(lives.LoseLife());
            Assert.IsTrue(lives.LoseLife());
            Assert.IsFalse(lives.LoseLife(), "Son can gidince oyun biter.");
            Assert.IsTrue(lives.IsGameOver);
            Assert.IsFalse(lives.LoseLife());
            CollectionAssert.AreEqual(new[] { 2, 1, 0 }, seen);

            lives.Reset(3);
            Assert.AreEqual(3, lives.Lives);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => lives.Reset(0));
        }

        [Test]
        public void Score_Checkpoint_RollsBackLevelPoints()
        {
            var score = new ScoreService(new MemoryHighScoreStore());
            score.Add(100);
            score.MarkCheckpoint();
            score.Add(ScoreRules.BoxBroken);
            score.Add(-50);
            Assert.AreEqual(110, score.Score, "Negatif puan yok sayılır.");

            score.RollbackToCheckpoint();
            Assert.AreEqual(100, score.Score);

            score.ResetForNewGame();
            Assert.AreEqual(0, score.Score);
        }

        [Test]
        public void Score_HighScore_PersistsOnlyWhenBeaten()
        {
            var store = new MemoryHighScoreStore(500);
            var score = new ScoreService(store);
            Assert.AreEqual(500, score.HighScore);

            score.Add(300);
            Assert.IsFalse(score.CommitHighScore());
            Assert.AreEqual(500, store.Value);

            score.Add(400);
            Assert.IsTrue(score.CommitHighScore());
            Assert.AreEqual(700, store.Value);
            Assert.AreEqual(700, new ScoreService(store).HighScore, "Yeni oturum rekoru depodan okur.");
        }

        [Test]
        public void TimeBonus_UsesWholeSeconds()
        {
            Assert.AreEqual(0, ScoreService.TimeBonus(-1f));
            Assert.AreEqual(0, ScoreService.TimeBonus(0.9f));
            Assert.AreEqual(10 * ScoreRules.TimeBonusPerSecond, ScoreService.TimeBonus(10.7f));
        }

        [Test]
        public void Hud_FormatsTime()
        {
            Assert.AreEqual("--:--", HudScreen.FormatTime(-1f));
            Assert.AreEqual("3:00", HudScreen.FormatTime(180f));
            Assert.AreEqual("0:09", HudScreen.FormatTime(8.2f));
            Assert.AreEqual("0:00", HudScreen.FormatTime(0f));
        }
    }

    public class GameEventTests
    {
        [Test]
        public void ValueEvent_ReplaysLastValueToLateSubscribers()
        {
            var channel = ScriptableObject.CreateInstance<IntGameEvent>();
            try
            {
                int early = -1, late = -1, noReplay = -1;
                channel.Subscribe(v => early = v);
                channel.Raise(42);
                channel.Subscribe(v => late = v);
                channel.Subscribe(v => noReplay = v, replay: false);

                Assert.AreEqual(42, early);
                Assert.AreEqual(42, late, "Sonradan açılan ekran güncel değeri hemen alır.");
                Assert.AreEqual(-1, noReplay);

                channel.ClearValue();
                int afterClear = -1;
                channel.Subscribe(v => afterClear = v);
                Assert.AreEqual(-1, afterClear);
            }
            finally
            {
                Object.DestroyImmediate(channel);
            }
        }

        [Test]
        public void Unsubscribe_StopsDelivery()
        {
            var channel = ScriptableObject.CreateInstance<GameEvent>();
            try
            {
                int count = 0;
                void Handler() => count++;
                channel.Subscribe(Handler);
                channel.Raise();
                channel.Unsubscribe(Handler);
                channel.Raise();
                Assert.AreEqual(1, count);
            }
            finally
            {
                Object.DestroyImmediate(channel);
            }
        }

        [Test]
        public void Channels_ClearSessionValues_KeepsHighScore()
        {
            var channels = GameEventChannels.CreateRuntime();
            channels.OnScoreChanged.Raise(10);
            channels.OnHighScoreChanged.Raise(99);
            channels.ClearSessionValues();
            Assert.IsFalse(channels.OnScoreChanged.HasValue);
            Assert.IsTrue(channels.OnHighScoreChanged.HasValue);
        }

        [Test]
        public void Catalog_NextAfter()
        {
            var a = ScriptableObject.CreateInstance<LevelData>();
            var b = ScriptableObject.CreateInstance<LevelData>();
            var catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            catalog.Configure(new[] { a, b }, "MainMenu", "Gameplay");

            Assert.AreSame(a, catalog.First);
            Assert.AreSame(b, catalog.NextAfter(a));
            Assert.IsNull(catalog.NextAfter(b));
            Assert.IsNull(catalog.NextAfter(null));
        }
    }
}
