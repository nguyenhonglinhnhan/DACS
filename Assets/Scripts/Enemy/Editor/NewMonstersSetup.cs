using System;
using System.Linq;
using BossUI.Editor;
using FrostGame.EditorTools;
using FrostGame.Enemies;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class NewMonstersSetup
{
    const string FrostPrefab = "Assets/Enemies/FrostWolf/FrostWolf.prefab";
    const string HoundPrefab = "Assets/AbyssHound/AbyssHound.prefab";

    [MenuItem("Tools/Enemies/Build Frost Wolf and Abyss Hound")]
    public static void Build()
    {
        FrostWolfBuilder.Build();
        AbyssHoundAssetBuilder.Build();
        if (!AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/AbyssHound/AbyssHound.controller"))
            throw new InvalidOperationException("Abyss Hound animation build failed.");
        var frost = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Animations/FrostWolf/FrostWolf.prefab");
        if (!frost) throw new InvalidOperationException("Frost Wolf build failed.");
        string error = AssetDatabase.MoveAsset("Assets/Animations/FrostWolf/FrostWolf.prefab", FrostPrefab);
        if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
        var wolfRoot = PrefabUtility.LoadPrefabContents(FrostPrefab);
        try
        {
            var bar = FrostWolfHealthBarBuilder.InstantiateBar(wolfRoot.transform);
            bar.transform.localPosition = new Vector3(0, 2.8f, 0);
            bar.transform.localScale = Vector3.one * (3.3f / 1024f);
            wolfRoot.GetComponent<FrostWolfController>().healthBar = bar;
            PrefabUtility.SaveAsPrefabAsset(wolfRoot, FrostPrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(wolfRoot); }
        BuildHound();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/TestScene.unity");
        var roots = scene.GetRootGameObjects();
        var player = roots.SelectMany(r => r.GetComponentsInChildren<PlayerController>(true)).Single();
        if (!player.GetComponent<MonsterCombatAdapter>()) player.gameObject.AddComponent<MonsterCombatAdapter>();
        var ground = roots.Single(r => r.name == "Ground").GetComponent<Collider2D>().bounds;
        foreach (var entry in new[] { (FrostPrefab, "HanLang_FrostWolf"), (HoundPrefab, "MaKhuyen_AbyssHound") })
        {
            var obstacles = scene.GetRootGameObjects().Where(r => r.name != "Ground")
                .SelectMany(r => r.GetComponentsInChildren<Collider2D>())
                .Where(c => c.enabled && !c.isTrigger).ToArray();
            float x = 0; bool found = false;
            foreach (float candidate in new[] { 22f, -22f, 26f, -26f, 18f, -18f, 30f, -30f, 10f, -10f, 6f, -6f })
            {
                var body = new Bounds(new Vector3(candidate, ground.max.y + 1.2f, 0), new Vector3(4.2f, 2.6f, 2));
                if (body.min.x <= ground.min.x || body.max.x >= ground.max.x || obstacles.Any(c => c.bounds.Intersects(body))) continue;
                x = candidate; found = true; break;
            }
            if (!found) throw new InvalidOperationException("No free ground for " + entry.Item2);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(entry.Item1), scene);
            instance.name = entry.Item2;
            instance.transform.position = new Vector3(x, ground.max.y + .015f, 0);
        }
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    static void BuildHound()
    {
        var root = new GameObject("AbyssHound");
        try
        {
            root.layer = LayerMask.NameToLayer("Enemy");
            var body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 3; body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(2.8f, 1.7f); collider.offset = new Vector2(0, 1f);
            var sr = root.AddComponent<SpriteRenderer>(); sr.sortingOrder = 3;
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AbyssHound/Frames/AbyssHound_01_Idle/AbyssHound_01_Idle_01.png");
            var controller = root.AddComponent<AbyssHoundController>();
            root.GetComponent<Animator>().runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/AbyssHound/AbyssHound.controller");
            controller.stats = AssetDatabase.LoadAssetAtPath<AbyssHoundStats>("Assets/Animations/AbyssHound/DefaultStats.asset");
            var check = new GameObject("GroundCheck").transform; check.SetParent(root.transform, false); check.localPosition = new Vector3(0, .05f, 0);
            var move = root.GetComponent<AbyssHoundMovement>(); move.groundCheck = check; move.groundMask = LayerMask.GetMask("Ground");
            root.GetComponent<AbyssHoundDetection>().obstacleMask = LayerMask.GetMask("Ground");
            var combat = root.GetComponent<AbyssHoundCombat>(); combat.targetMask = LayerMask.GetMask("Player"); combat.obstacleMask = LayerMask.GetMask("Ground");
            controller.vfx = root.AddComponent<AbyssHoundVFX>();
            controller.vfx.library = AssetDatabase.LoadAssetAtPath<AbyssHoundVfxLibrary>("Assets/Animations/AbyssHound/VfxLibrary.asset");
            controller.healthBar = AbyssHoundHealthBarBuilder.InstantiateBar(root.transform);
            controller.healthBar.transform.localPosition = new Vector3(0, 2.4f, 0);
            controller.healthBar.transform.localScale = Vector3.one * (2.5f / 1024f);
            if (!controller.stats || !controller.vfx.library) throw new InvalidOperationException("Missing Hound assets.");
            PrefabUtility.SaveAsPrefabAsset(root, HoundPrefab);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}
