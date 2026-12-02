using System;

namespace PatiPatlatma.Core.Session
{
    /// <summary>Oyuncunun kalan canları (saf C#). Bölümden bağımsızdır; oyun boyu taşınır.</summary>
    public sealed class LifeCounter
    {
        public int Lives { get; private set; }
        public bool IsGameOver => Lives <= 0;

        public event Action<int> Changed;

        public LifeCounter(int startingLives) => Reset(startingLives);

        public void Reset(int startingLives)
        {
            if (startingLives < 1) throw new ArgumentOutOfRangeException(nameof(startingLives));
            Lives = startingLives;
            Changed?.Invoke(Lives);
        }

        /// <summary>Bir can düşer; can kaldıysa true (yeniden doğulur), bittiyse false.</summary>
        public bool LoseLife()
        {
            if (IsGameOver) return false;
            Lives--;
            Changed?.Invoke(Lives);
            return !IsGameOver;
        }
    }
}
