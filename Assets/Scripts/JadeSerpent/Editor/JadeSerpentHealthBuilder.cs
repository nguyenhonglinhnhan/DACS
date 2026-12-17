using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace JadeSerpentGame.Editor
{
    public static class JadeSerpentHealthBuilder
    {
        private const string Actor = JadeSerpentCombatBuilder.Actor;
        private const string Images = JadeSerpentCombatBuilder.Root + "/UI/Sprites/";
        private static readonly Vector2 CanvasSize = new Vector2(832, 192);
        private static readonly Vector2 TopLeft = new Vector2(0, 1);
        private static readonly Vector2 Corner = new Vector2(130, -97);

        [MenuItem("Tools/Thanh Xà/05 - Gắn máu và phản ứng")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Hãy thoát Play Mode.");
            JadeSerpentCombatBuilder.Verify();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Actor);
            if (prefab.GetComponentInChildren<BossUI.SharedWorldHealthBar>(true))
            {
                Verify();
                return;
            }
            if (prefab.GetComponentInChildren<JadeSerpentHealthUI>(true))
            {
                Verify();
                return;
            }
            var frame = Load("01_HealthBar_Frame");
            var back = Load("02_HealthBar_Background");
            var fill = Load("03_HealthBar_Fill");
            var delay = Load("04_HealthBar_DamageDelay");
            var energy = Load("05_HealthBar_Energy");

            // Chỉ mở nội dung prefab. Không chạm vào scene đang chỉnh sửa.
            var root = PrefabUtility.LoadPrefabContents(Actor);
            try
            {
                var rig = root.GetComponent<JadeSerpentRig>();
                if (!rig.healthAnchor || rig.healthAnchor.parent != root.transform || rig.healthAnchor.Find("HealthBar"))
                    throw new InvalidDataException("Kiểm tra HealthAnchor trên Thanh Xà.");
                if (!root.TryGetComponent<JadeSerpentHealth>(out var hp))
                    hp = root.AddComponent<JadeSerpentHealth>();

                var bar = Node(rig.healthAnchor, "HealthBar", CanvasSize, Vector2.one * .5f, Vector2.zero);
                bar.localScale = Vector3.one * (2.8f / CanvasSize.x);
                var canvas = bar.gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.sortingLayerName = "UI";
                canvas.sortingOrder = 10;
                var group = bar.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                group.blocksRaycasts = false;
                group.interactable = false;

                Picture(bar, "Background", back);
                var damageMask = Mask(bar, "DamageMask");
                Picture(damageMask, "DamageDelay", delay, true);
                var hpMask = Mask(bar, "HPMask");
                Picture(hpMask, "Fill", fill, true);
                var glow = Picture(hpMask, "Energy", energy, true);
                glow.color = new Color(1, 1, 1, .6f);
                Picture(bar, "Frame", frame);
                var ui = bar.gameObject.AddComponent<JadeSerpentHealthUI>();
                ui.health = hp;
                ui.ai = root.GetComponent<JadeSerpentAI>();
                ui.hpMask = hpMask;
                ui.damageMask = damageMask;
                ui.energy = glow;
                if (!PrefabUtility.SaveAsPrefabAsset(root, Actor)) throw new IOException(Actor);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            Verify();
        }

        private static Sprite Load(string name)
        {
            string path = Images + name + ".png";
            var settings = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!settings) throw new FileNotFoundException(path);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteImportMode = SpriteImportMode.Single;
            settings.spritePixelsPerUnit = 100;
            settings.alphaIsTransparency = true;
            settings.mipmapEnabled = false;
            settings.wrapMode = TextureWrapMode.Clamp;
            settings.filterMode = FilterMode.Bilinear;
            settings.textureCompression = TextureImporterCompression.Uncompressed;
            settings.npotScale = TextureImporterNPOTScale.None;
            settings.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite || sprite.rect.size != CanvasSize) throw new InvalidDataException(path);
            return sprite;
        }

        private static RectTransform Node(Transform parent, string name, Vector2 size, Vector2 anchor, Vector2 pos)
        {
            var go = EditorUtility.CreateGameObjectWithHideFlags(name, HideFlags.DontSaveInEditor, typeof(RectTransform));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, parent.gameObject.scene);
            go.hideFlags = HideFlags.None;
            go.layer = LayerMask.NameToLayer("UI");
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = pos;
            return rect;
        }

        private static RectTransform Mask(Transform parent, string name)
        {
            var rect = Node(parent, name, new Vector2(JadeSerpentHealthUI.FullWidth, 43), TopLeft, Corner);
            rect.gameObject.AddComponent<RectMask2D>();
            return rect;
        }

        private static Image Picture(Transform parent, string name, Sprite sprite, bool masked = false)
        {
            var rect = Node(parent, name, CanvasSize, masked ? TopLeft : Vector2.one * .5f, masked ? -Corner : Vector2.zero);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            image.type = Image.Type.Simple;
            return image;
        }

        public static void Verify()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(Actor);
            var shared = root.GetComponentInChildren<BossUI.SharedWorldHealthBar>(true);
            if (shared)
            {
                if (!shared.hpMask || !shared.damageMask || !shared.energy ||
                    !shared.GetComponent<Canvas>() || !root.GetComponent<JadeSerpentHealth>())
                    throw new InvalidDataException("Thiếu liên kết thanh máu chung.");
                return;
            }
            var rig = root.GetComponent<JadeSerpentRig>();
            var ui = root.GetComponentInChildren<JadeSerpentHealthUI>(true);
            if (!ui || !ui.health || ui.health.gameObject != root || !ui.ai || ui.ai.gameObject != root ||
                ui.transform.parent != rig.healthAnchor || !ui.hpMask || !ui.damageMask || !ui.energy ||
                ui.GetComponent<Canvas>().renderMode != RenderMode.WorldSpace ||
                ui.GetComponent<Canvas>().sortingLayerName != "UI" || ui.GetComponent<CanvasGroup>().blocksRaycasts)
                throw new InvalidDataException("Thiếu liên kết thanh máu Thanh Xà.");
            foreach (var mask in new[] { ui.hpMask, ui.damageMask })
                if (!mask.GetComponent<RectMask2D>() || mask.sizeDelta != new Vector2(630, 43) ||
                    mask.anchoredPosition != Corner || mask.pivot != TopLeft)
                    throw new InvalidDataException(mask.name);
            var images = ui.GetComponentsInChildren<Image>(true);
            if (images.Length != 5) throw new InvalidDataException("Thanh máu cần 5 lớp ảnh.");
            foreach (var image in images)
                if (!image.sprite || image.raycastTarget || image.rectTransform.sizeDelta != CanvasSize)
                    throw new InvalidDataException(image.name);
            Debug.Log($"Thanh Xà HP OK | {rig.config.maxHP} HP | giảm {rig.config.damageReduction:P0} | 5 ảnh và 2 mặt nạ");
        }
    }
}
