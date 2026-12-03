using System.IO;
using PatiPatlatma.Arena;
using PatiPatlatma.Arena.Art;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace PatiPatlatma.Editor.Build
{
    /// <summary>
    /// Oyunun simgesi: menüdeki turuncu kedi (pixel.js çizimi) 256x256'ya keskin büyütülür ve
    /// tüm platformların varsayılan simgesi yapılır. Derleme öncesi <see cref="Apply"/> çağrılır.
    /// </summary>
    public static class GameIcon
    {
        public const string IconPath = "Assets/_Project/Art/Icon/PatiArenaIcon.png";
        private const int Size = 256;

        [MenuItem("Pati Patlatma/Derleme/Oyun simgesini üret")]
        public static void Apply()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(IconPath));
            File.WriteAllBytes(IconPath, Render().EncodeToPNG());
            AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);

            var imp = (TextureImporter)AssetImporter.GetAtPath(IconPath);
            imp.textureType = TextureImporterType.Default;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }

        /// <summary>22x22 kedi karesini tam sayı katıyla büyütüp ortalar (saydam zemin).</summary>
        private static Texture2D Render()
        {
            // Önbellekteki sprite yerine çizimin kendisi: derleme sırasında çalışma anı sprite'ları yok edilebiliyor.
            var g = CatArt.Draw(CatArt.Cats[0], ArenaApp.SeatColor(0), "down", 0, CatArt.AccId(1));
            int n = g.N;
            int k = Size / n;
            int o = (Size - n * k) / 2;

            var px = new Color32[Size * Size];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var c = g.Get(x, y); // ızgara yukarıdan aşağı, doku aşağıdan yukarı
                if (c.a == 0) continue;
                for (int dy = 0; dy < k; dy++)
                for (int dx = 0; dx < k; dx++)
                    px[(Size - 1 - (o + y * k + dy)) * Size + o + x * k + dx] = c;
            }

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
