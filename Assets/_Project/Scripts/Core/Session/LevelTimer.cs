using System;

namespace PatiPatlatma.Core.Session
{
    /// <summary>
    /// Bölüm geri sayımı (saf C#). Zamanı kendisi okumaz, <see cref="Tick"/> ile beslenir — testte saniyeler
    /// elle ilerletilir. Limit 0 ise süresizdir. Gösterilen tam saniye değiştikçe <see cref="SecondChanged"/> yayınlar,
    /// böylece HUD her karede değil saniyede bir yeniden çizilir.
    /// </summary>
    public sealed class LevelTimer
    {
        private int _lastShownSecond;

        public float Limit { get; }
        public float Elapsed { get; private set; }
        public bool IsInfinite => Limit <= 0f;
        public bool IsExpired { get; private set; }
        public bool IsRunning { get; private set; }

        /// <summary>Kalan saniye; süresizse -1.</summary>
        public float Remaining => IsInfinite ? -1f : Math.Max(0f, Limit - Elapsed);

        /// <summary>Ekranda gösterilecek tam saniye (yukarı yuvarlanır: 0.2 sn kala "1" görünür).</summary>
        public int DisplaySeconds => IsInfinite ? -1 : (int)Math.Ceiling(Remaining);

        public event Action<int> SecondChanged;
        public event Action Expired;

        public LevelTimer(float limitSeconds)
        {
            Limit = Math.Max(0f, limitSeconds);
            _lastShownSecond = DisplaySeconds;
        }

        public void Start() => IsRunning = !IsExpired;
        public void Stop() => IsRunning = false;

        public void Tick(float deltaTime)
        {
            if (!IsRunning || IsExpired || deltaTime <= 0f) return;
            Elapsed += deltaTime;
            if (IsInfinite) return;

            int shown = DisplaySeconds;
            if (shown != _lastShownSecond)
            {
                _lastShownSecond = shown;
                SecondChanged?.Invoke(shown);
            }

            if (Remaining > 0f) return;
            IsExpired = true;
            IsRunning = false;
            Expired?.Invoke();
        }
    }
}
