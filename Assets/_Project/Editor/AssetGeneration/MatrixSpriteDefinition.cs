using System.Collections.Generic;

namespace PatiPatlatma.Editor.AssetGeneration
{
    /// <summary>
    /// Kareleri kod içinde karakter matrisi olarak tanımlanan sprite'lar için ortak taban.
    /// Alt sınıflar yalnızca <see cref="Frames"/> ve isteğe bağlı kare etiketlerini verir.
    /// </summary>
    public abstract class MatrixSpriteDefinition : SpriteDefinition
    {
        /// <summary>Her kare: FrameHeight adet, her biri FrameWidth uzunluğunda satır.</summary>
        public abstract IReadOnlyList<IReadOnlyList<string>> Frames { get; }

        /// <summary>Kare etiketleri; null ise indeks kullanılır.</summary>
        protected virtual IReadOnlyList<string> FrameLabels => null;

        public virtual CatPalette Palette => CatPalette.Default;

        public override int FrameCount => Frames.Count;

        protected override string GetFrameLabel(int frameIndex) =>
            FrameLabels != null ? FrameLabels[frameIndex] : base.GetFrameLabel(frameIndex);

        public override void DrawFrame(PixelArtCanvas canvas, int frameIndex) =>
            canvas.DrawMatrix(Frames[frameIndex], Palette);

        /// <summary>Bir kareyi kopyalayıp belirli satırları değiştirerek yeni kare üretir (animasyon varyasyonları için).</summary>
        protected static string[] WithRows(IReadOnlyList<string> baseFrame, params (int row, string value)[] changes)
        {
            var copy = new string[baseFrame.Count];
            for (int i = 0; i < copy.Length; i++) copy[i] = baseFrame[i];
            foreach (var (row, value) in changes) copy[row] = value;
            return copy;
        }
    }
}
