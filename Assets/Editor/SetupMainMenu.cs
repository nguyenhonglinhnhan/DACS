using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MapTools
{
    public static class SetupMainMenu
    {
        [MenuItem("Tools/Setup Tam Gioi Main Menu")]
        public static void BuildMainMenu()
        {
            string bgPath = "Assets/sprites/UI/main_menu_bg.jpg";
            var ti = AssetImporter.GetAtPath(bgPath) as TextureImporter;
            if (ti != null && ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.SaveAndReimport();
            }

            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(bgPath);
            if (bgSprite == null)
            {
                Debug.LogError("[SetupMainMenu] main_menu_bg.jpg not found!");
                return;
            }

            // Add MainMenu + 3 maps to Build Settings so SceneManager.LoadScene works
            string[] scenePaths = {
                "Assets/Scenes/MainMenu.unity",
                "Assets/Scenes/Map2.unity",
                "Assets/Scenes/MapBang.unity",
                "Assets/Scenes/MapLua.unity"
            };
            var buildScenes = new List<EditorBuildSettingsScene>();
            foreach (string sp in scenePaths)
            {
                if (System.IO.File.Exists(sp))
                    buildScenes.Add(new EditorBuildSettingsScene(sp, true));
            }
            EditorBuildSettings.scenes = buildScenes.ToArray();

            var menuScene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);

            // Clear old Canvas if present
            GameObject oldCanvas = GameObject.Find("MainMenuCanvas");
            if (oldCanvas != null) Object.DestroyImmediate(oldCanvas);

            GameObject canvasGo = new GameObject("MainMenuCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var controller = canvasGo.AddComponent<MainMenuController>();

            // Fullscreen Background Image
            GameObject bgGo = new GameObject("MenuBackground");
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bgRect = bgGo.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = bgSprite;
            bgImg.preserveAspect = false;

            var fitter = bgGo.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = bgSprite.rect.width / bgSprite.rect.height;

            // Create 3 invisible clickable buttons as children of MenuBackground so they always match the painted buttons
            CreateHotspotButton(bgGo.transform, "Btn_TiepTuc", new Vector2(0.188f, 0.555f), new Vector2(360f, 68f), controller.ContinueGame);
            CreateHotspotButton(bgGo.transform, "Btn_BatDauHanhTrinh", new Vector2(0.188f, 0.455f), new Vector2(400f, 76f), controller.StartJourney);
            CreateHotspotButton(bgGo.transform, "Btn_ThoatGame", new Vector2(0.188f, 0.355f), new Vector2(360f, 68f), controller.QuitGame);

            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<StandaloneInputModule>();
            }

            EditorSceneManager.MarkSceneDirty(menuScene);
            EditorSceneManager.SaveScene(menuScene);
            Debug.Log("[SetupMainMenu] MainMenu configured with 3 buttons (Tiep Tuc, Bat Dau Hanh Trinh, Thoat Game) and Build Settings updated!");
        }

        private static void CreateHotspotButton(Transform parent, string name, Vector2 anchorPos, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorPos;
            rt.anchorMax = anchorPos;
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;

            var img = go.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0f); // Transparent overlay over painted button

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            UnityEventTools.AddPersistentListener(btn.onClick, action);
        }

        [MenuItem("Tools/Add Portal Gate To All 3 Maps")]
        public static void AddPortalGateToAll3Maps()
        {
            string pPath = "Assets/sprites/UI/portal_gate.png";
            var ti = AssetImporter.GetAtPath(pPath) as TextureImporter;
            if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.spritePixelsToUnits != 128f))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsToUnits = 128f;
                ti.SaveAndReimport();
            }

            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(pPath);
            if (sp == null)
            {
                Debug.LogWarning("[SetupMainMenu] portal_gate.png not found!");
                return;
            }

            string prev = EditorSceneManager.GetActiveScene().path;
            string[] maps = { "Assets/Scenes/Map2.unity", "Assets/Scenes/MapBang.unity", "Assets/Scenes/MapLua.unity" };
            string[] nextMaps = { "MapBang", "MapLua", "GameWin" };
            for (int i = 0; i < maps.Length; i++)
            {
                string m = maps[i];
                if (!System.IO.File.Exists(m)) continue;
                var sc = EditorSceneManager.OpenScene(m, OpenSceneMode.Single);
                GameObject go = GameObject.Find("Portal_Gate");
                if (go == null)
                {
                    go = new GameObject("Portal_Gate");
                    go.transform.position = new Vector3(10f, 1.5f, 0f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = sp;
                    sr.sortingOrder = 12;
                    var col = go.AddComponent<BoxCollider2D>();
                    col.isTrigger = true;
                }
                else
                {
                    var sr = go.GetComponent<SpriteRenderer>();
                    if (sr != null) sr.sortingOrder = 12;
                }

                var portal = go.GetComponent<PortalTransition>();
                if (portal == null) portal = go.AddComponent<PortalTransition>();
                var so = new SerializedObject(portal);
                var prop = so.FindProperty("nextSceneName");
                if (prop != null)
                {
                    prop.stringValue = nextMaps[i];
                    so.ApplyModifiedProperties();
                }

                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc);
            }
            if (!string.IsNullOrEmpty(prev) && System.IO.File.Exists(prev))
                EditorSceneManager.OpenScene(prev, OpenSceneMode.Single);
            Debug.Log("[SetupMainMenu] Added Portal_Gate to Map2, MapBang, and MapLua!");
        }

        [MenuItem("Tools/Setup Game Win Scene")]
        public static void BuildGameWinScene()
        {
            string bgPath = "Assets/sprites/UI/game_win_bg.jpg";
            var ti = AssetImporter.GetAtPath(bgPath) as TextureImporter;
            if (ti != null && ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.SaveAndReimport();
            }

            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(bgPath);
            if (bgSprite == null)
            {
                Debug.LogError("[SetupMainMenu] game_win_bg.jpg not found!");
                return;
            }

            var winScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            GameObject canvasGo = new GameObject("GameWinCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var controller = canvasGo.AddComponent<MainMenuController>();

            GameObject bgGo = new GameObject("WinBackground");
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bgRect = bgGo.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = bgSprite;
            bgImg.preserveAspect = false;

            var fitter = bgGo.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = bgSprite.rect.width / bgSprite.rect.height;

            // 3 centered buttons over the Game Win image
            CreateHotspotButton(bgGo.transform, "Btn_ChoiLai", new Vector2(0.515f, 0.352f), new Vector2(460f, 82f), controller.StartJourney);
            CreateHotspotButton(bgGo.transform, "Btn_VeMenuChinh", new Vector2(0.515f, 0.258f), new Vector2(440f, 76f), controller.GoToMainMenu);
            CreateHotspotButton(bgGo.transform, "Btn_ThoatGame", new Vector2(0.515f, 0.168f), new Vector2(440f, 76f), controller.QuitGame);

            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<StandaloneInputModule>();
            }

            string winPath = "Assets/Scenes/GameWin.unity";
            EditorSceneManager.SaveScene(winScene, winPath);

            // Ensure GameWin is in Build Settings
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == winPath))
            {
                list.Add(new EditorBuildSettingsScene(winPath, true));
                EditorBuildSettings.scenes = list.ToArray();
            }
            Debug.Log("[SetupMainMenu] Created GameWin.unity with 3 buttons (Choi Lai, Ve Menu Chinh, Thoat Game)!");
        }

        [MenuItem("Tools/Setup Global Background Music")]
        public static void SetupGlobalBgm()
        {
            string[] audioFiles = System.IO.Directory.Exists("Assets/Audio")
                ? System.IO.Directory.GetFiles("Assets/Audio", "bgm_main.*")
                : new string[0];

            AudioClip clip = null;
            foreach (string af in audioFiles)
            {
                if (af.EndsWith(".meta")) continue;
                string ap = af.Replace("\\", "/");
                AssetDatabase.ImportAsset(ap, ImportAssetOptions.ForceUpdate);
                clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ap);
                if (clip != null) break;
            }

            if (clip == null)
            {
                Debug.LogWarning("[SetupMainMenu] AudioClip bgm_main not found in Assets/Audio!");
                return;
            }

            var sc = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            GameObject old = GameObject.Find("Global_BGM");
            if (old != null) Object.DestroyImmediate(old);

            var go = new GameObject("Global_BGM");
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = true;
            src.volume = 0.65f;
            go.AddComponent<BackgroundMusic>();

            EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc);
            Debug.Log("[SetupMainMenu] Added Global_BGM (DontDestroyOnLoad) to MainMenu!");
        }
    }
}
