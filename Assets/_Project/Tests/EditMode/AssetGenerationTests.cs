using System;
using System.Linq;
using NUnit.Framework;
using PatiPatlatma.Editor.AssetGeneration;
using UnityEngine;

namespace PatiPatlatma.Tests.EditMode
{
    public class PixelArtCanvasTests
    {
        [Test]
        public void DrawMatrix_MapsCharsToPalette_AndKeepsDotTransparent()
        {
            var canvas = new PixelArtCanvas(2, 2);
            canvas.DrawMatrix(new[] { "o.", ".k" }, CatPalette.Default);

            Assert.AreEqual(CatPalette.Default['o'], canvas.GetPixel(0, 0));
            Assert.IsTrue(canvas.IsTransparent(1, 0));
            Assert.AreEqual(CatPalette.Default['k'], canvas.GetPixel(1, 1));
        }

        [Test]
        public void DrawMatrix_UnknownChar_Throws()
        {
            var canvas = new PixelArtCanvas(1, 1);
            Assert.Throws<ArgumentException>(() => canvas.DrawMatrix(new[] { "?" }, CatPalette.Default));
        }

        [Test]
        public void Outline_SurroundsOpaquePixel_FourNeighbours()
        {
            var canvas = new PixelArtCanvas(3, 3);
            var red = CatPalette.Default['r'];
            var outline = CatPalette.Default['k'];
            canvas.SetPixel(1, 1, red);

            canvas.Outline(outline);

            Assert.AreEqual(outline, canvas.GetPixel(1, 0));
            Assert.AreEqual(outline, canvas.GetPixel(0, 1));
            Assert.IsTrue(canvas.IsTransparent(0, 0), "Köşeler 4-komşu değildir.");
            Assert.AreEqual(red, canvas.GetPixel(1, 1));
        }

        [Test]
        public void ToTexture_FlipsYAxis()
        {
            var canvas = new PixelArtCanvas(1, 2);
            canvas.SetPixel(0, 0, CatPalette.Default['r']); // üst

            var tex = canvas.ToTexture();
            try
            {
                Color32 top = tex.GetPixel(0, 1);
                Assert.AreEqual(CatPalette.Default['r'], top);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }
    }

    public class SpriteDefinitionTests
    {
        private static MatrixSpriteDefinition[] MatrixDefinitions() =>
            AssetGenerationMenu.DiscoverSpriteDefinitions().OfType<MatrixSpriteDefinition>().ToArray();

        [Test]
        public void AtLeastOneDefinitionIsDiscovered()
        {
            Assert.IsNotEmpty(AssetGenerationMenu.DiscoverSpriteDefinitions());
        }

        [TestCaseSource(nameof(MatrixDefinitions))]
        public void MatrixFrames_HaveExactSize_AndOnlyPaletteChars(MatrixSpriteDefinition def)
        {
            for (int f = 0; f < def.FrameCount; f++)
            {
                var rows = def.Frames[f];
                Assert.AreEqual(def.FrameHeight, rows.Count, $"{def.AssetName} kare {f}: satır sayısı");
                for (int y = 0; y < rows.Count; y++)
                {
                    Assert.AreEqual(def.FrameWidth, rows[y].Length, $"{def.AssetName} kare {f} satır {y}: genişlik");
                    foreach (char c in rows[y])
                        Assert.IsTrue(def.Palette.Contains(c), $"{def.AssetName} kare {f} satır {y}: '{c}' palette'te yok");
                }
            }
        }

        [Test]
        public void FrameNames_AreUnique()
        {
            foreach (var def in AssetGenerationMenu.DiscoverSpriteDefinitions())
            {
                var names = Enumerable.Range(0, def.FrameCount).Select(def.GetFrameName).ToList();
                Assert.AreEqual(names.Count, names.Distinct().Count(), $"{def.AssetName}: kare adları tekrar ediyor");
            }
        }

        [Test]
        public void Compose_LaysFramesSideBySide()
        {
            var def = MatrixDefinitions().First();
            var sheet = new SpriteSheetBuilder().Compose(def);

            Assert.AreEqual(def.FrameWidth * def.FrameCount, sheet.Width);
            Assert.AreEqual(def.FrameHeight, sheet.Height);
        }
    }
}
