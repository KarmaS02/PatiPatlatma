using PatiPatlatma.Arena;
using PatiPatlatma.Core.Services;
using PatiPatlatma.GameFlow;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PatiPatlatma.Core
{
    /// <summary>
    /// Boot sahnesinin giriş noktası: servis kaydını temizler ve ana akışa geçer. Ana akış Pati Arena
    /// (Arena sahnesi: kedi evi menüsü → oda/kedi seçimi → maç, LAN). Önceki fazların bölümlü kampanyası
    /// arena menüsündeki "Hikaye modu" ile açılır; Arena sahnesi derlemede yoksa doğrudan ona düşülür.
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

        private void Start()
        {
            if (StoryBridge.ArenaAvailable)
            {
                SceneManager.LoadScene(StoryBridge.ArenaScene);
                return;
            }

            GameManager.Ensure().QuitToMenu(); // Boot → MainMenu durumu ve sahnesi
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => HasBooted = false;
    }
}
