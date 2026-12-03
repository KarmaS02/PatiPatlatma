using PatiPatlatma.Arena;
using PatiPatlatma.Core.Services;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PatiPatlatma.Core
{
    /// <summary>
    /// Boot sahnesinin giriş noktası: servis kaydını temizler ve Pati Arena'yı açar
    /// (Arena sahnesi: kedi evi menüsü → oda/kedi seçimi → maç, LAN).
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
        }

        private void Start() => SceneManager.LoadScene(ArenaApp.SceneName);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => HasBooted = false;
    }
}
