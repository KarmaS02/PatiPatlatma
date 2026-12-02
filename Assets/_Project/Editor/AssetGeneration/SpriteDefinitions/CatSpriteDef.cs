using System.Collections.Generic;

namespace PatiPatlatma.Editor.AssetGeneration.SpriteDefinitions
{
    /// <summary>
    /// Oyuncu: turuncu tekir kedi. Aşağı / yukarı / yan (sağ) bakış; her biri duruş + 2 yürüme karesi.
    /// Sol bakış oyunda yan karelerin aynasıdır.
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

        private static readonly string[] UpIdle =
        {
            "................",
            "..k..........k..",
            ".kok........kok.",
            ".kooOkkkkkkOook.",
            ".kooOoOOOOoOook.",
            ".kooooOOOOooook.",
            ".kooooooooooook.",
            ".kooooOOOOooook.",
            ".kooooooooooook.",
            ".koooooOOoooook.",
            "..kooooooooook.k",
            "...kkkkkkkkkkkok",
            "..kooOooooOookok",
            "..kooOooooOookk.",
            "..kooOkkkkOook..",
            "..kcck....kcck..",
        };

        private static readonly string[] SideIdle =
        {
            "................",
            "................",
            ".......kpk..kpk.",
            "......kooOOOooOk",
            "......kooooooook",
            "......kooooogkok",
            "......kooooogkok",
            "......koooocccpk",
            "......kooocccck.",
            ".k..kkkkkkkkkkk.",
            "kok.kooOooOcck..",
            "kok.kooOooOcck..",
            ".kokooooooocck..",
            "..kooOooooOcck..",
            "..kook....kook..",
            "..kcck....kcck..",
        };

        private const string FeetLeftUp = "..kkkk....kcck..";
        private const string FeetRightUp = "..kcck....kkkk..";

        internal static readonly IReadOnlyList<IReadOnlyList<string>> AllFrames = new IReadOnlyList<string>[]
        {
            DownIdle, WithRows(DownIdle, (15, FeetRightUp)), WithRows(DownIdle, (15, FeetLeftUp)),
            UpIdle, WithRows(UpIdle, (15, FeetRightUp)), WithRows(UpIdle, (15, FeetLeftUp)),
            SideIdle,
            WithRows(SideIdle, (14, "..kook...kook..."), (15, "..kcck....kk....")),
            WithRows(SideIdle, (14, "...kook...kook.."), (15, "....kk....kcck..")),
            // Bayılma: kapalı gözler, açık ağız
            WithRows(DownIdle, (6, ".kooooooooooook."), (7, ".kokkooooookkok."), (9, ".kccccckkccccck.")),
        };

        internal static readonly IReadOnlyList<string> Labels = new[]
        {
            "Down_Idle", "Down_Walk1", "Down_Walk2",
            "Up_Idle", "Up_Walk1", "Up_Walk2",
            "Side_Idle", "Side_Walk1", "Side_Walk2",
            "Down_Dead",
        };

        public override string AssetName => "Cat";
        public override string Category => "Characters";
        public override IReadOnlyList<IReadOnlyList<string>> Frames => AllFrames;
        protected override IReadOnlyList<string> FrameLabels => Labels;
    }
}
