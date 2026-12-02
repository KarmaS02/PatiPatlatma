namespace PatiPatlatma.Editor.AssetGeneration.SpriteDefinitions
{
    /// <summary>Karton kutu: sağlam ve yırtılmış iki kare.</summary>
    public sealed class CardboardBoxSpriteDef : SpriteDefinition
    {
        public override string AssetName => "CardboardBox";
        public override string Category => "MapObjects";
        public override int FrameCount => 2;

        protected override string GetFrameLabel(int frameIndex) => frameIndex == 0 ? "Intact" : "Broken";

        public override void DrawFrame(PixelArtCanvas c, int frame)
        {
            var p = CatPalette.Default;
            if (frame == 0) DrawIntact(c, p);
            else DrawBroken(c, p);
            c.Outline(p['k']);
        }

        private static void DrawIntact(PixelArtCanvas c, CatPalette p)
        {
            c.FillRect(1, 3, 14, 12, p['L']);
            c.FillRect(1, 3, 14, 3, p['l']);          // üst kapaklar (açık ton)
            c.DrawLine(1, 6, 14, 6, p['n']);          // kapak kıvrımı
            c.FillRect(7, 3, 2, 12, p['c']);          // koli bandı
            c.DrawLine(7, 6, 8, 6, p['L']);
            c.DrawLine(14, 7, 14, 14, p['n']);        // sağ gölge
            c.DrawLine(2, 14, 14, 14, p['n']);        // alt gölge
            c.SetPixel(3, 9, p['n']);                 // "bu taraf yukarı" oku
            c.SetPixel(4, 8, p['n']);
            c.SetPixel(5, 9, p['n']);
            c.DrawLine(4, 9, 4, 11, p['n']);
        }

        private static void DrawBroken(PixelArtCanvas c, CatPalette p)
        {
            // Alt yarısı kalmış, üstü yırtık kutu + savrulan parçalar
            c.FillRect(2, 9, 12, 6, p['L']);
            for (int x = 2; x < 14; x++)
                if (x % 3 == 0) c.SetPixel(x, 8, p['L']);
            c.DrawLine(2, 14, 13, 14, p['n']);
            c.FillRect(7, 9, 2, 6, p['c']);
            c.FillRect(1, 3, 3, 2, p['l']);
            c.FillRect(12, 2, 2, 3, p['L']);
            c.SetPixel(6, 4, p['n']);
            c.SetPixel(9, 5, p['l']);
        }
    }

    /// <summary>Süt kutusu (patlayan varil): üçgen kapaklı karton, mavi şerit.</summary>
    public sealed class MilkCartonSpriteDef : SpriteDefinition
    {
        public override string AssetName => "MilkCarton";
        public override string Category => "MapObjects";
        public override int FrameCount => 1;

        public override void DrawFrame(PixelArtCanvas c, int frame)
        {
            var p = CatPalette.Default;
            c.FillRect(4, 5, 8, 10, p['w']);
            for (int i = 0; i < 3; i++) c.DrawLine(4 + i, 4 - i, 11 - i, 4 - i, p['w']); // çatı
            c.FillRect(7, 0, 2, 2, p['b']);                                             // kapak
            c.DrawLine(5, 4, 10, 4, p['c']);
            c.FillRect(4, 8, 8, 4, p['b']);                                             // etiket şeridi
            c.DrawLine(4, 11, 11, 11, p['B']);
            c.SetPixel(6, 9, p['w']);                                                    // inek lekesi / damla
            c.SetPixel(9, 10, p['w']);
            c.SetPixel(8, 9, p['w']);
            c.DrawLine(11, 5, 11, 14, p['c']);                                          // sağ gölge
            c.SetPixel(5, 13, p['r']);                                                   // "dikkat" noktası
            c.SetPixel(6, 13, p['r']);
            c.Outline(p['k']);
        }
    }

    /// <summary>Koltuk: kırılmaz mobilya.</summary>
    public sealed class ArmchairSpriteDef : SpriteDefinition
    {
        public override string AssetName => "Armchair";
        public override string Category => "MapObjects";
        public override int FrameCount => 1;

        public override void DrawFrame(PixelArtCanvas c, int frame)
        {
            var p = CatPalette.Default;
            c.FillRect(3, 1, 10, 8, p['R']);          // sırt
            c.FillRect(4, 2, 8, 6, p['r']);
            c.FillRect(1, 6, 3, 8, p['R']);           // sol kol
            c.FillRect(12, 6, 3, 8, p['R']);          // sağ kol
            c.FillRect(4, 8, 8, 5, p['r']);           // oturak
            c.DrawLine(4, 8, 11, 8, p['p']);
            c.FillRect(2, 14, 2, 2, p['N']);          // ayaklar
            c.FillRect(12, 14, 2, 2, p['N']);
            c.DrawLine(4, 13, 11, 13, p['R']);
            c.SetPixel(7, 4, p['R']);                 // kapitone düğmeler
            c.SetPixel(9, 4, p['R']);
            c.Outline(p['k']);
        }
    }

    /// <summary>Kedi kapısı (portal): her çift kendi rengini alır.</summary>
    public sealed class CatDoorSpriteDef : SpriteDefinition
    {
        private static readonly (string Label, char Frame, char Flap)[] Colors =
        {
            ("Orange", 'O', 'o'), ("Blue", 'B', 'b'), ("Green", 'N', 'g'), ("Purple", 'k', 'm'),
        };

        public override string AssetName => "CatDoor";
        public override string Category => "MapObjects";
        public override int FrameCount => Colors.Length;

        protected override string GetFrameLabel(int frameIndex) => Colors[frameIndex].Label;

        public override void DrawFrame(PixelArtCanvas c, int frame)
        {
            var p = CatPalette.Default;
            var (_, frameColor, flapColor) = Colors[frame];

            // Yere yatık, yuvarlak üstlü kapı çerçevesi
            c.FillEllipse(7.5f, 6f, 6.5f, 5f, p[frameColor]);
            c.FillRect(1, 6, 14, 9, p[frameColor]);
            c.FillEllipse(7.5f, 6.5f, 4.6f, 3.6f, p[flapColor]);
            c.FillRect(3, 6, 10, 7, p[flapColor]);
            c.DrawLine(3, 12, 12, 12, p['k']);        // kapak alt aralığı

            // Pati izi
            c.FillRect(6, 8, 4, 2, p['c']);
            c.SetPixel(5, 6, p['c']);
            c.SetPixel(7, 5, p['c']);
            c.SetPixel(8, 5, p['c']);
            c.SetPixel(10, 6, p['c']);
            c.Outline(p['k']);
        }
    }
}
