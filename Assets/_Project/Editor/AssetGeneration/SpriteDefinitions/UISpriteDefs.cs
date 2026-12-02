using UnityEngine;

namespace PatiPatlatma.Editor.AssetGeneration.SpriteDefinitions
{
    /// <summary>
    /// 9-dilim UI çerçevelerinin ortak çizimi: köşeleri yuvarlatılmış kontur, dolgu, üstte açık parıltı, altta koyu gölge.
    /// Alt sınıflar yalnızca renkleri seçer (Template Method). Kenarlık 5 piksel: köşeler hiç esnemez.
    /// </summary>
    public abstract class UIFrameSpriteDef : SpriteDefinition
    {
        public override string Category => "UI";
        public override int FrameCount => 1;
        public override Vector4 Border => new(5, 5, 5, 5);

        protected abstract Color32 Fill { get; }
        protected abstract Color32 Light { get; }
        protected abstract Color32 Shade { get; }
        protected virtual Color32 Edge => CatPalette.Default['k'];

        public override void DrawFrame(PixelArtCanvas c, int frame)
        {
            int w = c.Width, h = c.Height;
            c.FillRect(1, 1, w - 2, h - 2, Fill);
            c.DrawLine(2, 1, w - 3, 1, Light);          // üst parıltı
            c.DrawLine(1, 2, 1, h - 4, Light);
            c.FillRect(2, h - 3, w - 4, 2, Shade);      // alt gölge (kalınlık hissi)
            c.DrawLine(w - 2, 2, w - 2, h - 3, Shade);

            c.DrawLine(1, 0, w - 2, 0, Edge);           // kontur, köşe pikselleri boş
            c.DrawLine(1, h - 1, w - 2, h - 1, Edge);
            c.DrawLine(0, 1, 0, h - 2, Edge);
            c.DrawLine(w - 1, 1, w - 1, h - 2, Edge);
        }
    }

    /// <summary>Krem kâğıt panel (menü, duraklatma, sonuç).</summary>
    public sealed class UIPanelSpriteDef : UIFrameSpriteDef
    {
        public override string AssetName => "UIPanel";
        protected override Color32 Fill => CatPalette.Default['c'];
        protected override Color32 Light => CatPalette.Default['w'];
        protected override Color32 Shade => CatPalette.Default['L'];
    }

    /// <summary>Turuncu buton; hover/basılı renkleri Button'ın renk tonlamasıyla verilir.</summary>
    public sealed class UIButtonSpriteDef : UIFrameSpriteDef
    {
        public override string AssetName => "UIButton";
        protected override Color32 Fill => CatPalette.Default['o'];
        protected override Color32 Light => CatPalette.Hex(0xF9, 0xC0, 0x7A);
        protected override Color32 Shade => CatPalette.Default['O'];
    }

    /// <summary>HUD şeridi: koyu mor zemin.</summary>
    public sealed class UIBarSpriteDef : UIFrameSpriteDef
    {
        public override string AssetName => "UIBar";
        protected override Color32 Fill => CatPalette.Hex(0x3A, 0x2E, 0x3F);
        protected override Color32 Light => CatPalette.Hex(0x5A, 0x48, 0x60);
        protected override Color32 Shade => CatPalette.Hex(0x26, 0x1D, 0x2A);
    }

    /// <summary>HUD ikonları: can (kedi başı), süre (saat), düşman (köpek pençesi yerine robot göz), menzil (alev), skor (yıldız).</summary>
    public sealed class UIIconsSpriteDef : SpriteDefinition
    {
        private static readonly string[] Labels = { "Life", "Clock", "Enemy", "Range", "Star" };

        public override string AssetName => "UIIcons";
        public override string Category => "UI";
        public override int FrameCount => Labels.Length;

        protected override string GetFrameLabel(int frameIndex) => Labels[frameIndex];

        public override void DrawFrame(PixelArtCanvas c, int frame)
        {
            var p = CatPalette.Default;
            switch (frame)
            {
                case 0: // kedi başı
                    c.FillCircle(7.5f, 9f, 5.2f, p['o']);
                    FillTriangle(c, 3, 2, 3, 6, 7, 5, p['o']);   // kulaklar
                    FillTriangle(c, 12, 2, 12, 6, 8, 5, p['o']);
                    c.Outline(p['k']);
                    c.SetPixel(5, 8, p['k']);
                    c.SetPixel(10, 8, p['k']);
                    c.SetPixel(7, 10, p['p']);
                    c.SetPixel(8, 10, p['p']);
                    c.SetPixel(4, 3, p['p']);
                    c.SetPixel(11, 3, p['p']);
                    break;
                case 1: // saat
                    c.FillCircle(7.5f, 8.5f, 6f, p['c']);
                    c.FillRect(6, 1, 4, 2, p['S']);
                    c.Outline(p['k']);
                    c.DrawLine(7, 4, 7, 8, p['k']);
                    c.DrawLine(8, 8, 10, 10, p['r']);
                    break;
                case 2: // rakip: köpek başı
                    c.FillCircle(7.5f, 8f, 5.2f, p['n']);
                    c.FillEllipse(2.5f, 8f, 1.5f, 3.2f, p['N']);
                    c.FillEllipse(12.5f, 8f, 1.5f, 3.2f, p['N']);
                    c.FillEllipse(7.5f, 10.5f, 2.6f, 1.8f, p['c']);
                    c.Outline(p['k']);
                    c.SetPixel(5, 7, p['k']);
                    c.SetPixel(10, 7, p['k']);
                    c.SetPixel(7, 9, p['k']);
                    c.SetPixel(8, 9, p['k']);
                    break;
                case 3: // alev
                    c.FillEllipse(7.5f, 10f, 5f, 4.5f, p['r']);
                    FillTriangle(c, 3, 9, 12, 9, 7, 1, p['r']);
                    c.FillEllipse(7.5f, 11f, 3f, 3f, p['y']);
                    c.FillEllipse(7.5f, 12f, 1.4f, 1.6f, p['w']);
                    c.Outline(p['k']);
                    break;
                default: // yıldız
                    FillTriangle(c, 7, 1, 3, 13, 12, 13, p['y']);
                    FillTriangle(c, 1, 6, 14, 6, 7, 11, p['y']);
                    FillTriangle(c, 8, 1, 3, 13, 12, 13, p['y']);
                    FillTriangle(c, 1, 6, 14, 6, 8, 11, p['y']);
                    c.Outline(p['k']);
                    c.SetPixel(6, 6, p['w']);
                    break;
            }
        }

        /// <summary>Kenar fonksiyonlu basit üçgen dolgusu (yalnız bu ikonlar kullanır).</summary>
        private static void FillTriangle(PixelArtCanvas c, int x0, int y0, int x1, int y1, int x2, int y2, Color32 color)
        {
            int minX = Mathf.Min(x0, Mathf.Min(x1, x2)), maxX = Mathf.Max(x0, Mathf.Max(x1, x2));
            int minY = Mathf.Min(y0, Mathf.Min(y1, y2)), maxY = Mathf.Max(y0, Mathf.Max(y1, y2));
            for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                float d0 = Edge(x0, y0, x1, y1, x, y), d1 = Edge(x1, y1, x2, y2, x, y), d2 = Edge(x2, y2, x0, y0, x, y);
                bool neg = d0 < 0 || d1 < 0 || d2 < 0, pos = d0 > 0 || d1 > 0 || d2 > 0;
                if (!(neg && pos)) c.SetPixel(x, y, color);
            }
        }

        private static float Edge(int ax, int ay, int bx, int by, int px, int py) =>
            (bx - ax) * (py - ay) - (by - ay) * (px - ax);
    }
}
