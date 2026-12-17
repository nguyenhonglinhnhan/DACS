using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JadeSerpentGame.Editor
{
    // Không tự mở, lưu hay thay scene khi Unity biên dịch.
    public static class JadeSerpentSceneBuilder
    {
        internal const string ScenePath = "Assets/Scenes/TestScene.unity";

        [MenuItem("Tools/Thanh Xà/06 - Đặt Thanh Xà vào TestScene")]
        public static void Place()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath ||
                PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("Mở TestScene trong Edit Mode trước.");
            JadeSerpentHealthBuilder.Verify();
            var roots = scene.GetRootGameObjects();
            var placed = roots.SelectMany(go => go.GetComponentsInChildren<JadeSerpentAI>(true)).ToArray();
            if (placed.Length > 0)
            {
                Selection.activeGameObject = placed[0].gameObject;
                Debug.Log("Thanh Xà đã có trong TestScene, không tạo thêm bản sao.");
                return;
            }

            var ground = roots.Single(r => r.name == "Ground").GetComponent<BoxCollider2D>();
            var player = roots.Single(r => r.GetComponent<PlayerController>());
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(JadeSerpentCombatBuilder.Actor);
            var box = prefab.GetComponent<JadeSerpentRig>().body;
            Physics2D.SyncTransforms();
            var floor = ground.bounds;
            float y = floor.max.y + .015f + box.size.y * .5f - box.offset.y;
            var candidates = new[] { player.transform.position.x + 1.94f, 4.35f, -10.5f, 10.5f };
            var obstacles = roots.Where(r => r.activeInHierarchy && r != ground)
                .SelectMany(r => r.GetComponentsInChildren<Collider2D>())
                .Where(c => c.enabled && !c.isTrigger).ToArray();

            // Giữ khoảng trống riêng trên sàn. Không dịch chuyển Player hay các quái cũ.
            bool Free(float x)
            {
                var area = new Bounds(new Vector3(x + box.offset.x, y + box.offset.y, 0f),
                    new Vector3(box.size.x + .3f, box.size.y, 2f));
                return area.min.x > floor.min.x && area.max.x < floor.max.x &&
                       !obstacles.Any(c => c.bounds.Intersects(area));
            }
            int index = Array.FindIndex(candidates, Free);
            if (index < 0) throw new InvalidOperationException("Không tìm thấy vị trí trống trên Ground.");
            if (scene.isDirty)
            {
                // Bản sao giữ cả những thay đổi trước khi thêm Thanh Xà. Scene gốc vẫn mở.
                string path = AssetDatabase.GenerateUniqueAssetPath(
                    JadeSerpentCombatBuilder.Root + "/Editor/Tests/TestScene_BeforeThanhXa.unity");
                if (!EditorSceneManager.SaveScene(scene, path, true)) throw new IOException(path);
                Debug.Log("Thanh Xà | Bản sao trước khi đặt " + path);
            }

            var actor = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Undo.RegisterCreatedObjectUndo(actor, "Thêm Thanh Xà");
            actor.transform.position = new Vector3(candidates[index], y, 0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(actor.transform);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = actor;
            Debug.Log($"Thanh Xà SCENE | vị trí {actor.transform.position:F3} | mặt sàn {floor.max.y:F3} | " +
                      string.Join(", ", roots.Select(r => r.name)));
        }
    }
}
