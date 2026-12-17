using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Áp dụng cập nhật an toàn lên prefab và Player, không tái tạo animation hay sprite.</summary>
public static class KunPengGuideInstaller
{
    private const string PrefabPath = "Assets/KunPeng/Prefabs/KunPeng.prefab";
    private const string ScenePath = "Assets/Scenes/TestScene.unity";
    private const string WarningSheet = "Assets/KunPeng/SpriteSheets/03_CommonVFX/23_Warning.png";

    [MenuItem("Tools/KunPeng/Apply Guide Behavior")]
    public static void Apply()
    {
        int groundLayer = EnsureLayer("Ground");
        GameObject prefabContents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            KunPengAI ai = prefabContents.GetComponent<KunPengAI>();
            if (!ai) throw new System.InvalidOperationException("Prefab KunPeng không có KunPengAI.");
            if (!prefabContents.GetComponent<KunPengVfx>()) prefabContents.AddComponent<KunPengVfx>();

            Sprite warning = AssetDatabase.LoadAllAssetsAtPath(WarningSheet).OfType<Sprite>()
                .FirstOrDefault(s => s.name.Contains("Warning"));
            SerializedObject settings = new SerializedObject(ai);
            settings.FindProperty("warningSprite").objectReferenceValue = warning;
            settings.FindProperty("detectRange").floatValue = 12f;
            settings.FindProperty("loseRange").floatValue = 14f;
            settings.FindProperty("flySpeed").floatValue = 3f;
            settings.FindProperty("attackRange").floatValue = 7.5f;
            settings.FindProperty("skillRange").floatValue = 9f;
            settings.FindProperty("attackCooldown").floatValue = 2f;
            settings.FindProperty("iceFeatherDamage").floatValue = 15f;
            settings.FindProperty("icePillarDamage").floatValue = 40f;
            settings.FindProperty("frostBreathDamage").floatValue = 10f;
            settings.FindProperty("attackDamage").intValue = 15;
            settings.FindProperty("skillDamage").intValue = 40;
            int playerLayer = LayerMask.NameToLayer("Player");
            settings.FindProperty("playerMask").intValue = playerLayer >= 0 ? 1 << playerLayer : 0;
            settings.FindProperty("groundMask").intValue = groundLayer >= 0 ? 1 << groundLayer : 0;
            settings.ApplyModifiedPropertiesWithoutUndo();
            KunPengHealth bossHealth = prefabContents.GetComponent<KunPengHealth>();
            if (bossHealth)
            {
                SerializedObject healthSettings = new SerializedObject(bossHealth);
                healthSettings.FindProperty("maxHealth").intValue = 500;
                healthSettings.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(prefabContents, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabContents);
        }

        UpgradeVfxPrefab("Assets/KunPeng/Prefabs/VFX_IceFeather.prefab", "IceFeather", 16);
        UpgradeVfxPrefab("Assets/KunPeng/Prefabs/VFX_IcePillars.prefab", "IcePillars", 16);
        UpgradeVfxPrefab("Assets/KunPeng/Prefabs/VFX_FrostBreath.prefab", "FrostBreath", 16);

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject ground = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Ground");
        if (ground && groundLayer >= 0) SetLayerRecursively(ground.transform, groundLayer);
        GameObject player = scene.GetRootGameObjects().FirstOrDefault(go => go.CompareTag("Player"));
        if (player && player.GetComponent<PlayerController>() && !player.GetComponent<KunPengPlayerTarget>())
            player.AddComponent<KunPengPlayerTarget>();
        if (player)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        else if (ground)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("KunPeng guide behavior applied: Ground layer, prefab masks/damage, VFX helper, and Player damage adapter updated. Existing sprites and animation assets were preserved.");
    }

    private static int EnsureLayer(string name)
    {
        Object tagManagerAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset").FirstOrDefault();
        if (!tagManagerAsset) return LayerMask.NameToLayer(name);
        SerializedObject tagManager = new SerializedObject(tagManagerAsset);
        SerializedProperty layers = tagManager.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
            if (layers.GetArrayElementAtIndex(i).stringValue == name) return i;
        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty slot = layers.GetArrayElementAtIndex(i);
            if (!string.IsNullOrWhiteSpace(slot.stringValue)) continue;
            slot.stringValue = name;
            EditorUtility.SetDirty(tagManagerAsset);
            tagManager.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Added project layer " + name + " at index " + i + ".");
            return i;
        }
        Debug.LogError("Không còn User Layer trống để thêm " + name + ".");
        return -1;
    }

    private static void SetLayerRecursively(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        foreach (Transform child in root) SetLayerRecursively(child, layer);
    }

    private static void UpgradeVfxPrefab(string prefabPath, string clipName, int fps)
    {
        string sheetPath = clipName == "IceFeather"
            ? "Assets/KunPeng/SpriteSheets/02_SkillVFX/15_IceFeather.png"
            : clipName == "IcePillars"
                ? "Assets/KunPeng/SpriteSheets/02_SkillVFX/16_IcePillars.png"
                : "Assets/KunPeng/SpriteSheets/02_SkillVFX/17_FrostBreath.png";
        Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>()
            .Where(s => s.name.StartsWith("KunPeng_" + clipName + "_"))
            .OrderBy(s => s.name, System.StringComparer.Ordinal).ToArray();
        if (frames.Length == 0)
        {
            Debug.LogWarning("Không tìm thấy frame cho VFX " + clipName + " ở " + sheetPath);
            return;
        }

        GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            SpriteRenderer renderer = contents.GetComponent<SpriteRenderer>();
            if (!renderer) renderer = contents.AddComponent<SpriteRenderer>();
            renderer.sprite = frames[0];
            KunPengSpriteSequence sequence = contents.GetComponent<KunPengSpriteSequence>();
            if (!sequence) sequence = contents.AddComponent<KunPengSpriteSequence>();
            sequence.Configure(frames, fps, false);
            Animator animator = contents.GetComponent<Animator>();
            if (animator) Object.DestroyImmediate(animator);
            KunPengVFXAutoDestroy cleanup = contents.GetComponent<KunPengVFXAutoDestroy>();
            if (!cleanup) cleanup = contents.AddComponent<KunPengVFXAutoDestroy>();
            cleanup.SetLifetime(frames.Length / (float)fps + 0.3f);
            PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }
}
