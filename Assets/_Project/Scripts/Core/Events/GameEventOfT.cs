using System;
using UnityEngine;

namespace PatiPatlatma.Core.Events
{
    /// <summary>
    /// Değer taşıyan olay kanalı. Son değeri hatırlar: sonradan açılan bir ekran (ör. sahne yüklendikten sonra
    /// görünen HUD) abone olur olmaz güncel değeri alır, oyun sınıflarını sorgulamak zorunda kalmaz.
    /// </summary>
    public abstract class GameEvent<T> : ScriptableObject
    {
        [NonSerialized] private Action<T> _listeners;
        [NonSerialized] private bool _hasValue;
        [NonSerialized] private T _lastValue;

        public bool HasValue => _hasValue;
        public T LastValue => _lastValue;

        public void Raise(T value)
        {
            _lastValue = value;
            _hasValue = true;
            _listeners?.Invoke(value);
        }

        /// <param name="replay">true ise (varsayılan) kanalın son değeri dinleyiciye hemen iletilir.</param>
        public void Subscribe(Action<T> listener, bool replay = true)
        {
            _listeners += listener;
            if (replay && _hasValue) listener(_lastValue);
        }

        public void Unsubscribe(Action<T> listener) => _listeners -= listener;

        /// <summary>Yeni oyunda eski oturumun değeri tekrar oynatılmasın.</summary>
        public void ClearValue()
        {
            _hasValue = false;
            _lastValue = default;
        }

        protected virtual void OnDisable()
        {
            _listeners = null;
            ClearValue();
        }
    }
}
