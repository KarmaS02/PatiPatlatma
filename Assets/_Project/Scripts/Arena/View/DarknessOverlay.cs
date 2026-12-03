using System.Collections.Generic;
using UnityEngine;

namespace PatiPatlatma.Arena.View
{
    /// <summary>
    /// Karanlık katman (referans: dark canvas + destination-out radyal gradyan). Karo başına 4 texel'lik düşük
    /// çözünürlüklü doku her karede işlemcide hesaplanır, çift doğrusal süzgeçle yumuşak görünür.
    /// </summary>
    public sealed class DarknessOverlay : MonoBehaviour
    {
        private const int K = 4;
        private const int Tw = ArenaConst.W * K, Th = ArenaConst.H * K;
        private static readonly Color32 Night = new(10, 6, 18, 240);

        private Texture2D _tex;
        private Color32[] _px;
        private SpriteRenderer _sr;

        public void Init(int order)
        {
            _tex = new Texture2D(Tw, Th, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            _px = new Color32[Tw * Th];
            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = Sprite.Create(_tex, new Rect(0, 0, Tw, Th), new Vector2(0, 1), K);
            _sr.sortingOrder = order;
            _sr.enabled = false;
        }

        public void Hide() => _sr.enabled = false;

        /// <param name="lights">x, y (karo, y aşağı), yarıçap (karo).</param>
        public void Draw(List<Vector3> lights)
        {
            for (int ty = 0; ty < Th; ty++)
            for (int tx = 0; tx < Tw; tx++)
            {
                float x = (tx + .5f) / K, y = (ty + .5f) / K, keep = 1;
                foreach (var l in lights)
                {
                    float dx = x - l.x, dy = y - l.y, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d >= l.z) continue;
                    float inner = l.z * .35f;
                    float g = d <= inner ? 1 : 1 - (d - inner) / (l.z - inner);
                    keep *= 1 - g;
                }
                var c = Night;
                c.a = (byte)(Night.a * keep);
                _px[(Th - 1 - ty) * Tw + tx] = c;
            }
            _tex.SetPixels32(_px);
            _tex.Apply(false);
            _sr.enabled = true;
        }
    }
}
