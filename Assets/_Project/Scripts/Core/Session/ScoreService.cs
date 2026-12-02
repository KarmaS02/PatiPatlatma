using System;

namespace PatiPatlatma.Core.Session
{
    /// <summary>Puan tablosu: hangi olayın kaç puan verdiği tek yerde durur.</summary>
    public static class ScoreRules
    {
        public const int BoxBroken = 10;
        public const int PowerUpCollected = 50;
        public const int TimeBonusPerSecond = 5;
        public const int LevelCleared = 500;
    }

    /// <summary>
    /// Oyun boyu skor (saf C#, test edilebilir). Bölüm başında bir kontrol noktası alır; bölüm yeniden
    /// başlatılınca o bölümde kazanılan puanlar geri alınır. Yüksek skor kalıcı depoya <see cref="IHighScoreStore"/> ile yazılır.
    /// </summary>
    public sealed class ScoreService
    {
        private readonly IHighScoreStore _store;
        private int _checkpoint;

        public int Score { get; private set; }
        public int HighScore { get; private set; }

        public event Action<int> ScoreChanged;
        public event Action<int> HighScoreChanged;

        public ScoreService(IHighScoreStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            HighScore = _store.Load();
        }

        public void Add(int points)
        {
            if (points <= 0) return;
            Score += points;
            ScoreChanged?.Invoke(Score);
        }

        public void ResetForNewGame()
        {
            _checkpoint = 0;
            Score = 0;
            ScoreChanged?.Invoke(Score);
        }

        /// <summary>Bölüm başlarken çağrılır.</summary>
        public void MarkCheckpoint() => _checkpoint = Score;

        /// <summary>Bölüm tekrar oynanırken o bölümde kazanılan puanları geri alır.</summary>
        public void RollbackToCheckpoint()
        {
            Score = _checkpoint;
            ScoreChanged?.Invoke(Score);
        }

        /// <summary>Kalan süre bonusu: tam saniye başına puan.</summary>
        public static int TimeBonus(float remainingSeconds) =>
            remainingSeconds <= 0f ? 0 : (int)remainingSeconds * ScoreRules.TimeBonusPerSecond;

        /// <summary>Skor rekoru geçtiyse kaydeder; yeni rekorsa true.</summary>
        public bool CommitHighScore()
        {
            if (Score <= HighScore) return false;
            HighScore = Score;
            _store.Save(HighScore);
            HighScoreChanged?.Invoke(HighScore);
            return true;
        }
    }

    /// <summary>Yüksek skor deposu (DIP): oyun PlayerPrefs, testler bellek içi sahte kullanır.</summary>
    public interface IHighScoreStore
    {
        int Load();
        void Save(int value);
    }

    public sealed class PlayerPrefsHighScoreStore : IHighScoreStore
    {
        private const string Key = "PatiPatlatma.HighScore";

        public int Load() => UnityEngine.PlayerPrefs.GetInt(Key, 0);

        public void Save(int value)
        {
            UnityEngine.PlayerPrefs.SetInt(Key, value);
            UnityEngine.PlayerPrefs.Save();
        }
    }

    public sealed class MemoryHighScoreStore : IHighScoreStore
    {
        public int Value { get; private set; }

        public MemoryHighScoreStore(int initial = 0) => Value = initial;

        public int Load() => Value;
        public void Save(int value) => Value = value;
    }
}
