using System;
using PatiPatlatma.Core;
using PatiPatlatma.Core.Events;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PatiPatlatma.UI
{
    /// <summary>
    /// Bütün ekranların tabanı (Template Method). Ekran yalnızca olay kanallarını dinler ve
    /// <see cref="IGameCommands"/> üzerinden komut verir; hiçbir oyun sınıfını sorgulamaz.
    /// Görünürlük GameObject açıp kapatarak sağlanır (gizli ekranın kanvası yeniden çizilmez).
    /// </summary>
    public abstract class UIScreen : MonoBehaviour
    {
        [Tooltip("Ekran açılınca klavye/gamepad odağının gideceği öğe.")]
        [SerializeField] private UnityEngine.UI.Selectable firstSelected;

        protected GameEventChannels Channels { get; private set; }
        protected IGameCommands Commands { get; private set; }

        public bool IsVisible => gameObject.activeSelf;

        public void Initialize(GameEventChannels channels, IGameCommands commands)
        {
            Channels = channels;
            Commands = commands;
            OnInitialize();
        }

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf == visible) return;
            gameObject.SetActive(visible);
            if (visible) OnShown();
        }

        /// <summary>Kanal aboneliği ve buton bağlama kancası; bir kez çağrılır.</summary>
        protected virtual void OnInitialize() { }

        /// <summary>Abonelikleri bırakma kancası.</summary>
        protected virtual void OnTeardown() { }

        protected virtual void OnShown()
        {
            var eventSystem = EventSystem.current;
            if (eventSystem != null && firstSelected != null) eventSystem.SetSelectedGameObject(firstSelected.gameObject);
        }

        /// <summary>
        /// Kanal aboneliklerini bırakır (birden çok çağrı güvenli). Hiç etkinleşmemiş nesnede Unity OnDestroy'u
        /// çağırmaz; bu yüzden her zaman açık olan <see cref="ScreenRouter"/> da çağırır — kanal asset'leri
        /// sahneden uzun yaşar, yok edilmiş ekrana olay gitmemeli.
        /// </summary>
        public void Teardown()
        {
            if (Channels == null) return;
            OnTeardown();
            Channels = null;
        }

        private void OnDestroy() => Teardown();

        /// <summary>Butonu eyleme bağlar; tıklamada önce UI sesi kanala yayınlanır.</summary>
        protected void Bind(UnityEngine.UI.Button button, Action action)
        {
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                Channels?.OnSound?.Raise(Audio.SoundId.UIClick);
                action();
            });
        }
    }
}
