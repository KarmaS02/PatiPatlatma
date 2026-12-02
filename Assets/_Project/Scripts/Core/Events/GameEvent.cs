using System;
using UnityEngine;

namespace PatiPatlatma.Core.Events
{
    /// <summary>
    /// Yüksüz ScriptableObject olay kanalı (Observer). Yayıncı ile dinleyici birbirini tanımaz; ikisi de yalnızca
    /// kanal asset'ini bilir. Dinleyici listesi çalışma anı durumudur ve serileştirilmez — asset verisi değişmez.
    /// </summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Events/Game Event", fileName = "GameEvent")]
    public sealed class GameEvent : ScriptableObject
    {
        [NonSerialized] private Action _listeners;

        public void Raise() => _listeners?.Invoke();
        public void Subscribe(Action listener) => _listeners += listener;
        public void Unsubscribe(Action listener) => _listeners -= listener;

        private void OnDisable() => _listeners = null;
    }
}
