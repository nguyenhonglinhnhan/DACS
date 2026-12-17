using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Cấu hình và cắt tự động các sprite sheet Dengshe theo manifest đi kèm.</summary>
public static class DengsheSpriteImportSettings
{
    static readonly int[] Counts = { 8,8,8,8,8,6,8,8,8,12,4,4,4,6,8,12,16,8,8,8,16,8,8,8 };
    static readonly int[] Columns = { 4,4,4,4,4,3,4,4,4,4,2,2,2,3,4,4,4,4,4,4,4,4,4,4 };

    /// <summary>Gọi một lần sau khi ZIP được chép vào Assets để tạo 372 sprite đã slice.</summary>
    [MenuItem("Tools/Dengshe/0. Prepare new sprite sheets")]
    public static void PrepareAllSheets()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Dengshe/Sprites" });
        int prepared = 0;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || !Configure(importer, path)) continue;
            importer.SaveAndReimport();
            prepared++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Dengshe: prepared {prepared} sprite sheets. Next run Tools > Dengshe > 1. Validate sliced sprites.");
    }

    /// <summary>Đặt import options, rect, thứ tự frame và pivot do Builder xác thực.</summary>
    internal static bool Configure(TextureImporter importer, string path)
    {
        string file = Path.GetFileNameWithoutExtension(path);
        const string prefix = "Dengshe_NEW_";
        int prefixIndex = file.IndexOf(prefix, StringComparison.Ordinal);
        if (prefixIndex < 0 || file.Length < prefixIndex + prefix.Length + 2) return false;
        if (!int.TryParse(file.Substring(prefixIndex + prefix.Length, 2), out int id) || id < 1 || id > 24) return false;

        int index = id - 1;
        int cellWidth = id <= 17 || id == 21 ? 1024 : 512;
        int cellHeight = id <= 17 ? 1024 : id == 24 ? 256 : 512;
        int columns = Columns[index];
        int rows = Counts[index] / columns;
        bool rightCenter = id == 21;
        bool bottomCenter = id == 24;
        Vector2 pivot = rightCenter ? new Vector2(1f, .5f) :
                        bottomCenter ? new Vector2(.5f, 0f) : new Vector2(.5f, .5f);
        int alignment = rightCenter || bottomCenter ? (int)SpriteAlignment.Custom : (int)SpriteAlignment.Center;
        var sprites = new SpriteMetaData[Counts[index]];

        for (int i = 0; i < sprites.Length; i++)
        {
            int column = i % columns;
            int rowFromBottom = rows - 1 - i / columns;
            sprites[i] = new SpriteMetaData
            {
                name = file + "_" + (i + 1).ToString("00"),
                rect = new Rect(column * cellWidth, rowFromBottom * cellHeight, cellWidth, cellHeight),
                alignment = alignment,
                pivot = pivot,
                border = Vector4.zero
            };
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 100f;
        TextureImporterSettings textureSettings = new TextureImporterSettings();
        importer.ReadTextureSettings(textureSettings);
        textureSettings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(textureSettings);
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.maxTextureSize = 4096;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritesheet = sprites;
        return true;
    }
}

/// <summary>Áp dụng lại cùng cấu hình khi Unity reimport một PNG Dengshe.</summary>
sealed class DengsheTexturePostprocessor : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Dengshe/Sprites/", StringComparison.Ordinal)) return;
        DengsheSpriteImportSettings.Configure((TextureImporter)assetImporter, assetPath);
    }
}
