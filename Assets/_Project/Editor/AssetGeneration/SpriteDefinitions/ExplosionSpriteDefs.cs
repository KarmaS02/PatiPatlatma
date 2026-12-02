using UnityEngine;

namespace PatiPatlatma.Editor.AssetGeneration.SpriteDefinitions
{
    /// <summary>
    /// Patlama şeritleri: Center_0..2, Arm_0..2, End_0..2 (kol ve uç sağa bakar; oyunda döndürülür).
    /// Kalınlık ve renk katmanları alt sınıfta; çizim algoritması ortaktır.
    /// Kare 0 tam güç, kare 1-2 sönme. Uçta yumuşak pati yastığı biçiminde yuvarlak bitiş.
    /// </summary>
    public abstract class ExplosionSpriteDefinition : SpriteDefinition
    {
        private const int FramesPerSegment = 3;
        private static readonly string[] Segments = { "Center", "Arm", "End" };

        public override string Category => "FX";
        public override int FrameCount => Segments.Length * FramesPerSegment;

        /// <summary>Dıştan içe renk katmanları (palet anahtarları).</summary>
        protected abstract string LayerColors { get; }

        /// <summary>Tam güçteki yarı kalınlıklar (dıştan içe), piksel.</summary>
        protected abstract float[] HalfThickness { get; }

        protected override string GetFrameLabel(int frameIndex) =>
            $"{Segments[frameIndex / FramesPerSegment]}_{frameIndex % FramesPerSegment}";

        public override void DrawFrame(PixelArtCanvas canvas, int frameIndex)
        {
            int segment = frameIndex / FramesPerSegment;
            int frame = frameIndex % FramesPerSegment;
            float shrink = frame switch { 0 => 1f, 1 => 0.75f, _ => 0.45f };
            var palette = CatPalette.Default;

            for (int layer = 0; layer < LayerColors.Length; layer++)
            {
                float half = HalfThickness[layer] * shrink;
                if (half < 0.5f) continue;
                var color = palette[LayerColors[layer]];

                switch (segment)
                {
                    case 0: DrawCenter(canvas, half, color); break;
                    case 1: DrawBand(canvas, 0, canvas.Width, half, color); break;
                    default: DrawEnd(canvas, half, color); break;
                }
            }
        }

        private static void DrawBand(PixelArtCanvas c, int fromX, int toX, float half, Color32 color)
        {
            const float mid = 8f;
            for (int y = 0; y < c.Height; y++)
            {
                if (Mathf.Abs(y + 0.5f - mid) > half) continue;
                for (int x = fromX; x < toX; x++) c.SetPixel(x, y, color);
            }
        }

        private static void DrawCenter(PixelArtCanvas c, float half, Color32 color)
        {
            DrawBand(c, 0, c.Width, half, color);
            for (int x = 0; x < c.Width; x++)
            {
                if (Mathf.Abs(x + 0.5f - 8f) > half) continue;
                for (int y = 0; y < c.Height; y++) c.SetPixel(x, y, color);
            }

            c.FillCircle(8f, 8f, half + 1.5f, color);
        }

        private static void DrawEnd(PixelArtCanvas c, float half, Color32 color)
        {
            float capCenter = 15f - half - 1f;
            DrawBand(c, 0, Mathf.CeilToInt(capCenter), half, color);
            c.FillCircle(capCenter, 8f, half, color);
        }
    }

    public sealed class FireExplosionSpriteDef : ExplosionSpriteDefinition
    {
        public override string AssetName => "ExplosionFire";
        protected override string LayerColors => "Rroyw";
        protected override float[] HalfThickness => new[] { 6.5f, 5.5f, 4.2f, 2.8f, 1.2f };
    }

    public sealed class IceExplosionSpriteDef : ExplosionSpriteDefinition
    {
        public override string AssetName => "ExplosionIce";
        protected override string LayerColors => "Bbbw";
        protected override float[] HalfThickness => new[] { 6.5f, 5.4f, 4.4f, 2.2f };
    }

    public sealed class LaserExplosionSpriteDef : ExplosionSpriteDefinition
    {
        public override string AssetName => "ExplosionLaser";
        protected override string LayerColors => "Rrpw";
        protected override float[] HalfThickness => new[] { 4f, 3f, 2f, 1f };
    }
}
