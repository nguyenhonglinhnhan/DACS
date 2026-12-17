using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JadeSerpentGame.Editor
{
    public static class JadeSerpentCombatBuilder
    {
        internal const string Root = "Assets/JadeSerpent";
        internal const string Actor = Root + "/Prefabs/ThanhXa.prefab";
        internal const string Effect = Root + "/Prefabs/ThanhXaVFX.prefab";

        [MenuItem("Tools/Thanh Xà/04 - Gắn AI chiến đấu")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Chỉ tạo prefab ở chế độ chỉnh sửa.");
            JadeSerpentPrefabBuilder.Verify();
            if (!File.Exists(Effect)) BuildEffect();
            var effect = AssetDatabase.LoadAssetAtPath<GameObject>(Effect).GetComponent<Animator>();
            if (!effect) throw new InvalidDataException(Effect);
            // Chỉnh chính prefab trong ngữ cảnh riêng, giữ GUID và các tham chiếu gốc.
            var root = PrefabUtility.LoadPrefabContents(Actor);
            try
            {
                bool changed = false;
                if (!root.TryGetComponent<JadeSerpentAI>(out _))
                {
                    root.AddComponent<JadeSerpentAI>();
                    changed = true;
                }
                var combat = root.GetComponent<JadeSerpentCombat>();
                if (!combat.EffectPrefab)
                {
                    var so = new SerializedObject(combat);
                    so.FindProperty("effectPrefab").objectReferenceValue = effect;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }
                if (changed && !PrefabUtility.SaveAsPrefabAsset(root, Actor))
                    throw new IOException("Không thể lưu " + Actor);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Verify();
        }

        private static void BuildEffect()
        {
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Root + "/Animations/JadeSerpent_VFX.controller");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            if (!controller || !mat) throw new InvalidDataException("Thiếu controller hiệu ứng hoặc vật liệu.");
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var go = EditorUtility.CreateGameObjectWithHideFlags("ThanhXaVFX", HideFlags.DontSaveInEditor);
                SceneManager.MoveGameObjectToScene(go, scene);
                go.hideFlags = HideFlags.None;
                go.layer = LayerMask.NameToLayer("Effect");
                var sprite = go.AddComponent<SpriteRenderer>();
                sprite.sharedMaterial = mat;
                sprite.sortingLayerName = "Effect";
                sprite.sortingOrder = 7;
                var animator = go.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.applyRootMotion = false;
                if (!PrefabUtility.SaveAsPrefabAsset(go, Effect)) throw new IOException(Effect);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [MenuItem("Tools/Thanh Xà/Kiểm tra quyết định chiến đấu")]
        public static void Verify()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(Actor);
            var rig = root.GetComponent<JadeSerpentRig>();
            var combat = root.GetComponent<JadeSerpentCombat>();
            if (!rig || !combat || !root.GetComponent<JadeSerpentMovement>() ||
                root.GetComponents<JadeSerpentAI>().Length != 1 || !combat.EffectPrefab ||
                !combat.EffectPrefab.runtimeAnimatorController ||
                AssetDatabase.GetAssetPath(combat.EffectPrefab) != Effect ||
                !combat.EffectPrefab.GetComponent<SpriteRenderer>())
                throw new InvalidDataException("Thiếu liên kết AI hoặc VFX trên Thanh Xà.");

            int checks = 0;
            void Case(float d, JadeAction expected, bool poison = true, bool safe = true, bool bite = true, bool clear = true)
            {
                var result = JadeSerpentAI.Choose(rig, d, bite, poison, clear, safe);
                if (result != expected)
                    throw new InvalidDataException($"Thanh Xà {d} → {result}, cần {expected}");
                checks++;
            }

            var c = rig.config;
            Case(c.detectRange + .01f, JadeAction.Wait);
            Case(c.detectRange, JadeAction.Crawl);
            Case(c.poisonRange + .01f, JadeAction.Crawl);
            Case(c.poisonRange, JadeAction.Projectile);
            Case(c.poisonMinRange, JadeAction.Projectile);
            Case(c.poisonMinRange - .01f, JadeAction.Crawl);
            Case(c.biteRange, JadeAction.Bite);
            Case(c.biteRange, JadeAction.Wait, bite: false);
            Case(c.biteRange + .01f, JadeAction.Crawl);
            Case(c.dashMinRange, JadeAction.Dash, poison: false);
            Case(c.dashMaxRange, JadeAction.Dash, poison: false);
            Case(c.dashMaxRange + .01f, JadeAction.Crawl, poison: false);
            Case(c.dashMinRange - .01f, JadeAction.Crawl, poison: false);
            Case(3.5f, JadeAction.Crawl, poison: false, safe: false);
            Case(3.5f, JadeAction.Projectile);
            Case(3.5f, JadeAction.Crawl, clear: false);
            Debug.Log($"Thanh Xà AI OK | {checks} quyết định | prefab và VFX đã liên kết");
        }
    }
}
