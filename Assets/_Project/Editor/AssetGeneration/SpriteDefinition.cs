using UnityEngine;

namespace PatiPatlatma.Editor.AssetGeneration
{
    /// <summary>
    /// Üretilecek her sprite (veya animasyon şeridi) için soyut tanım.
    /// Üretim hattı yalnızca bu soyutlamayı bilir; yeni asset = yeni alt sınıf (OCP).
    /// </summary>
    public abstract class SpriteDefinition
    {
        /// <summary>Dosya adı (uzantısız), ör. "Cat".</summary>
        public abstract string AssetName { get; }

        /// <summary>Sprites/ altındaki klasör, ör. "Characters".</summary>
        public abstract string Category { get; }

        public abstract int FrameCount { get; }

        public virtual int FrameWidth => 16;
        public virtual int FrameHeight => 16;

        /// <summary>Normalize pivot (0..1). Varsayılan merkez — 16 çift sayı olduğu için yarım piksel kayması olmaz.</summary>
        public virtual Vector2 Pivot => new(0.5f, 0.5f);

        /// <summary>9-dilim kenarlığı (sol, alt, sağ, üst piksel). UI panelleri ve butonlar için; oyun sprite'ları sıfır.</summary>
        public virtual Vector4 Border => Vector4.zero;

        /// <summary>Sprite alt-asset adı; animasyon kodu bu isimlerle kareleri bulur.</summary>
        public virtual string GetFrameName(int frameIndex) =>
            FrameCount == 1 ? AssetName : $"{AssetName}_{GetFrameLabel(frameIndex)}";

        /// <summary>Kare etiketi (ör. "Idle", "Walk1"). Varsayılan: indeks.</summary>
        protected virtual string GetFrameLabel(int frameIndex) => frameIndex.ToString();

        /// <summary>Template Method kancası: tek bir kareyi boş tuvale çizer.</summary>
        public abstract void DrawFrame(PixelArtCanvas canvas, int frameIndex);
    }
}
