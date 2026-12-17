using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SharedBossHUD
{
    public static class BossHealthUIBuilder
    {
        const string Root = "Assets/BossHealthUI";
        const string Generated = Root + "/Generated";
        const string Prefab = Generated + "/BossHealthUI.prefab";
        const int W = 2172, H = 724;

        [MenuItem("Tools/Boss Health UI/1 Generate Prefab")]
        public static void Generate()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Prefab))
            {
                Debug.LogWarning("Prefab already exists. Keep it, or back it up and delete it before regeneration.");
                return;
            }
            GameObject go = null;
            try
            {
                var skins = new[] {
                    Load(BossKind.Dengshe, new Rect(374,351,1587,88)),
                    Load(BossKind.Taotie, new Rect(414,364,1592,105)),
                    Load(BossKind.KunPeng, new Rect(343,348,1668,107))
                };
                if (!AssetDatabase.IsValidFolder(Generated))
                    AssetDatabase.CreateFolder(Root, "Generated");

                go = new GameObject("BossHealthUI", typeof(RectTransform), typeof(Canvas),
                    typeof(CanvasScaler), typeof(BossHealthUI));
                var canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 50;
                var scaler = go.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920,1080);
                // Match width để thanh máu không vượt chiều ngang khi đổi tỷ lệ màn hình.
                scaler.matchWidthOrHeight = 0;

                RectTransform art = RectChild(go.transform, "Art", W, H);
                art.anchorMin = art.anchorMax = new Vector2(.5f,0);
                art.pivot = new Vector2(.5f,0);
                art.anchoredPosition = new Vector2(0,18);
                art.localScale = new Vector3(.46f,.46f,1);
                CanvasGroup group = art.gameObject.AddComponent<CanvasGroup>();
                group.interactable = false; group.blocksRaycasts = false;
                Image bg = Layer(art,"Background",skins[0].background);
                RectTransform chipMask = RectChild(art,"DamageMask",W,H);
                chipMask.gameObject.AddComponent<RectMask2D>();
                Image chip = Layer(chipMask,"DamageDelay",skins[0].damageDelay);
                RectTransform hpMask = RectChild(art,"HPMask",W,H);
                hpMask.gameObject.AddComponent<RectMask2D>();
                Image fill = Layer(hpMask,"HPFill",skins[0].fill);
                Image shape = Layer(hpMask,"EnergyShape",skins[0].fill);
                shape.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                Image energy = Layer(shape.rectTransform,"Energy",skins[0].energy);
                Image frame = Layer(art,"Frame",skins[0].frame);
                Image icon = Layer(art,"BossIcon",skins[0].icon);
                Image title = Layer(art,"BossNameplate",skins[0].nameplate);
                go.GetComponent<BossHealthUI>().Configure(skins,group,hpMask,chipMask,bg,chip,fill,
                    shape,energy,frame,icon,title);
                // Prefab lưu sẵn Art ẩn; khi Play, script tự mở lúc có trận.
                art.gameObject.SetActive(false);
                var prefab = PrefabUtility.SaveAsPrefabAsset(go, Prefab);
                if (!prefab) throw new Exception("Could not save prefab.");
                AssetDatabase.SaveAssets();
                Selection.activeObject = prefab;
                Debug.Log("Created " + Prefab);
            }
            catch (Exception e) { Debug.LogError("BossHealthUI builder: " + e.Message); }
            finally { if (go) UnityEngine.Object.DestroyImmediate(go); }
        }

        static BossHealthSkin Load(BossKind kind, Rect rect)
        {
            string folder = Root + "/Sprites/" + kind + "/";
            return new BossHealthSkin {
                kind = kind, barRect = rect,
                frame = Import(folder+"01_HealthBar_Frame.png"),
                background = Import(folder+"02_HealthBar_Background.png"),
                fill = Import(folder+"03_HealthBar_Fill.png"),
                damageDelay = Import(folder+"04_HealthBar_DamageDelay.png"),
                energy = Import(folder+"05_HealthBar_Energy.png"),
                icon = Import(folder+"06_BossIcon.png"),
                nameplate = Import(folder+"07_BossNameplate.png")
            };
        }
        static Sprite Import(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) throw new Exception("Missing PNG: " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.crunchedCompression = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite || Mathf.RoundToInt(sprite.rect.width) != W || Mathf.RoundToInt(sprite.rect.height) != H)
                throw new Exception("Wrong dimensions; check platform override: " + path);
            return sprite;
        }
        static RectTransform RectChild(Transform parent, string name, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.anchorMin = rect.anchorMax = new Vector2(0,1);
            rect.pivot = new Vector2(0,1);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(w,h);
            return rect;
        }
        static Image Layer(Transform parent, string name, Sprite sprite)
        {
            var image = RectChild(parent,name,W,H).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.useSpriteMesh = false;
            image.raycastTarget = false;
            return image;
        }
        [MenuItem("Tools/Boss Health UI/2 Add HUD to Scene")]
        public static void AddToScene()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            if (!prefab) { Debug.LogError("Generate Prefab first."); return; }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance,"Add Boss HUD");
            Selection.activeGameObject = instance;
        }
        [MenuItem("Tools/Boss Health UI/3 Add Demo to Scene")]
        public static void AddDemo()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            if (!prefab) { Debug.LogError("Generate Prefab first."); return; }
            var hud = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(hud,"Add Demo HUD");
            var demoRoot = new GameObject("BossHealthUI_DemoSources");
            Undo.RegisterCreatedObjectUndo(demoRoot,"Add demo sources");
            var sources = new BossHealthSource[3];
            for (int i=0;i<3;i++)
            {
                var obj = new GameObject(((BossKind)i).ToString()+"_Demo");
                obj.transform.SetParent(demoRoot.transform,false);
                var relay = obj.AddComponent<BossHealthRelay>();
                relay.SetKind((BossKind)i);
                float max = i==0 ? 1000 : i==1 ? 12000 : 500;
                relay.SetHealth(max,max);
                sources[i] = relay;
            }
            var ui = hud.GetComponent<BossHealthUI>();
            ui.SetSources(sources);
            PrefabUtility.RecordPrefabInstancePropertyModifications(ui);
            EditorUtility.SetDirty(ui);
            Selection.activeGameObject = demoRoot;
            Debug.Log("Play, select a Demo source, use component context menu Demo/Begin Encounter.");
        }
    }
}
