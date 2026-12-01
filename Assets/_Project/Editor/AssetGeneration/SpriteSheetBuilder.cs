using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PatiPatlatma.Core;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace PatiPatlatma.Editor.AssetGeneration
{
    /// <summary>
    /// Bir <see cref="SpriteDefinition"/>'ın karelerini tek satırlık PNG şeridine dizer, pixel-art import
    /// ayarlarını uygular ve kareleri ISpriteEditorDataProvider ile dilimler.
    /// Sprite ID'leri isimle korunur: üretim tekrarlandığında prefab/animasyon referansları kopmaz.
    /// </summary>
    public sealed class SpriteSheetBuilder
    {
        public const string SpritesRoot = "Assets/_Project/Sprites";

        public string GetAssetPath(SpriteDefinition def) => $"{SpritesRoot}/{def.Category}/{def.AssetName}.png";

        /// <summary>Kareleri tek tuvalde birleştirir (soldan sağa). Test edilebilmesi için diske dokunmaz.</summary>
        public PixelArtCanvas Compose(SpriteDefinition def)
        {
            var sheet = new PixelArtCanvas(def.FrameWidth * def.FrameCount, def.FrameHeight);
            for (int i = 0; i < def.FrameCount; i++)
            {
                var frame = new PixelArtCanvas(def.FrameWidth, def.FrameHeight);
                def.DrawFrame(frame, i);
                sheet.Blit(frame, i * def.FrameWidth, 0);
            }

            return sheet;
        }

        public string Build(SpriteDefinition def)
        {
            string path = GetAssetPath(def);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            var texture = Compose(def).ToTexture();
            try
            {
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            ConfigureImporter(path, def);
            SliceFrames(path, def);
            return path;
        }

        private static void ConfigureImporter(string path, SpriteDefinition def)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = GameConstants.PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.isReadable = false;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteExtrude = 0;
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();
        }

        private static void SliceFrames(string path, SpriteDefinition def)
        {
            var importer = AssetImporter.GetAtPath(path);
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null) throw new InvalidOperationException($"{path}: sprite veri sağlayıcısı yok.");
            dataProvider.InitSpriteEditorDataProvider();

            // Zorunlu yetenek kontrolü (sprite-editor skill'in Safe Core kalıbı): desteklenmiyorsa dokunma.
            var editCapability = dataProvider.GetDataProvider<ISpriteFrameEditCapability>();
            if (editCapability != null)
            {
                var capability = editCapability.GetEditCapability();
                if (!capability.HasCapability(EEditCapability.CreateAndDeleteSprite) ||
                    !capability.HasCapability(EEditCapability.EditPivot))
                    throw new InvalidOperationException($"{path}: importer dilimlemeyi desteklemiyor, işlem iptal.");
            }

            var existingIds = dataProvider.GetSpriteRects()
                .GroupBy(r => r.name)
                .ToDictionary(g => g.Key, g => g.First().spriteID);

            var rects = new List<SpriteRect>();
            for (int i = 0; i < def.FrameCount; i++)
            {
                string name = def.GetFrameName(i);
                rects.Add(new SpriteRect
                {
                    name = name,
                    rect = new Rect(i * def.FrameWidth, 0, def.FrameWidth, def.FrameHeight),
                    alignment = SpriteAlignment.Custom,
                    pivot = def.Pivot,
                    border = Vector4.zero,
                    spriteID = existingIds.TryGetValue(name, out var id) ? id : GUID.Generate(),
                });
            }

            dataProvider.SetSpriteRects(rects.ToArray());

            var nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            nameFileIdProvider?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));

            dataProvider.Apply();
            ((AssetImporter)dataProvider.targetObject).SaveAndReimport();
        }
    }
}
