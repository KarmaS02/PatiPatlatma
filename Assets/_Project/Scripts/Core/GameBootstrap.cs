using PatiPatlatma.Core.Services;
using UnityEngine;

namespace PatiPatlatma.Core
{
    /// <summary>
    /// Boot sahnesinin giriş noktası. Servis kaydını temiz bir durumdan başlatır.
    /// Faz 5'te GameStateMachine'i başlatıp MainMenu'ye geçecek.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        public static bool HasBooted { get; private set; }

        private void Awake()
        {
            ServiceLocator.Reset();
            Application.targetFrameRate = 60;
            HasBooted = true;
            Debug.Log("[Pati Patlatma] Boot tamamlandı.");
        }

        private void OnDestroy() => HasBooted = false;
    }
}
