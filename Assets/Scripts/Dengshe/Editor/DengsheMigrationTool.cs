using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Thay Dengshe cũ trong TestScene bằng prefab do bộ tài nguyên mới sinh.</summary>
public static class DengsheMigrationTool
{
    const string ScenePath = "Assets/Scenes/TestScene.unity";
    const string PrefabPath = "Assets/Dengshe/Generated/Dengshe.prefab";

    /// <summary>Một lệnh để chuẩn bị ảnh, tạo Animator/VFX/prefab và thay boss cũ.</summary>
    [MenuItem("Tools/Dengshe/0. Replace old Dengshe with new package")]
    static void ReplaceWithNewPackage()
    {
        if (EditorApplication.isPlaying)
        {
            ShowMessage("Hãy thoát Play Mode rồi chạy lại lệnh này.");
            return;
        }

        DengsheSpriteImportSettings.PrepareAllSheets();
        AssetDatabase.Refresh();
        if (!AssetDatabase.IsValidFolder("Assets/Dengshe/Generated"))
            DengsheBuilder.Build();

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (!prefab)
        {
            ShowMessage("Chưa tạo được prefab. Xem Console để sửa lỗi Validate/Build rồi chạy lại.");
            return;
        }

        if (!ReplaceInTestScene(prefab)) return;
        RemoveLegacyAssets();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        ShowMessage("Đã thay Dengshe cũ trong TestScene bằng prefab mới; Player và Ground được giữ nguyên.");
    }

    static bool ReplaceInTestScene(GameObject prefab)
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedAdditively = !scene.IsValid() || !scene.isLoaded;
        if (openedAdditively)
        {
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                ShowMessage("Không tìm thấy Assets/Scenes/TestScene.unity.");
                return false;
            }
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        }

        try
        {
            GameObject[] roots = scene.GetRootGameObjects();
            GameObject player = roots
                .SelectMany(root => root.GetComponentsInChildren<PlayerController>(true))
                .Select(controller => controller.gameObject)
                .FirstOrDefault();
            if (!player)
                player = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Select(t => t.gameObject).FirstOrDefault(go => go.CompareTag("Player"));
            if (!player)
            {
                ShowMessage("TestScene không có Player. Không thay boss để tránh lưu scene sai.");
                return false;
            }

            GameObject oldBoss = roots.FirstOrDefault(root => root.name == "Dengshe");
            float x = oldBoss ? oldBoss.transform.position.x : player.transform.position.x + 8f;
            float floorY = 0f;
            Collider2D floorCollider = roots.SelectMany(root => root.GetComponentsInChildren<Collider2D>(true))
                .FirstOrDefault(c => c.gameObject.name == "Ground" && c.enabled);
            if (floorCollider) floorY = floorCollider.bounds.max.y;
            else
            {
                SpriteRenderer floorSprite = roots.SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
                    .FirstOrDefault(s => s.gameObject.name == "Ground");
                if (floorSprite) floorY = floorSprite.bounds.max.y;
            }

            DengsheDamageable damageable = player.GetComponent<DengsheDamageable>();
            if (!damageable) damageable = Undo.AddComponent<DengsheDamageable>(player);

            GameObject replacement = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            if (!replacement)
            {
                ShowMessage("Không thể tạo instance từ prefab mới.");
                return false;
            }
            Undo.RegisterCreatedObjectUndo(replacement, "Replace Dengshe");
            replacement.name = "Dengshe";
            replacement.transform.SetPositionAndRotation(new Vector3(x, floorY + 1.5f, 0f), Quaternion.identity);
            replacement.transform.localScale = Vector3.one;

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0) SetLayerRecursively(replacement.transform, enemyLayer);
            DengsheAI ai = replacement.GetComponent<DengsheAI>();
            if (ai)
            {
                ai.target = damageable;
                ai.floorY = floorY;
                ai.groundRootY = floorY + 1.5f;
                ai.groundPoint = replacement.transform.Find("GroundPoint");
                PrefabUtility.RecordPrefabInstancePropertyModifications(ai);
            }

            if (oldBoss) Undo.DestroyObjectImmediate(oldBoss);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                ShowMessage("Unity không lưu được TestScene; bản cũ vẫn còn trong thư mục dự phòng.");
                return false;
            }
            return true;
        }
        finally
        {
            if (openedAdditively && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    static void ShowMessage(string message)
    {
        if (Application.isBatchMode) Debug.Log("Dengshe migration: " + message);
        else EditorUtility.DisplayDialog("Dengshe", message, "OK");
    }
    static void SetLayerRecursively(Transform node, int layer)
    {
        node.gameObject.layer = layer;
        for (int i = 0; i < node.childCount; i++) SetLayerRecursively(node.GetChild(i), layer);
    }

    static void RemoveLegacyAssets()
    {
        // Các thư mục này đã được sao lưu ngoài Assets trước khi bắt đầu migration.
        AssetDatabase.DeleteAsset("Assets/Dengshe/Animations");
        AssetDatabase.DeleteAsset("Assets/Dengshe/Prefabs");
        AssetDatabase.DeleteAsset("Assets/Dengshe/SpriteSheets");
    }
}