using System.Collections.Generic;

namespace PatiPatlatma.Editor.AssetGeneration.SpriteDefinitions
{
    /// <summary>
    /// Rakip sokak kedisi: oyuncu kedisinin karelerini mor palet takasıyla yeniden kullanır
    /// (aynı matris, farklı palet — görsel kod tekrarı yok). Gözleri sarı, çizgileri koyu mor.
    /// </summary>
    public sealed class RivalCatSpriteDef : MatrixSpriteDefinition
    {
        private static readonly CatPalette Purple = CatPalette.Default.With(
            ('o', CatPalette.Hex(0x8E, 0x6B, 0xBF)),
            ('O', CatPalette.Hex(0x5A, 0x3F, 0x86)),
            ('g', CatPalette.Hex(0xF7, 0xD1, 0x54)),
            ('c', CatPalette.Hex(0xD9, 0xCC, 0xEA)));

        public override string AssetName => "RivalCat";
        public override string Category => "Characters";
        public override CatPalette Palette => Purple;
        public override IReadOnlyList<IReadOnlyList<string>> Frames => CatSpriteDef.AllFrames;
        protected override IReadOnlyList<string> FrameLabels => CatSpriteDef.Labels;
    }

    /// <summary>Robot süpürge: tepeden yuvarlak gövde; iki karede dönen fırça ve yanıp sönen ışık, bir de bozulmuş kare.</summary>
    public sealed class RobotVacuumSpriteDef : SpriteDefinition
    {
        private static readonly string[] FrameLabels = { "Move1", "Move2", "Dead" };

        public override string AssetName => "RobotVacuum";
        public override string Category => "Characters";
        public override int FrameCount => FrameLabels.Length;

        protected override string GetFrameLabel(int frameIndex) => FrameLabels[frameIndex];

        public override void DrawFrame(PixelArtCanvas c, int frame)
        {
            var p = CatPalette.Default;
            bool dead = frame == 2;

            c.FillCircle(7.5f, 8.5f, 6.8f, p['S']);
            c.FillCircle(7.5f, 8.5f, 5.4f, dead ? p['S'] : p['s']);
            c.FillRect(5, 2, 6, 2, p['S']);                         // ön tampon/sensör
            c.FillCircle(7.5f, 8.5f, 1.6f, dead ? p['k'] : p['b']); // orta düğme
            c.SetPixel(7, 7, p['w']);

            // Dönen yan fırça (sol alt)
            if (frame == 0)
            {
                c.DrawLine(1, 13, 5, 13, p['k']);
                c.DrawLine(3, 11, 3, 15, p['k']);
            }
            else if (frame == 1)
            {
                c.DrawLine(1, 11, 5, 15, p['k']);
                c.DrawLine(1, 15, 5, 11, p['k']);
            }

            c.Outline(p['k']);

            if (frame == 1) c.SetPixel(11, 5, p['r']); // yanıp sönen LED
            if (dead)
            {
                c.SetPixel(10, 3, p['y']);             // kıvılcımlar
                c.SetPixel(12, 2, p['y']);
                c.SetPixel(4, 4, p['y']);
                c.DrawLine(6, 10, 9, 7, p['k']);       // çatlak
            }
        }
    }

    /// <summary>
    /// Köpek: aşağı / yukarı / yan bakış, her biri duruş + 2 yürüme karesi ve bayılma karesi (kedi ile aynı etiketler,
    /// böylece aynı CharacterAnimator kurulumu kullanılır). Şekillerle çizilir; bacak fazı karelere göre değişir.
    /// </summary>
    public sealed class DogSpriteDef : SpriteDefinition
    {
        public override string AssetName => "Dog";
        public override string Category => "Characters";
        public override int FrameCount => CatSpriteDef.Labels.Count;

        protected override string GetFrameLabel(int frameIndex) => CatSpriteDef.Labels[frameIndex];

        public override void DrawFrame(PixelArtCanvas c, int frame)
        {
            var p = CatPalette.Default;
            int phase = frame % 3; // 0 duruş, 1 ve 2 yürüme
            switch (frame / 3)
            {
                case 0: DrawFront(c, p, phase, dead: false); break;
                case 1: DrawBack(c, p, phase); break;
                case 2: DrawSide(c, p, phase); break;
                default: DrawFront(c, p, 0, dead: true); break;
            }
        }

        private static void Feet(PixelArtCanvas c, CatPalette p, int phase, int leftX, int rightX)
        {
            c.FillRect(leftX, phase == 1 ? 13 : 14, 2, 2, p['n']);
            c.FillRect(rightX, phase == 2 ? 13 : 14, 2, 2, p['n']);
        }

        private static void DrawFront(PixelArtCanvas c, CatPalette p, int phase, bool dead)
        {
            c.FillEllipse(7.5f, 12f, 4f, 2.6f, p['n']);      // gövde
            Feet(c, p, phase, 4, 10);
            c.FillCircle(7.5f, 6f, 4.4f, p['n']);            // kafa
            c.FillEllipse(2.8f, 6.5f, 1.5f, 3f, p['N']);     // sarkık kulaklar
            c.FillEllipse(12.2f, 6.5f, 1.5f, 3f, p['N']);
            c.FillEllipse(7.5f, 8.3f, 2.6f, 1.7f, p['c']);   // ağız
            c.Outline(p['k']);

            c.DrawLine(5, 10, 10, 10, p['r']);               // tasma
            c.SetPixel(7, 7, p['k']);                        // burun
            c.SetPixel(8, 7, p['k']);
            if (dead)
            {
                c.SetPixel(5, 4, p['k']); c.SetPixel(6, 5, p['k']); c.SetPixel(6, 4, p['k']); c.SetPixel(5, 5, p['k']);
                c.SetPixel(9, 4, p['k']); c.SetPixel(10, 5, p['k']); c.SetPixel(10, 4, p['k']); c.SetPixel(9, 5, p['k']);
                c.SetPixel(8, 9, p['p']);                    // dil dışarıda
                c.SetPixel(8, 10, p['p']);
            }
            else
            {
                c.SetPixel(5, 5, p['k']);                    // gözler
                c.SetPixel(10, 5, p['k']);
                c.SetPixel(8, 9, p['p']);                    // dil
            }
        }

        private static void DrawBack(PixelArtCanvas c, CatPalette p, int phase)
        {
            c.FillEllipse(7.5f, 11.5f, 4f, 3f, p['n']);
            Feet(c, p, phase, 4, 10);
            c.FillCircle(7.5f, 5.5f, 4.4f, p['n']);
            c.FillEllipse(2.8f, 6f, 1.5f, 3f, p['N']);
            c.FillEllipse(12.2f, 6f, 1.5f, 3f, p['N']);
            c.FillEllipse(7.5f, 12f, 1.6f, 1.2f, p['N']);    // sırttaki leke
            int wag = phase == 1 ? -1 : phase == 2 ? 1 : 0;   // sallanan kuyruk
            c.DrawLine(7, 14, 7 + wag, 15, p['n']);
            c.Outline(p['k']);
            c.DrawLine(5, 9, 10, 9, p['r']);
        }

        private static void DrawSide(PixelArtCanvas c, CatPalette p, int phase)
        {
            c.FillEllipse(6.5f, 10.5f, 5f, 2.6f, p['n']);    // gövde
            int a = phase == 1 ? 1 : 0, b = phase == 2 ? 1 : 0;
            c.FillRect(3 + b, 12, 2, 3 - b, p['n']);          // arka bacaklar
            c.FillRect(9 + a, 12, 2, 3 - a, p['n']);          // ön bacaklar
            c.FillCircle(11.5f, 6.5f, 3.2f, p['n']);         // kafa
            c.FillRect(13, 6, 3, 3, p['c']);                 // burun kemiği
            c.DrawLine(1, 9, 0, 6, p['n']);                  // kuyruk
            c.FillEllipse(5.5f, 10f, 1.6f, 1.1f, p['N']);    // leke
            c.Outline(p['k']);
            c.FillEllipse(10f, 6.5f, 1.1f, 2.4f, p['N']);    // kulak
            c.SetPixel(15, 6, p['k']);                       // burun
            c.SetPixel(12, 5, p['k']);                       // göz
            c.DrawLine(9, 9, 12, 9, p['r']);                 // tasma
        }
    }
}
