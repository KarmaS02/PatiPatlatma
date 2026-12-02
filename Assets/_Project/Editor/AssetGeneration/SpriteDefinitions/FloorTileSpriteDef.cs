namespace PatiPatlatma.Editor.AssetGeneration.SpriteDefinitions
{
    /// <summary>
    /// Ahşap parke zemin; matris yerine KOD ile çizilir (prosedürel SpriteDefinition örneği).
    /// Kare 0: düz zemin. Kare 1: üstünde duvar olan hücre için gölgeli varyant (RuleTile seçer).
    /// </summary>
    public sealed class FloorTileSpriteDef : SpriteDefinition
    {
        private const int PlankHeight = 4;

        public override string AssetName => "Floor";
        public override string Category => "Tiles";
        public override int FrameCount => 2;

        protected override string GetFrameLabel(int frameIndex) => frameIndex == 0 ? "Plain" : "Shadow";

        public override void DrawFrame(PixelArtCanvas canvas, int frameIndex)
        {
            var palette = CatPalette.Default;
            var plank = palette['l'];
            var seam = palette['L'];
            var nail = palette['n'];

            canvas.Fill(plank);
            for (int y = 0; y < canvas.Height; y++)
            {
                int row = y / PlankHeight;
                bool seamRow = y % PlankHeight == PlankHeight - 1;
                // Tahta bağlantıları her sırada kaydırılır (tuğla düzeni) — karolar yan yana dikişsiz döşenir.
                int joint = (row % 2 == 0) ? 3 : 11;

                for (int x = 0; x < canvas.Width; x++)
                {
                    if (seamRow || x == joint) canvas.SetPixel(x, y, seam);
                }

                if (!seamRow && y % PlankHeight == 1) canvas.SetPixel((joint + 5) % canvas.Width, y, nail);
            }

            if (frameIndex == 1) DrawWallShadow(canvas, palette);
        }

        /// <summary>Üstteki duvarın düşürdüğü yumuşak gölge: ilk 3 satır koyulaşır.</summary>
        private static void DrawWallShadow(PixelArtCanvas canvas, CatPalette palette)
        {
            for (int y = 0; y < 3; y++)
            for (int x = 0; x < canvas.Width; x++)
            {
                bool dither = y == 2 && (x % 2 == 1);
                if (dither) continue;
                canvas.SetPixel(x, y, y == 0 ? palette['n'] : palette['L']);
            }
        }
    }
}
