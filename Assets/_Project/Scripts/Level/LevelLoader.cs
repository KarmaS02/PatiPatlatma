using PatiPatlatma.Core.Services;
using PatiPatlatma.Data;
using UnityEngine;

namespace PatiPatlatma.Level
{
    /// <summary>
    /// Bölüm sahnesinin tek kalıcı bileşeni: Awake'te <see cref="LevelData"/>'dan bütün sahneyi kurar ve kamerayı ortalar.
    /// GameManager hangi bölümün yükleneceğini <see cref="Pending"/> ile bildirir; boşsa sahnedeki varsayılan kullanılır.
    /// Kurulumdan sonra bölümü GameManager'a teslim eder (sahne doğrudan açıldıysa yönetici o an oluşturulur).
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public sealed class LevelLoader : MonoBehaviour
    {
        [SerializeField] private LevelData level;

        /// <summary>Bir sonraki yüklemede kullanılacak bölüm; okunduktan sonra temizlenir.</summary>
        public static LevelData Pending { get; set; }

        public LevelData Level => level;
        public LevelBuilder Builder { get; private set; }

        public void SetLevel(LevelData data) => level = data;

        private void Awake()
        {
            if (Pending != null)
            {
                level = Pending;
                Pending = null;
            }

            if (level == null)
            {
                Debug.LogError("LevelLoader: LevelData atanmamış.", this);
                return;
            }

            Builder = new LevelBuilder(level, transform);
            Builder.Build();
            CenterCamera();
            ServiceLocator.Register(this);
            GameFlow.GameManager.Ensure().OnLevelLoaded(this);
        }

        private void OnDestroy() => ServiceLocator.Unregister(this);

        private void CenterCamera()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var center = Builder.Grid.GridCenterWorld;
            cam.transform.position = new Vector3(center.x, center.y, cam.transform.position.z);
        }
    }
}
