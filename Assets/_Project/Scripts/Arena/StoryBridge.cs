using PatiPatlatma.GameFlow;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PatiPatlatma.Arena
{
    /// <summary>
    /// Pati Arena ile önceki fazların hikâye modu (bölümlü kampanya) arasındaki geçiş. Hikâye modu kalıcı
    /// <see cref="GameManager"/> ile çalışır; arenaya dönerken yönetici yok edilir ki iki arayüz çakışmasın.
    /// </summary>
    public static class StoryBridge
    {
        public const string ArenaScene = "Arena";

        public static bool ArenaAvailable => Application.CanStreamedLevelBeLoaded(ArenaScene);

        public static void OpenStory()
        {
            GameManager.ReturnToArena = BackToArena;
            GameManager.Ensure().QuitToMenu();
        }

        public static void BackToArena()
        {
            GameManager.ReturnToArena = null;
            Time.timeScale = 1f;
            if (GameManager.Instance != null) Object.Destroy(GameManager.Instance.gameObject);
            SceneManager.LoadScene(ArenaScene);
        }
    }
}
