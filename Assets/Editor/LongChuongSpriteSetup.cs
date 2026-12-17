#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Long Chuong > Slice Sprite Sheet
/// Tự cài import settings và cắt LongChuong_SpriteSheet_12F.png thành 12 sprite (lưới 4x3, ô 512x512).
/// </summary>
public static class LongChuongSpriteSetup
{
    const string SheetName = "LongChuong_SpriteSheet_12F";

    [MenuItem("Tools/Long Chuong/Slice Sprite Sheet")]
    static void Slice()
    {
        string[] guids = AssetDatabase.FindAssets(SheetName + " t:Texture2D");
        if (guids.Length == 0)
        {
            Debug.LogError("Không tìm thấy " + SheetName + ".png trong project.");
            return;
        }

        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            return;

        const int cell = 512, cols = 4, rows = 3;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;

        SpriteMetaData[] metas = new SpriteMetaData[cols * rows];
        for (int i = 0; i < metas.Length; i++)
        {
            int col = i % cols;
            int row = i / cols; // hàng 0 nằm trên cùng
            metas[i] = new SpriteMetaData
            {
                name = SheetName + "_" + i,
                rect = new Rect(col * cell, (rows - 1 - row) * cell, cell, cell),
                alignment = (int)SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f)
            };
        }

#pragma warning disable CS0618
        importer.spritesheet = metas;
#pragma warning restore CS0618

        importer.SaveAndReimport();
        Debug.Log("Đã cắt " + metas.Length + " sprite cho " + path);
    }
}
#endif