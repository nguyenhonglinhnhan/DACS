using System;
using UnityEditor;
using UnityEngine;

public static class AbyssHoundHealthBarBuilder
{
    const string Folder = "Assets/AbyssHound/UI/Textures/";
    const string BarPath = "Assets/BossHealthUI/Generated/AbyssHoundHealthBar.prefab";
    const string HoundPath = "Assets/AbyssHound/AbyssHound.prefab";

    [MenuItem("Tools/Abyss Hound/Install health bar")]
    public static void BuildAndAttach()
    {
        foreach (string name in new[] { "Frame", "Background", "Fill_Red", "Fill_Low", "DamageTrail", "Gem", "Full", "Empty" })
        {
            var importer = AssetImporter.GetAtPath(Folder + "EnemyHP_" + name + ".png") as TextureImporter;
            if (!importer) throw new InvalidOperationException("Missing health bar texture: " + name);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.spritePixelsPerUnit = 100;
            importer.maxTextureSize = 1024;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(BarPath))
        {
            var go = new GameObject("AbyssHoundHealthBar", typeof(RectTransform), typeof(Canvas));
            try
            {
                var canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.overrideSorting = true;
                canvas.sortingOrder = 15;
                ((RectTransform)go.transform).sizeDelta = new Vector2(1024, 256);
                var bar = go.AddComponent<EnemyHealthBar>();
                var serialized = new SerializedObject(bar);
                foreach (var pair in new[] { ("frame", "Frame"), ("background", "Background"), ("fillRed", "Fill_Red"),
                    ("fillLow", "Fill_Low"), ("damageTrail", "DamageTrail"), ("gem", "Gem") })
                {
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "EnemyHP_" + pair.Item2 + ".png");
                    if (!sprite) throw new InvalidOperationException(pair.Item2);
                    serialized.FindProperty(pair.Item1).objectReferenceValue = sprite;
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(go, BarPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
        var root = PrefabUtility.LoadPrefabContents(HoundPath);
        try
        {
            var controller = root.GetComponent<AbyssHoundController>();
            var old = root.GetComponentInChildren<BossUI.SharedWorldHealthBar>(true);
            if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
            if (!controller.healthBar)
            {
                controller.healthBar = InstantiateBar(root.transform);
                controller.healthBar.transform.localPosition = new Vector3(0, 2.4f, 0);
                controller.healthBar.transform.localScale = Vector3.one * (2.5f / 1024f);
            }
            PrefabUtility.SaveAsPrefabAsset(root, HoundPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
    }

    public static EnemyHealthBar InstantiateBar(Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BarPath);
        if (!prefab) throw new InvalidOperationException("Install the Abyss Hound health bar first.");
        return ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).GetComponent<EnemyHealthBar>();
    }
}
