using PatiPatlatma.Core.Services;
using PatiPatlatma.GameFlow;
using UnityEngine;

namespace PatiPatlatma.Core
{
    /// <summary>
    /// Boot sahnesinin giriş noktası: servis kaydını temizler, kalıcı <see cref="GameManager"/>'ı (UI ile birlikte)
    /// oluşturur ve ana menüye geçer. Oyunun tek "başlangıç" sorumluluğu buradadır.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        /// <summary>Bu oturumda Boot sahnesi en az bir kez çalıştı mı.</summary>
        public static bool HasBooted { get; private set; }

        private void Awake()
        {
            ServiceLocator.Reset();
            Application.targetFrameRate = 60;
            HasBooted = true;
            GameManager.Ensure();
        }

        private void Start() => GameManager.Instance.QuitToMenu(); // Boot → MainMenu durumu ve sahnesi

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => HasBooted = false;
    }
}
