namespace PatiPatlatma.Editor.AssetGeneration.SpriteDefinitions
{
    /// <summary>
    /// Bomba sprite'larının ortak tabanı: 2 karelik "nabız" animasyonu, kategori ve kontur kuralı.
    /// Alt sınıflar yalnızca gövdeyi ve karelere göre değişen detayı çizer (Template Method).
    /// </summary>
    public abstract class BombSpriteDefinition : SpriteDefinition
    {
        public override string Category => "Bombs";
        public override int FrameCount => 2;

        public sealed override void DrawFrame(PixelArtCanvas canvas, int frameIndex)
        {
            var p = CatPalette.Default;
            DrawBody(canvas, p);
            canvas.Outline(p['k']);
            DrawFrameDetail(canvas, p, frameIndex); // konturun üstüne (kıvılcım vb.)
        }

        protected abstract void DrawBody(PixelArtCanvas canvas, CatPalette p);
        protected abstract void DrawFrameDetail(PixelArtCanvas canvas, CatPalette p, int frameIndex);
    }

    /// <summary>Standart bomba: kırmızı yün yumağı, ucundan çıkan iplik fitil gibi yanar.</summary>
    public sealed class YarnBombSpriteDef : BombSpriteDefinition
    {
        public override string AssetName => "YarnBomb";

        protected override void DrawBody(PixelArtCanvas c, CatPalette p)
        {
            c.FillCircle(7.5f, 9f, 5.6f, p['r']);
            // Sarılmış iplik çizgileri: iki yönde çapraz desen.
            for (int y = 0; y < c.Height; y++)
            for (int x = 0; x < c.Width; x++)
            {
                if ((x + y) % 4 == 0 && x < 8) c.SetPixelIfOpaque(x, y, p['R']);
                if ((x - y + 32) % 4 == 0 && x >= 8) c.SetPixelIfOpaque(x, y, p['R']);
            }

            c.SetPixelIfOpaque(5, 6, p['p']);
            c.SetPixelIfOpaque(6, 5, p['p']);
            c.SetPixelIfOpaque(5, 7, p['p']);
            // Serbest iplik ucu
            c.DrawLine(11, 5, 13, 2, p['r']);
        }

        protected override void DrawFrameDetail(PixelArtCanvas c, CatPalette p, int frame)
        {
            c.SetPixel(14, 1, p['y']);
            if (frame == 1)
            {
                c.SetPixel(14, 0, p['w']);
                c.SetPixel(15, 1, p['y']);
                c.SetPixel(13, 0, p['o']);
            }
        }
    }

    /// <summary>Buz bombası: donmuş balık, üstünde buz parıltıları.</summary>
    public sealed class IceFishSpriteDef : BombSpriteDefinition
    {
        public override string AssetName => "IceFish";

        protected override void DrawBody(PixelArtCanvas c, CatPalette p)
        {
            c.FillEllipse(8.5f, 9f, 5.5f, 3.6f, p['b']);
            // Kuyruk (sol)
            for (int i = 0; i < 4; i++) c.DrawLine(3 - i, 9 - i, 3 - i, 9 + i, p['b']);
            // Karın ve sırt tonu
            for (int x = 4; x < 14; x++)
            {
                c.SetPixelIfOpaque(x, 11, p['w']);
                c.SetPixelIfOpaque(x, 6, p['B']);
            }

            c.SetPixel(11, 8, p['k']); // göz
            c.SetPixelIfOpaque(7, 8, p['B']);
            c.SetPixelIfOpaque(7, 9, p['B']); // solungaç
        }

        protected override void DrawFrameDetail(PixelArtCanvas c, CatPalette p, int frame)
        {
            if (frame == 0)
            {
                c.SetPixel(12, 4, p['w']);
                c.SetPixel(4, 13, p['w']);
            }
            else
            {
                c.SetPixel(13, 3, p['w']);
                c.SetPixel(12, 3, p['b']);
                c.SetPixel(13, 4, p['b']);
                c.SetPixel(6, 13, p['w']);
            }
        }
    }

    /// <summary>Delici bomba: çapraz duran lazer işaretçi, ucunda kırmızı nokta.</summary>
    public sealed class LaserPointerSpriteDef : BombSpriteDefinition
    {
        public override string AssetName => "LaserPointer";

        protected override void DrawBody(PixelArtCanvas c, CatPalette p)
        {
            for (int t = -1; t <= 1; t++) c.DrawLine(3 + t, 12, 10 + t, 5, p['s']);
            c.DrawLine(3, 12, 10, 5, p['S']);
            c.SetPixel(11, 4, p['R']); // uç
            c.SetPixel(10, 4, p['S']);
            c.SetPixel(11, 5, p['S']);
            c.SetPixel(6, 9, p['r']); // düğme
        }

        protected override void DrawFrameDetail(PixelArtCanvas c, CatPalette p, int frame)
        {
            c.SetPixel(14, 1, p['r']);
            if (frame == 1)
            {
                c.SetPixel(13, 1, p['r']);
                c.SetPixel(15, 1, p['r']);
                c.SetPixel(14, 0, p['r']);
                c.SetPixel(14, 2, p['r']);
                c.SetPixel(14, 1, p['w']);
            }
        }
    }

    /// <summary>Mayın: peynirli fare kapanı. Kare 1'de kurulu olduğunu gösteren kırmızı ışık.</summary>
    public sealed class MouseTrapSpriteDef : BombSpriteDefinition
    {
        public override string AssetName => "MouseTrap";

        protected override void DrawBody(PixelArtCanvas c, CatPalette p)
        {
            c.FillRect(2, 5, 12, 8, p['n']);
            c.DrawRect(3, 6, 10, 6, p['s']); // metal çerçeve
            c.DrawLine(3, 8, 12, 8, p['S']); // yay çubuğu
            // Peynir
            c.FillRect(9, 9, 3, 2, p['y']);
            c.SetPixel(10, 9, p['n']);
            for (int x = 2; x < 14; x++) c.SetPixel(x, 12, p['N']);
        }

        protected override void DrawFrameDetail(PixelArtCanvas c, CatPalette p, int frame)
        {
            if (frame == 1) c.SetPixel(4, 10, p['r']);
        }
    }
}
