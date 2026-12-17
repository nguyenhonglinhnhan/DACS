using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class DengsheBuilder
{
    private const string Root = "Assets/Dengshe";
    private const string Sheets = Root + "/SpriteSheets";
    private const string Animations = Root + "/Animations";
    private const string Prefabs = Root + "/Prefabs";
    private const string ControllerPath = Animations + "/Dengshe.controller";
    private const string PrefabPath = Prefabs + "/Dengshe.prefab";

    private sealed class SheetSpec
    {
        public string File, Clip;
        public int Columns, Rows, CellWidth, CellHeight, Frames, Fps;
        public bool Loop;
        public SheetSpec(string file, string clip, int columns, int rows, int cell, int frames, int fps, bool loop)
        { File = file; Clip = clip; Columns = columns; Rows = rows; CellWidth = cell; CellHeight = cell; Frames = frames; Fps = fps; Loop = loop; }
    }

    private static readonly SheetSpec[] Specs =
    {
        new("01_Idle.png", "Idle", 4, 2, 1024, 8, 7, true),
        new("02_Fly.png", "Fly", 4, 2, 1024, 8, 10, true),
        new("03_Attack.png", "Attack", 4, 2, 1024, 8, 10, false),
        new("04_Wing_Attack.png", "Wing_Attack", 4, 2, 1024, 8, 10, false),
        new("05_Tail_Whip.png", "Tail_Whip", 4, 2, 1024, 8, 10, false),
        new("06_Skill.png", "Skill", 4, 2, 1024, 8, 10, false),
        new("07_Hurt.png", "Hurt", 4, 2, 1024, 8, 10, false),
        new("08_Defense.png", "Defense", 4, 2, 1024, 8, 8, true),
        new("09_Dodge.png", "Dodge", 4, 2, 1024, 8, 12, false),
        new("10_Die.png", "Die", 4, 2, 1024, 8, 10, false),
        new("11_Knockback.png", "Knockback", 2, 1, 887, 2, 10, false),
        new("12_Takeoff_Landing.png", "Takeoff_Landing", 4, 2, 1024, 8, 10, false),
    };

    [MenuItem("Tools/Dengshe/Build Animations and Prefab")]
    public static void Build()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "TestScene")
        {
            EditorUtility.DisplayDialog("Dengshe", "Hãy mở TestScene trước khi chạy để tạo prefab và thêm quái vào scene.", "OK");
            return;
        }

        EnsureFolder("Assets", "Dengshe");
        EnsureFolder(Root, "Animations");
        EnsureFolder(Root, "Prefabs");
        foreach (SheetSpec spec in Specs)
        {
            string path = Sheets + "/" + spec.File;
            if (!File.Exists(path)) throw new FileNotFoundException("Thiếu sprite sheet", path);
            ConfigureSheet(path, spec);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // Cắt 12 sheet thành clip; sheet Takeoff/Landing được tách thành hai state riêng.
        Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        foreach (SheetSpec spec in Specs) clips[spec.Clip] = CreateClip(spec);
        clips["Takeoff"] = CreateClipRange("12_Takeoff_Landing.png", "Takeoff", 0, 4, 10, false);
        clips["Landing"] = CreateClipRange("12_Takeoff_Landing.png", "Landing", 4, 4, 10, false);
        AnimatorController controller = CreateController(clips);
        AssetDatabase.SaveAssets();
        GameObject prefab = CreatePrefab(controller, clips["Idle"]);
        PlaceInScene(prefab);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorUtility.DisplayDialog("Dengshe", "Đã tạo animation, Animator Controller, prefab có thanh máu và thêm Dengshe vào TestScene.", "OK");
    }

    private static void EnsureFolder(string parent, string name)
    {
        string path = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, name);
    }

    private static void ConfigureSheet(string path, SheetSpec spec)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Không đọc được TextureImporter: " + path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 8192;
        importer.spritePixelsPerUnit = 512f;
        importer.spritePivot = new Vector2(0.5f, 0f);
        int width, height;
        importer.GetSourceTextureWidthAndHeight(out width, out height);
        if (width != spec.Columns * spec.CellWidth || height != spec.Rows * spec.CellHeight)
            throw new InvalidOperationException(spec.File + " có kích thước " + width + "x" + height + ", không khớp lưới " + spec.Columns + "x" + spec.Rows + " ô.");
        SpriteMetaData[] slices = new SpriteMetaData[spec.Frames];
        for (int i = 0; i < spec.Frames; i++)
        {
            int col = i % spec.Columns;
            int topRow = i / spec.Columns;
            int y = height - (topRow + 1) * spec.CellHeight;
            slices[i] = new SpriteMetaData
            {
                name = "Dengshe_" + spec.Clip + "_" + i.ToString("00"),
                rect = new Rect(col * spec.CellWidth, y, spec.CellWidth, spec.CellHeight),
                alignment = (int)SpriteAlignment.Custom,
                pivot = new Vector2(0.5f, 0f)
            };
        }
        importer.spritesheet = slices;
        EditorUtility.SetDirty(importer);
        importer.SaveAndReimport();
    }

    private static AnimationClip CreateClip(SheetSpec spec)
    {
        return CreateClipRange(spec.File, spec.Clip, 0, spec.Frames, spec.Fps, spec.Loop);
    }

    private static AnimationClip CreateClipRange(string file, string clipName, int firstFrame, int frameCount, int fps, bool loop)
    {
        string path = Animations + "/Dengshe_" + clipName + ".anim";
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path)) AssetDatabase.DeleteAsset(path);
        Sprite[] sheetSprites = AssetDatabase.LoadAllAssetsAtPath(Sheets + "/" + file)
            .OfType<Sprite>().Where(s => s.name.StartsWith("Dengshe_" + (clipName == "Takeoff" || clipName == "Landing" ? "Takeoff_Landing" : clipName) + "_", StringComparison.Ordinal))
            .OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
        if (firstFrame + frameCount > sheetSprites.Length)
            throw new InvalidOperationException(clipName + ": không đủ frame trong sheet " + file);
        Sprite[] sprites = sheetSprites.Skip(firstFrame).Take(frameCount).ToArray();
        AnimationClip clip = new AnimationClip { frameRate = fps };
        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / (float)fps, value = sprites[i] };
        AnimationUtility.SetObjectReferenceCurve(clip,
            EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite"), keys);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        // Gọi AnimationHit ở giữa các đòn để sát thương khớp thời điểm va chạm.
        if (clipName == "Attack" || clipName == "Wing_Attack" || clipName == "Tail_Whip" || clipName == "Skill")
        {
            AnimationUtility.SetAnimationEvents(clip, new[]
            {
                new AnimationEvent { time = clip.length * 0.42f, functionName = "AnimationHit" }
            });
        }
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static AnimatorController CreateController(Dictionary<string, AnimationClip> clips)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in machine.states) machine.RemoveState(child.state);
        foreach (SheetSpec spec in Specs)
        {
            // Takeoff_Landing là sheet nguồn; state machine dùng hai clip đã tách riêng bên dưới.
            if (spec.Clip == "Takeoff_Landing") continue;
            AnimatorState state = machine.AddState(spec.Clip);
            state.motion = clips[spec.Clip];
            state.writeDefaultValues = true;
            if (spec.Clip == "Idle") machine.defaultState = state;
        }
        AddState(machine, "Takeoff", clips["Takeoff"]);
        AddState(machine, "Landing", clips["Landing"]);
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void AddState(AnimatorStateMachine machine, string name, AnimationClip clip)
    {
        AnimatorState state = machine.AddState(name);
        state.motion = clip;
        state.writeDefaultValues = true;
    }

    private static GameObject CreatePrefab(AnimatorController controller, AnimationClip idle)
    {
        GameObject go = new GameObject("Dengshe");
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer >= 0) go.layer = enemyLayer;
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = AssetDatabase.LoadAllAssetsAtPath(Sheets + "/" + Specs[0].File)
            .OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).First();
        renderer.sortingOrder = 5;
        Animator animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        // Dengshe di chuyển tự do trên không; AI tự điều khiển độ cao và lúc hạ cánh.
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        CapsuleCollider2D collider = go.AddComponent<CapsuleCollider2D>();
        collider.direction = CapsuleDirection2D.Vertical;
        collider.size = new Vector2(1.25f, 1.35f);
        collider.offset = new Vector2(0f, 0.68f);
        DengsheHealth health = go.AddComponent<DengsheHealth>();
        DengsheAI ai = go.AddComponent<DengsheAI>();
        SerializedObject settings = new SerializedObject(ai);
        settings.FindProperty("detectRange").floatValue = 10f;
        settings.FindProperty("flightHeight").floatValue = 2f;
        settings.FindProperty("stopDistance").floatValue = 1.8f;
        settings.FindProperty("phase2HealthThreshold").floatValue = 0.3f;
        settings.FindProperty("hitsToTriggerRecoveryFlight").intValue = 4;
        settings.FindProperty("recoveryFlightDuration").floatValue = 3f;
        settings.FindProperty("healFractionOfMissingHealth").floatValue = 0.1f;
        settings.FindProperty("skillRange").floatValue = 10f;
        settings.FindProperty("attackHeightRange").floatValue = 5f;
        settings.ApplyModifiedPropertiesWithoutUndo();
        CreateHealthBar(go.transform, health);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    // Tạo thanh máu world-space gắn trên đầu Dengshe để không cần kéo Slider thủ công.
    private static void CreateHealthBar(Transform parent, DengsheHealth health)
    {
        GameObject canvasObject = new GameObject("HealthBarCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(parent, false);
        canvasObject.transform.localPosition = new Vector3(0f, 2.35f, 0f);
        canvasObject.transform.localScale = Vector3.one * 0.01f;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(140f, 14f);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 20;
        canvasObject.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 10f;

        GameObject barObject = new GameObject("HealthSlider", typeof(RectTransform), typeof(Image), typeof(Slider));
        barObject.transform.SetParent(canvasObject.transform, false);
        RectTransform barRect = barObject.GetComponent<RectTransform>();
        barRect.anchorMin = Vector2.zero;
        barRect.anchorMax = Vector2.one;
        barRect.offsetMin = Vector2.zero;
        barRect.offsetMax = Vector2.zero;
        Image background = barObject.GetComponent<Image>();
        background.color = new Color(0.18f, 0.08f, 0.08f, 0.95f);

        GameObject fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(barObject.transform, false);
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(2f, 2f);
        fillRect.offsetMax = new Vector2(-2f, -2f);
        fillObject.GetComponent<Image>().color = new Color(0.78f, 0.12f, 0.12f, 1f);

        Slider slider = barObject.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = health.MaxHealth;
        slider.value = health.CurrentHealth;
        slider.wholeNumbers = true;
        slider.direction = Slider.Direction.LeftToRight;
        slider.targetGraphic = background;
        slider.fillRect = fillRect;

        DengsheHealthBar healthBar = canvasObject.AddComponent<DengsheHealthBar>();
        SerializedObject bindings = new SerializedObject(healthBar);
        bindings.FindProperty("bossHealth").objectReferenceValue = health;
        bindings.FindProperty("healthSlider").objectReferenceValue = slider;
        bindings.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void PlaceInScene(GameObject prefab)
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        GameObject existing = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Dengshe");
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        Vector3 position = existing ? existing.transform.position :
            (player ? player.transform.position + Vector3.right * 6f : new Vector3(5f, 1f, 0f));
        GameObject ground = GameObject.Find("Ground");
        if (ground)
        {
            Renderer groundRenderer = ground.GetComponent<Renderer>();
            Collider2D groundCollider = ground.GetComponent<Collider2D>();
            if (groundRenderer) position.y = groundRenderer.bounds.max.y;
            else if (groundCollider) position.y = groundCollider.bounds.max.y;
        }
        position.z = 0f;
        if (existing)
        {
            PrefabUtility.UnpackPrefabInstance(existing, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            UnityEngine.Object.DestroyImmediate(existing);
        }
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = "Dengshe";
        instance.transform.position = position;
    }
}
