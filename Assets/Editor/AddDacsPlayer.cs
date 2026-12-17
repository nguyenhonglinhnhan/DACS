using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MapTools
{
    [InitializeOnLoad]
    public static class AddDacsPlayer
    {
        private const string SessionKey = "DACS_AddedPlayerToAll3Maps_v5";

        static AddDacsPlayer()
        {
            EditorApplication.delayCall += RunOnceOnLoad;
        }

        private static void RunOnceOnLoad()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool(SessionKey, false)) return;
            SessionState.SetBool(SessionKey, true);
            AddPlayerToAll3Maps();
        }

        [MenuItem("Tools/Add DACS Player To All 3 Maps")]
        public static void AddPlayerToAll3Maps()
        {
            string prevScenePath = EditorSceneManager.GetActiveScene().path;
            string srcPath = System.IO.File.Exists("Assets/_Recovery/0 (2).unity")
                ? "Assets/_Recovery/0 (2).unity"
                : "Assets/Scenes/SampleScene.unity";

            Scene srcScene = EditorSceneManager.OpenScene(srcPath, OpenSceneMode.Additive);
            GameObject srcPlayer = null;
            foreach (GameObject root in srcScene.GetRootGameObjects())
            {
                if (root.name == "Player") { srcPlayer = root; break; }
            }

            if (srcPlayer == null)
            {
                EditorSceneManager.CloseScene(srcScene, true);
                Debug.LogWarning("[AddDacsPlayer] Player not found in " + srcPath);
                return;
            }

            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");

            string prefabPath = "Assets/Prefabs/DACS_Player.prefab";
            GameObject playerPrefab = PrefabUtility.SaveAsPrefabAsset(srcPlayer, prefabPath);
            EditorSceneManager.CloseScene(srcScene, true);

            string[] targetMaps = {
                "Assets/Scenes/Map2.unity",
                "Assets/Scenes/MapLua.unity",
                "Assets/Scenes/MapBang.unity"
            };

            foreach (string mapPath in targetMaps)
            {
                if (!System.IO.File.Exists(mapPath)) continue;
                Scene mapScene = EditorSceneManager.OpenScene(mapPath, OpenSceneMode.Single);

                GameObject oldTest = GameObject.Find("Player_Test");
                if (oldTest != null) Object.DestroyImmediate(oldTest);
                GameObject oldPlayer = GameObject.Find("Player");
                if (oldPlayer != null) Object.DestroyImmediate(oldPlayer);

                GameObject copy = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, mapScene);
                copy.name = "Player";
                copy.transform.position = new Vector3(1.5f, 3.0f, 0f);

                if (Camera.main != null)
                {
                    var camFollow = Camera.main.GetComponent("CameraFollow2D");
                    if (camFollow == null)
                    {
                        var type = System.Type.GetType("CameraFollow2D, Assembly-CSharp");
                        if (type != null) camFollow = Camera.main.gameObject.AddComponent(type);
                    }
                    if (camFollow != null)
                    {
                        var so = new SerializedObject(camFollow);
                        var targetProp = so.FindProperty("target");
                        if (targetProp != null) targetProp.objectReferenceValue = copy.transform;
                        var followYProp = so.FindProperty("followY");
                        if (followYProp != null) followYProp.boolValue = true;
                        var maxXProp = so.FindProperty("maxCamX");
                        if (maxXProp != null && maxXProp.floatValue < 120f) maxXProp.floatValue = 160f;
                        so.ApplyModifiedProperties();
                    }
                }

                // Ensure all Ground-tagged objects and EdgeColliders in the map are on Layer 9 (DACS Player groundLayer = 512)
                int dacsGroundLayer = LayerMask.NameToLayer("Ground");
                if (dacsGroundLayer < 0) dacsGroundLayer = 9;
                foreach (var ec in Object.FindObjectsByType<EdgeCollider2D>(FindObjectsSortMode.None))
                {
                    ec.gameObject.layer = dacsGroundLayer;
                }
                foreach (var tc in Object.FindObjectsByType<UnityEngine.Tilemaps.TilemapCollider2D>(FindObjectsSortMode.None))
                {
                    if (!tc.isTrigger) tc.gameObject.layer = dacsGroundLayer;
                }

                EditorSceneManager.MarkSceneDirty(mapScene);
                EditorSceneManager.SaveScene(mapScene);
            }

            if (!string.IsNullOrEmpty(prevScenePath) && System.IO.File.Exists(prevScenePath))
            {
                EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }
            Debug.Log("[AddDacsPlayer] Added DACS Player to Map2, MapLua, and MapBang!");
        }

        [MenuItem("Tools/Scale MapLua Background x3")]
        public static void ScaleMapLuaBackgroundX3()
        {
            GameObject bgRoot = GameObject.Find("Background_Volcano");
            if (bgRoot == null)
            {
                Debug.LogWarning("[AddDacsPlayer] Open MapLua first (Background_Volcano not found).");
                return;
            }
            bgRoot.transform.localScale = new Vector3(3f, 3f, 1f);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[AddDacsPlayer] Scaled Background_Volcano to (3, 3, 1).");
        }

        [MenuItem("Tools/Add Lava Step Up To MapLua")]
        public static void AddLavaStepUpToMapLua()
        {
            string path = "Assets/sprites/LavaBridge/lava_extra_3.png";
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            if (sp == null) return;

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0) groundLayer = 9;
            PhysicsMaterial2D zeroFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Physics/GroundZeroFriction.physicsMaterial2D");

            var go = new GameObject("LavaStepUp_Ground");
            go.layer = groundLayer;
            try { go.tag = "Ground"; } catch { }
            go.transform.position = new Vector3(30f, 1.0f, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = 1;

            var edge = go.AddComponent<EdgeCollider2D>();
            edge.edgeRadius = 0.05f;
            if (zeroFriction != null) edge.sharedMaterial = zeroFriction;

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[AddDacsPlayer] Added LavaStepUp_Ground (transparent) to active map.");
        }

        [MenuItem("Tools/Fix Ground Colliders In Active Map")]
        public static void FixGroundCollidersInActiveMap()
        {
            PhysicsMaterial2D zeroFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Physics/GroundZeroFriction.physicsMaterial2D");
            int dacsGroundLayer = LayerMask.NameToLayer("Ground");
            if (dacsGroundLayer < 0) dacsGroundLayer = 9;

            var pts = new System.Collections.Generic.List<Vector2>();
            int count = 0;
            foreach (var ec in Object.FindObjectsByType<EdgeCollider2D>(FindObjectsSortMode.None))
            {
                ec.gameObject.layer = dacsGroundLayer;
                if (zeroFriction != null) ec.sharedMaterial = zeroFriction;

                ec.GetPoints(pts);
                if (pts.Count <= 2)
                {
                    var sr = ec.GetComponent<SpriteRenderer>();
                    if (sr != null && sr.sprite != null)
                    {
                        float hw = sr.sprite.bounds.size.x * 0.5f;
                        float topY = sr.sprite.bounds.size.y * 0.35f;
                        pts.Clear();
                        pts.Add(new Vector2(-hw, topY));
                        pts.Add(new Vector2(0f, topY));
                        pts.Add(new Vector2(hw, topY));
                        ec.SetPoints(pts);
                    }
                }
                else if (pts.Count >= 3)
                {
                    for (int pass = 0; pass < 3; pass++)
                    {
                        for (int i = 1; i < pts.Count; i++)
                        {
                            float dx = Mathf.Max(0.05f, Mathf.Abs(pts[i].x - pts[i - 1].x));
                            float maxDy = dx * 0.75f;
                            float dy = pts[i].y - pts[i - 1].y;
                            if (dy > maxDy) pts[i] = new Vector2(pts[i].x, pts[i - 1].y + maxDy);
                            else if (dy < -maxDy) pts[i] = new Vector2(pts[i].x, pts[i - 1].y - maxDy);
                        }
                    }
                    ec.SetPoints(pts);
                }
                count++;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log($"[AddDacsPlayer] Smoothed and fixed {count} EdgeCollider2D(s) in {EditorSceneManager.GetActiveScene().name}.");
        }
    }
}
