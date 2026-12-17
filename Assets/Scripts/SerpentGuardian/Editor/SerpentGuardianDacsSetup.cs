using System;
using System.Linq;
using SG;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SerpentGuardianDacsSetup
{
    private const string ScenePath = "Assets/Scenes/TestScene.unity";
    private const string PrefabPath = "Assets/SerpentGuardian/Generated/SerpentGuardian.prefab";

    [MenuItem("Tools/Serpent Guardian/Build and place in TestScene")]
    public static void BuildAndPlace()
    {
        SerpentGuardianSetup.Build();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (!prefab) throw new InvalidOperationException("Serpent Guardian prefab was not generated.");
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects();
        var player = roots.SelectMany(go => go.GetComponentsInChildren<PlayerController>(true)).Single();
        var bridge = player.GetComponent<SGPlayerBridge>();
        if (!bridge) bridge = player.gameObject.AddComponent<SGPlayerBridge>();
        var serialized = new SerializedObject(bridge);
        serialized.FindProperty("useDemoHealth").boolValue = false;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        if (!player.GetComponent<SGDacsPlayerAdapter>()) player.gameObject.AddComponent<SGDacsPlayerAdapter>();

        var existing = roots.SelectMany(go => go.GetComponentsInChildren<SerpentGuardianAI>(true)).FirstOrDefault();
        if (!existing)
        {
            var ground = roots.Single(go => go.name == "Ground").GetComponent<Collider2D>();
            var floor = ground.bounds;
            var obstacles = roots.Where(go => go.activeInHierarchy && go.name != "Ground")
                .SelectMany(go => go.GetComponentsInChildren<Collider2D>())
                .Where(collider => collider.enabled && !collider.isTrigger).ToArray();
            var capsule = prefab.GetComponent<CapsuleCollider2D>();
            float y = floor.max.y + capsule.size.y * .5f - capsule.offset.y + .015f;
            float x = 0f;
            bool found = false;
            foreach (float candidate in new[] { 12f, -12f, 16f, -16f, 8f, -8f, 20f, -20f })
            {
                var body = new Bounds(new Vector3(candidate + capsule.offset.x, y + capsule.offset.y, 0f),
                    new Vector3(capsule.size.x + .4f, capsule.size.y + .2f, 2f));
                if (body.min.x <= floor.min.x || body.max.x >= floor.max.x ||
                    obstacles.Any(collider => collider.bounds.Intersects(body))) continue;
                x = candidate;
                found = true;
                break;
            }
            if (!found) throw new InvalidOperationException("No free space for Serpent Guardian in TestScene.");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = "XaVe_SerpentGuardian";
            instance.transform.position = new Vector3(x, y, 0f);
            Debug.Log($"Serpent Guardian placed at {instance.transform.position}.");
        }
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Unable to save TestScene.");
        AssetDatabase.SaveAssets();
    }
}
