namespace PatiPatlatma.Editor.AssetGeneration.SpriteDefinitions
{
    /// <summary>
    /// Power-up ikonları tek şeritte: hepsi aynı yuvarlak rozetin üstüne çizilir (görsel dil ortak),
    /// rozet kenar rengi tipi ayırt eder. Etiketler PowerUpData asset adlarıyla aynıdır.
    /// </summary>
    public sealed class PowerUpSpriteDef : SpriteDefinition
    {
        public static readonly string[] Labels = { "Catnip", "ExtraYarn", "MilkBowl", "BellCollar", "Paw" };
        private static readonly char[] Rims = { 'g', 'r', 'b', 'y', 'o' };

        public override string AssetName => "PowerUps";
        public override string Category => "PowerUps";
        public override int FrameCount => Labels.Length;

        protected override string GetFrameLabel(int frameIndex) => Labels[frameIndex];

        public override void DrawFrame(PixelArtCanvas c, int frame)
        {
            var p = CatPalette.Default;
            c.FillCircle(7.5f, 7.5f, 7.4f, p[Rims[frame]]);
            c.FillCircle(7.5f, 7.5f, 6.2f, p['c']);

            switch (frame)
            {
                case 0: Catnip(c, p); break;
                case 1: Yarn(c, p); break;
                case 2: MilkBowl(c, p); break;
                case 3: Bell(c, p); break;
                default: Paw(c, p); break;
            }

            c.Outline(p['k']);
        }

        private static void Catnip(PixelArtCanvas c, CatPalette p)
        {
            c.DrawLine(7, 12, 8, 4, p['N']);           // sap
            c.FillEllipse(5f, 6f, 2.2f, 1.4f, p['g']); // yapraklar
            c.FillEllipse(10.5f, 5f, 2.2f, 1.4f, p['g']);
            c.FillEllipse(5.5f, 10f, 2f, 1.3f, p['g']);
            c.FillEllipse(10f, 9f, 2f, 1.3f, p['g']);
            c.SetPixel(4, 6, p['k']);
            c.SetPixel(11, 5, p['k']);
        }

        private static void Yarn(PixelArtCanvas c, CatPalette p)
        {
            c.FillCircle(7f, 8f, 3.8f, p['r']);
            c.DrawLine(5, 6, 9, 10, p['R']);
            c.DrawLine(4, 8, 7, 11, p['R']);
            c.DrawLine(7, 5, 10, 8, p['R']);
            c.DrawLine(10, 5, 12, 3, p['r']);
            c.SetPixel(11, 11, p['y']);                // "+1" parıltısı
            c.SetPixel(12, 11, p['y']);
            c.SetPixel(11, 10, p['y']);
            c.SetPixel(11, 12, p['y']);
        }

        private static void MilkBowl(PixelArtCanvas c, CatPalette p)
        {
            c.FillEllipse(7.5f, 9f, 5f, 3f, p['b']);
            c.FillEllipse(7.5f, 7.5f, 4.2f, 1.3f, p['w']); // süt yüzeyi
            c.DrawLine(4, 11, 11, 11, p['B']);
            c.SetPixel(7, 4, p['w']);                       // damla
            c.SetPixel(7, 5, p['w']);
        }

        private static void Bell(PixelArtCanvas c, CatPalette p)
        {
            for (int x = 2; x <= 13; x++) c.SetPixelIfOpaque(x, 5 + (x - 7) * (x - 8) / 12, p['r']); // tasma kavisi
            c.DrawLine(2, 6, 13, 6, p['r']);
            c.FillCircle(7.5f, 9.5f, 3f, p['y']);
            c.DrawLine(6, 10, 9, 10, p['N']);
            c.SetPixel(7, 11, p['N']);
            c.SetPixel(8, 11, p['N']);
            c.SetPixel(6, 8, p['w']);
        }

        private static void Paw(PixelArtCanvas c, CatPalette p)
        {
            c.FillEllipse(7.5f, 9.5f, 3f, 2.3f, p['p']);   // taban yastığı
            c.FillCircle(4f, 6.5f, 1.2f, p['p']);         // parmaklar
            c.FillCircle(6.3f, 4.6f, 1.2f, p['p']);
            c.FillCircle(8.8f, 4.6f, 1.2f, p['p']);
            c.FillCircle(11f, 6.5f, 1.2f, p['p']);
        }
    }
}
