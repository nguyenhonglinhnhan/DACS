using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace JadeSerpentGame.Editor
{
    // Chỉ xử lý 14 tệp trong bộ Thanh Xà khi chạy lệnh, không sửa scene đang mở.
    public static class JadeSerpentSpriteImporter
    {
        private readonly struct Sheet
        {
            public readonly string Path;
            public readonly int Count, Width, Height;
            public readonly Vector2 Pivot;

            public Sheet(string file, int count, int width = 512, int height = 512, float pivotY = 0f)
            {
                Path = "Assets/JadeSerpent/Sprites/" + file + ".png";
                Count = count;
                Width = width;
                Height = height;
                Pivot = new Vector2(0.5f, pivotY);
            }
        }

        private static readonly Sheet[] Sheets =
        {
            new Sheet("Body/JadeSerpent_01_Idle", 8),
            new Sheet("Body/JadeSerpent_02_Crawl", 8),
            new Sheet("Body/JadeSerpent_03_Dash", 8),
            new Sheet("Body/JadeSerpent_04_Attack", 8),
            new Sheet("Body/JadeSerpent_05_Skill", 8),
            new Sheet("Body/JadeSerpent_06_Hurt", 4),
            new Sheet("Body/JadeSerpent_07_Knockback", 4),
            new Sheet("Body/JadeSerpent_08_Death", 8),
            new Sheet("Body/JadeSerpent_09_Spawn", 6),
            new Sheet("VFX/JadeSerpent_10_VFX_Bite", 6, 256, 256, 0.5f),
            new Sheet("VFX/JadeSerpent_11_VFX_PoisonProjectile", 8, 512, 256, 0.5f),
            new Sheet("VFX/JadeSerpent_12_VFX_PoisonImpact", 8, 512, 512, 0.5f),
            new Sheet("VFX/JadeSerpent_13_VFX_PoisonMist", 8, 512, 256),
            new Sheet("VFX/JadeSerpent_14_VFX_PoisonStatus", 8, 256, 256, 0.5f)
        };

        [MenuItem("Tools/Thanh Xà/01 - Cắt và kiểm tra 100 sprite")]
        public static void Import()
        {
            // Kiểm tra trước để không ghi dở dang khi bị thiếu hoặc sai kích thước ảnh.
            foreach (var sheet in Sheets)
            {
                var importer = GetImporter(sheet);
                importer.GetSourceTextureWidthAndHeight(out int w, out int h);
                if (w != sheet.Width * (sheet.Count / 2) || h != sheet.Height * 2)
                    throw new InvalidDataException("Sai kích thước ảnh " + sheet.Path);
            }

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            foreach (var sheet in Sheets)
            {
                var importer = GetImporter(sheet);
                if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Multiple)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Multiple;
                    importer.SaveAndReimport();
                    importer = GetImporter(sheet);
                }

                importer.spritePixelsPerUnit = 100;
                importer.maxTextureSize = 2048;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.isReadable = false;
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteGenerateFallbackPhysicsShape = false;
                importer.SetTextureSettings(settings);

                var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
                if (provider == null) throw new InvalidOperationException("Thiếu gói 2D Sprite cho " + sheet.Path);
                provider.InitSpriteEditorDataProvider();
                var old = provider.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
                var frames = new SpriteRect[sheet.Count];
                for (var i = 0; i < frames.Length; i++)
                {
                    string name = FrameName(sheet, i);
                    // Giữ ID cũ khi chạy lại để các clip đã có vẫn tìm được sprite.
                    frames[i] = new SpriteRect
                    {
                        name = name,
                        spriteID = old.TryGetValue(name, out var id) ? id : GUID.Generate(),
                        rect = FrameRect(sheet, i),
                        alignment = SpriteAlignment.Custom,
                        pivot = sheet.Pivot
                    };
                }

                var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
                if (names == null) throw new InvalidOperationException("Thiếu bảng ID cho " + sheet.Path);
                provider.SetSpriteRects(frames);
                names.SetNameFileIdPairs(frames.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToArray());
                provider.Apply();
                importer.SaveAndReimport();
            }
            Verify();
        }

        private static TextureImporter GetImporter(Sheet sheet) =>
            AssetImporter.GetAtPath(sheet.Path) as TextureImporter ?? throw new FileNotFoundException(sheet.Path);

        private static string FrameName(Sheet sheet, int i) =>
            Path.GetFileNameWithoutExtension(sheet.Path) + "_" + (i + 1).ToString("00");

        private static Rect FrameRect(Sheet sheet, int i)
        {
            // File gốc được đọc từ trên xuống. Unity lấy góc dưới bên trái làm gốc.
            int columns = sheet.Count / 2;
            return new Rect(i % columns * sheet.Width, (1 - i / columns) * sheet.Height, sheet.Width, sheet.Height);
        }

        [MenuItem("Tools/Thanh Xà/Kiểm tra sprite đã nhập")]
        public static void Verify()
        {
            int count = 0;
            foreach (var sheet in Sheets)
            {
                var sprites = AssetDatabase.LoadAllAssetsAtPath(sheet.Path).OfType<Sprite>().ToDictionary(s => s.name);
                if (sprites.Count != sheet.Count) throw new InvalidDataException("Sai số khung " + sheet.Path);
                for (int i = 0; i < sheet.Count; i++)
                {
                    string name = FrameName(sheet, i);
                    var expected = FrameRect(sheet, i);
                    if (!sprites.TryGetValue(name, out var s) || s.rect != expected ||
                        s.pivot != Vector2.Scale(expected.size, sheet.Pivot) || !Mathf.Approximately(s.pixelsPerUnit, 100))
                        throw new InvalidDataException("Sai thông số sprite " + name);
                    count++;
                }
            }
            if (count != 100) throw new InvalidDataException("Thiếu sprite Thanh Xà");
            Debug.Log("Thanh Xà OK | 14 PNG | 100 sprites | 100 PPU");
        }
    }
}
