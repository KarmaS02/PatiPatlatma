using System.Collections.Generic;

namespace PatiPatlatma.Editor.AssetGeneration.SpriteDefinitions
{
    /// <summary>İç kırılmaz duvar: renkli kitaplarla dolu kitaplık.</summary>
    public sealed class BookshelfSpriteDef : MatrixSpriteDefinition
    {
        private static readonly IReadOnlyList<IReadOnlyList<string>> AllFrames = new[]
        {
            new[]
            {
                "kkkkkkkkkkkkkkkk",
                "kNNNNNNNNNNNNNNk",
                "kNrbbygmmrbgyyNk",
                "kNrBbygmmRbgyyNk",
                "kNrbbygmmrbgyyNk",
                "kNrbbygmmrbgyyNk",
                "kNnnnnnnnnnnnnNk",
                "kNNNNNNNNNNNNNNk",
                "kNyyrrbNNgmmybNk",
                "kNyyRrbNNgmmyBNk",
                "kNyyrrbNNgmmybNk",
                "kNyyrrbNNgmmybNk",
                "kNnnnnnnnnnnnnNk",
                "kNNNNNNNNNNNNNNk",
                "kNNnNNNNNNNNnNNk",
                "kkkkkkkkkkkkkkkk",
            },
        };

        public override string AssetName => "Bookshelf";
        public override string Category => "Tiles";
        public override IReadOnlyList<IReadOnlyList<string>> Frames => AllFrames;
    }

    /// <summary>Harita sınırı: ahşap lambri duvar. Prosedürel tuğla düzeni.</summary>
    public sealed class BorderWallSpriteDef : SpriteDefinition
    {
        public override string AssetName => "BorderWall";
        public override string Category => "Tiles";
        public override int FrameCount => 1;

        public override void DrawFrame(PixelArtCanvas canvas, int frameIndex)
        {
            var p = CatPalette.Default;
            canvas.Fill(p['n']);
            for (int y = 0; y < canvas.Height; y++)
            {
                int course = y / 4;
                bool mortar = y % 4 == 3;
                int offset = course % 2 == 0 ? 0 : 4;
                for (int x = 0; x < canvas.Width; x++)
                {
                    if (mortar || (x + offset) % 8 == 7) canvas.SetPixel(x, y, p['N']);
                    else if (y % 4 == 0) canvas.SetPixel(x, y, p['O']); // üst ışık
                }
            }
        }
    }
}
