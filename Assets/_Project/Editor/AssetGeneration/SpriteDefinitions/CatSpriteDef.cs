using System.Collections.Generic;

namespace PatiPatlatma.Editor.AssetGeneration.SpriteDefinitions
{
    /// <summary>
    /// Oyuncu: turuncu tekir kedi. Faz 0'da yalnızca aşağı bakış (idle + 2 yürüme);
    /// Faz 1'de yukarı/yan bakışlar ve donma/ölüm kareleri eklenecek.
    /// </summary>
    public sealed class CatSpriteDef : MatrixSpriteDefinition
    {
        private static readonly string[] DownIdle =
        {
            "................",
            "..k..........k..",
            ".kpk........kpk.",
            ".kopOkkkkkkOpok.",
            ".koooOoOOoOoook.",
            ".kooooooooooook.",
            ".kogkooooookgok.",
            ".kogkooooookgok.",
            ".kccoooppooocck.",
            ".kcccckcckcccck.",
            "..kcccccccccck..",
            "...kkkkkkkkkk...",
            "..koooccccoook..",
            "..kooOccccOook..",
            "..kooOkkkkOook..",
            "..kcck....kcck..",
        };

        private static readonly string[] DownWalk1 = WithRows(DownIdle, (15, "..kcck....kkkk.."));
        private static readonly string[] DownWalk2 = WithRows(DownIdle, (15, "..kkkk....kcck.."));

        private static readonly IReadOnlyList<IReadOnlyList<string>> AllFrames = new[] { DownIdle, DownWalk1, DownWalk2 };
        private static readonly IReadOnlyList<string> Labels = new[] { "Down_Idle", "Down_Walk1", "Down_Walk2" };

        public override string AssetName => "Cat";
        public override string Category => "Characters";
        public override IReadOnlyList<IReadOnlyList<string>> Frames => AllFrames;
        protected override IReadOnlyList<string> FrameLabels => Labels;
    }
}
