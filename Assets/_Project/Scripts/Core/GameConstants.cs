using UnityEngine;

namespace PatiPatlatma.Core
{
    /// <summary>Projeyi baştan sona bağlayan, değişmemesi gereken görsel sabitler.</summary>
    public static class GameConstants
    {
        /// <summary>Her karo 16x16 piksel = 1 dünya birimi.</summary>
        public const int PixelsPerUnit = 16;

        /// <summary>Pixel Perfect Camera referans çözünürlüğü (1080p'de tam 4x ölçek).</summary>
        public static readonly Vector2Int ReferenceResolution = new(480, 270);

        public const string BootSceneName = "Boot";
    }
}
