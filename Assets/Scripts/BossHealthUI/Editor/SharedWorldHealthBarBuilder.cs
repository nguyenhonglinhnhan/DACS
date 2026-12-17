using System;
using BossUI;
using JadeSerpentGame;
using SG;
using UnityEditor;
using UnityEngine;

namespace BossUI.Editor
{
    public static class SharedWorldHealthBarBuilder
    {
        public const string Path = "Assets/BossHealthUI/Generated/WorldHealthBar.prefab";
        const string Jade = "Assets/JadeSerpent/Prefabs/ThanhXa.prefab";
        const string Guardian = "Assets/SerpentGuardian/Generated/SerpentGuardian.prefab";

        [MenuItem("Tools/Boss Health/Share Thanh Xa and Xa Ve health bar")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(Path))
            {
                var root = PrefabUtility.LoadPrefabContents(Jade);
                GameObject bar = null;
                try
                {
                    var original = root.GetComponentInChildren<JadeSerpentHealthUI>(true);
                    if (!original) throw new InvalidOperationException("Thanh Xa health bar is missing.");
                    bar = UnityEngine.Object.Instantiate(original.gameObject);
                    var old = bar.GetComponent<JadeSerpentHealthUI>();
                    var hpMask = old.hpMask;
                    var damageMask = old.damageMask;
                    var energy = old.energy;
                    UnityEngine.Object.DestroyImmediate(old);
                    var shared = bar.AddComponent<SharedWorldHealthBar>();
                    shared.hpMask = hpMask;
                    shared.damageMask = damageMask;
                    shared.energy = energy;
                    bar.name = "WorldHealthBar";
                    bar.transform.localPosition = Vector3.zero;
                    bar.transform.localRotation = Quaternion.identity;
                    bar.transform.localScale = Vector3.one;
                    if (!PrefabUtility.SaveAsPrefabAsset(bar, Path)) throw new InvalidOperationException(Path);
                }
                finally
                {
                    if (bar) UnityEngine.Object.DestroyImmediate(bar);
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            ReplaceJade();
            ReplaceGuardian();
            AssetDatabase.SaveAssets();
        }

        static void ReplaceJade()
        {
            var root = PrefabUtility.LoadPrefabContents(Jade);
            try
            {
                if (root.GetComponentInChildren<SharedWorldHealthBar>(true)) return;
                var old = root.GetComponentInChildren<JadeSerpentHealthUI>(true);
                if (!old) throw new InvalidOperationException("Thanh Xa health bar is missing.");
                var t = old.transform;
                var parent = t.parent;
                var pos = t.localPosition;
                var scale = t.localScale;
                UnityEngine.Object.DestroyImmediate(old.gameObject);
                var shared = InstantiateBar(parent);
                shared.transform.localPosition = pos;
                shared.transform.localScale = scale;
                PrefabUtility.SaveAsPrefabAsset(root, Jade);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void ReplaceGuardian()
        {
            var root = PrefabUtility.LoadPrefabContents(Guardian);
            try
            {
                var ai = root.GetComponent<SerpentGuardianAI>();
                if (!ai) throw new InvalidOperationException("Xa Ve is missing.");
                if (ai.healthBar) return;
                var old = root.GetComponentInChildren<SerpentGuardianHealthBar>(true);
                if (old) UnityEngine.Object.DestroyImmediate(old.transform.parent.gameObject);
                var shared = InstantiateBar(root.transform);
                shared.transform.localPosition = new Vector3(0, 3.9f, 0);
                shared.transform.localScale = Vector3.one * (2.82f / 832f);
                ai.healthBar = shared;
                PrefabUtility.SaveAsPrefabAsset(root, Guardian);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static SharedWorldHealthBar InstantiateBar(Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            if (!prefab) throw new InvalidOperationException(Path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            return instance.GetComponent<SharedWorldHealthBar>();
        }
    }
}
