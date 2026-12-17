using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Tạo slices, animation, Animator, prefab KunPeng và đặt vào TestScene.</summary>
public static class KunPengBuilder
{
    private const string Root = "Assets/KunPeng";
    private const string Sheets = Root + "/SpriteSheets";
    private const string CharacterAnimations = Root + "/Animations/Character";
    private const string VfxAnimations = Root + "/Animations/VFX";
    private const string Controllers = Root + "/Animators";
    private const string Prefabs = Root + "/Prefabs";
    private const string CharacterControllerPath = Controllers + "/KunPeng.controller";

    private sealed class SheetSpec
    {
        public string File;
        public string Clip;
        public string Category;
        public int Columns, Rows, CellWidth, CellHeight, Frames, Fps;
        public Vector2 Pivot;
        public bool Loop;

        public SheetSpec(string file, string clip, string category, int columns, int rows,
            int cellWidth, int cellHeight, int frames, int fps, float pivotX, float pivotY, bool loop)
        {
            File = file; Clip = clip; Category = category; Columns = columns; Rows = rows;
            CellWidth = cellWidth; CellHeight = cellHeight; Frames = frames; Fps = fps;
            Pivot = new Vector2(pivotX, pivotY); Loop = loop;
        }
    }

    private static readonly SheetSpec[] CharacterSheets =
    {
        new("01_Idle.png", "Idle", "01_Character/Movement", 4, 2, 512, 512, 8, 12, .3789f, .4766f, true),
        new("02_Hover.png", "Hover", "01_Character/Movement", 4, 2, 512, 512, 8, 12, .3789f, .4922f, true),
        new("03_Fly.png", "Fly", "01_Character/Movement", 4, 3, 512, 512, 12, 12, .2793f, .3555f, true),
        new("04_Takeoff.png", "Takeoff", "01_Character/Movement", 5, 2, 512, 512, 10, 12, .3711f, .4551f, false),
        new("05_Landing.png", "Landing", "01_Character/Movement", 5, 2, 512, 512, 10, 12, .3770f, .4688f, false),
        new("06_Turn.png", "Turn", "01_Character/Movement", 3, 2, 512, 512, 6, 12, .5137f, .5625f, false),
        new("07_Attack_IceFeather.png", "Attack_IceFeather", "01_Character/Combat", 5, 2, 512, 512, 10, 12, .3555f, .4980f, false),
        new("08_Skill01_IcePillars.png", "Skill01_IcePillars", "01_Character/Combat", 4, 3, 512, 512, 12, 12, .3809f, .5938f, false),
        new("09_Skill02_FrostBreath.png", "Skill02_FrostBreath", "01_Character/Combat", 4, 3, 512, 512, 12, 12, .3516f, .5645f, false),
        new("10_Hurt.png", "Hurt", "01_Character/Status", 3, 2, 512, 512, 6, 12, .3555f, .5781f, false),
        new("11_Knockback.png", "Knockback", "01_Character/Status", 3, 2, 512, 512, 6, 12, .4082f, .6055f, false),
        new("12_Stun.png", "Stun", "01_Character/Status", 4, 2, 512, 512, 8, 12, .3574f, .5742f, true),
        new("13_Enrage.png", "Enrage", "01_Character/Status", 4, 3, 512, 512, 12, 12, .3164f, .5918f, false),
        new("14_Death.png", "Death", "01_Character/Status", 4, 4, 512, 512, 16, 12, .3984f, .5879f, false)
    };

    private static readonly SheetSpec[] VfxSheets =
    {
        new("15_IceFeather.png", "IceFeather", "02_SkillVFX", 4, 3, 256, 256, 12, 16, .5f, .5f, false),
        new("16_IcePillars.png", "IcePillars", "02_SkillVFX", 4, 4, 512, 512, 16, 16, .5f, .055f, false),
        new("17_FrostBreath.png", "FrostBreath", "02_SkillVFX", 4, 4, 512, 256, 16, 16, .9f, .5f, false),
        new("18_Charge.png", "Charge", "03_CommonVFX", 4, 2, 256, 256, 8, 16, .5f, .5f, false),
        new("19_IceImpact.png", "IceImpact", "03_CommonVFX", 4, 2, 256, 256, 8, 16, .5f, .5f, false),
        new("20_FrozenGround.png", "FrozenGround", "03_CommonVFX", 4, 2, 512, 256, 8, 16, .5f, .055f, false),
        new("21_Freeze.png", "Freeze", "03_CommonVFX", 4, 2, 256, 256, 8, 16, .5f, .5f, false),
        new("22_FrostMist.png", "FrostMist", "03_CommonVFX", 4, 3, 512, 256, 12, 12, .5f, .5f, true),
        new("23_Warning.png", "Warning", "03_CommonVFX", 4, 2, 512, 256, 8, 16, .5f, .055f, true)
    };

    [MenuItem("Tools/KunPeng/Build and Place Monster")]
    public static void BuildAndPlace()
    {
        string zipPath = Environment.GetEnvironmentVariable("KUNPENG_SPRITES_ZIP");
        if (string.IsNullOrEmpty(zipPath))
            zipPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads/KunPeng_SpriteSheets.zip");
        if (!File.Exists(zipPath)) throw new FileNotFoundException("Không tìm thấy KunPeng_SpriteSheets.zip", zipPath);

        EnsureFolder("Assets", "KunPeng");
        EnsureFolder(Root, "SpriteSheets");
        EnsureFolder(Root, "Animations");
        EnsureFolder(Root + "/Animations", "Character");
        EnsureFolder(Root + "/Animations", "VFX");
        EnsureFolder(Root, "Animators");
        EnsureFolder(Root, "Prefabs");
        EnsureFolder("Assets/Scripts", "KunPeng");
        ImportSheets(zipPath);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        foreach (SheetSpec spec in CharacterSheets.Concat(VfxSheets)) ConfigureSheet(spec);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Dictionary<string, AnimationClip> characterClips = new Dictionary<string, AnimationClip>();
        foreach (SheetSpec spec in CharacterSheets)
            characterClips[spec.Clip] = CreateClip(spec, CharacterAnimations, true);

        Dictionary<string, AnimationClip> vfxClips = new Dictionary<string, AnimationClip>();
        foreach (SheetSpec spec in VfxSheets)
            vfxClips[spec.Clip] = CreateClip(spec, VfxAnimations, false);

        AnimatorController characterController = CreateCharacterController(characterClips);
        GameObject featherPrefab = CreateVfxPrefab("IceFeather", vfxClips["IceFeather"]);
        GameObject pillarsPrefab = CreateVfxPrefab("IcePillars", vfxClips["IcePillars"]);
        GameObject breathPrefab = CreateVfxPrefab("FrostBreath", vfxClips["FrostBreath"]);
        AssetDatabase.SaveAssets();
        GameObject monsterPrefab = CreateMonsterPrefab(characterController, characterClips["Idle"], featherPrefab, pillarsPrefab, breathPrefab);
        PlaceInScene(monsterPrefab);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("KunPeng: imported 23 sprite sheets, built 23 animation clips, Animator, attack VFX prefabs and placed prefab in TestScene.");
    }

    private static void ImportSheets(string zipPath)
    {
        using (ZipArchive archive = ZipFile.OpenRead(zipPath))
        {
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                if (!entry.FullName.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
                string relative = entry.FullName.Replace('\\', '/');
                const string prefix = "KunPeng_SpriteSheets/";
                if (!relative.StartsWith(prefix, StringComparison.Ordinal)) continue;
                relative = relative.Substring(prefix.Length);
                string destination = Path.Combine(Directory.GetCurrentDirectory(), Sheets, relative.Replace('/', Path.DirectorySeparatorChar));
                string directory = Path.GetDirectoryName(destination);
                if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
                if (File.Exists(destination)) continue;
                using (Stream input = entry.Open())
                using (FileStream output = File.Create(destination)) input.CopyTo(output);
            }
        }
    }

    private static void EnsureFolder(string parent, string name)
    {
        string path = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, name);
    }

    private static string SheetPath(SheetSpec spec) => Sheets + "/" + spec.Category + "/" + spec.File;

    private static void ConfigureSheet(SheetSpec spec)
    {
        string path = SheetPath(spec);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Không đọc được TextureImporter: " + path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 100f;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 8192;
        importer.mipmapEnabled = false;
        int width, height;
        importer.GetSourceTextureWidthAndHeight(out width, out height);
        if (width != spec.Columns * spec.CellWidth || height != spec.Rows * spec.CellHeight)
            throw new InvalidOperationException(spec.File + " dimensions " + width + "x" + height + " differ from guide grid " +
                spec.Columns + "x" + spec.Rows + " of " + spec.CellWidth + "x" + spec.CellHeight + ".");

        SpriteMetaData[] slices = new SpriteMetaData[spec.Frames];
        for (int i = 0; i < spec.Frames; i++)
        {
            int col = i % spec.Columns;
            int rowFromTop = i / spec.Columns;
            int y = height - (rowFromTop + 1) * spec.CellHeight;
            slices[i] = new SpriteMetaData
            {
                name = "KunPeng_" + spec.Clip + "_" + i.ToString("00"),
                rect = new Rect(col * spec.CellWidth, y, spec.CellWidth, spec.CellHeight),
                alignment = (int)SpriteAlignment.Custom,
                pivot = spec.Pivot
            };
        }
        importer.spritesheet = slices;
        EditorUtility.SetDirty(importer);
        importer.SaveAndReimport();
    }

    private static AnimationClip CreateClip(SheetSpec spec, string outputFolder, bool addHitEvent)
    {
        string path = outputFolder + "/KunPeng_" + spec.Clip + ".anim";
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path)) AssetDatabase.DeleteAsset(path);
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath(spec)).OfType<Sprite>()
            .Where(s => s.name.StartsWith("KunPeng_" + spec.Clip + "_", StringComparison.Ordinal))
            .OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
        if (sprites.Length != spec.Frames)
            throw new InvalidOperationException(spec.Clip + " expected " + spec.Frames + " sliced sprites but found " + sprites.Length + ".");

        AnimationClip clip = new AnimationClip { frameRate = spec.Fps, name = "KunPeng_" + spec.Clip };
        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / (float)spec.Fps, value = sprites[i] };
        AnimationUtility.SetObjectReferenceCurve(clip,
            EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite"), keys);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = spec.Loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (addHitEvent)
        {
            int hitFrame = spec.Clip == "Attack_IceFeather" ? 6 :
                spec.Clip == "Skill01_IcePillars" ? 8 : spec.Clip == "Skill02_FrostBreath" ? 7 : 0;
            if (hitFrame > 0)
                AnimationUtility.SetAnimationEvents(clip, new[]
                {
                    new AnimationEvent { time = (hitFrame - 1) / (float)spec.Fps, functionName = "AnimationHit" }
                });
        }
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static AnimatorController CreateCharacterController(Dictionary<string, AnimationClip> clips)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(CharacterControllerPath)) AssetDatabase.DeleteAsset(CharacterControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(CharacterControllerPath);
        AddParameter(controller, "Airborne", AnimatorControllerParameterType.Bool);
        AddParameter(controller, "Moving", AnimatorControllerParameterType.Bool);
        AddParameter(controller, "Stunned", AnimatorControllerParameterType.Bool);
        AddParameter(controller, "Dead", AnimatorControllerParameterType.Bool);
        foreach (string trigger in new[] { "Takeoff", "Landing", "Turn", "Attack", "Skill1", "Skill2", "Hurt", "Knockback", "Enrage" })
            AddParameter(controller, trigger, AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine machine = GetBaseStateMachine(controller);
        Dictionary<string, AnimatorState> states = new Dictionary<string, AnimatorState>();
        foreach (string name in new[] { "Idle", "Hover", "Fly", "Takeoff", "Landing", "Turn", "Attack_IceFeather",
                     "Skill01_IcePillars", "Skill02_FrostBreath", "Hurt", "Knockback", "Stun", "Enrage", "Death" })
        {
            AnimatorState state = machine.AddState(name);
            state.motion = clips[name];
            state.writeDefaultValues = true;
            states[name] = state;
        }
        states["Idle"].motion = clips["Idle"];
        machine.defaultState = states["Idle"];
        states["Stun"].motion = clips["Stun"];

        Transition(states["Idle"], states["Takeoff"], false, 0f, ("Takeoff", AnimatorConditionMode.If, 0f));
        Transition(states["Takeoff"], states["Hover"], true, 1f);
        Transition(states["Hover"], states["Fly"], false, 0f, ("Moving", AnimatorConditionMode.If, 0f));
        Transition(states["Fly"], states["Hover"], false, 0f, ("Moving", AnimatorConditionMode.IfNot, 0f));
        foreach (string source in new[] { "Idle", "Hover", "Fly" })
        {
            Transition(states[source], states["Landing"], false, 0f, ("Landing", AnimatorConditionMode.If, 0f));
            Transition(states[source], states["Turn"], false, 0f, ("Turn", AnimatorConditionMode.If, 0f), ("Dead", AnimatorConditionMode.IfNot, 0f));
            Transition(states[source], states["Attack_IceFeather"], false, 0f, ("Attack", AnimatorConditionMode.If, 0f), ("Dead", AnimatorConditionMode.IfNot, 0f));
            Transition(states[source], states["Skill01_IcePillars"], false, 0f, ("Skill1", AnimatorConditionMode.If, 0f), ("Dead", AnimatorConditionMode.IfNot, 0f));
            Transition(states[source], states["Skill02_FrostBreath"], false, 0f, ("Skill2", AnimatorConditionMode.If, 0f), ("Dead", AnimatorConditionMode.IfNot, 0f));
            Transition(states[source], states["Enrage"], false, 0f, ("Enrage", AnimatorConditionMode.If, 0f), ("Dead", AnimatorConditionMode.IfNot, 0f));
        }
        Transition(states["Landing"], states["Idle"], true, 1f);

        foreach (string source in new[] { "Turn", "Attack_IceFeather", "Skill01_IcePillars", "Skill02_FrostBreath", "Hurt", "Knockback", "Enrage" })
            AddLocomotionReturns(states[source], states);
        AddLocomotionReturns(states["Stun"], states, false);

        AnyState(machine, states["Death"], ("Dead", AnimatorConditionMode.If, 0f));
        AnyState(machine, states["Stun"], ("Stunned", AnimatorConditionMode.If, 0f), ("Dead", AnimatorConditionMode.IfNot, 0f));
        AnyState(machine, states["Hurt"], ("Hurt", AnimatorConditionMode.If, 0f), ("Dead", AnimatorConditionMode.IfNot, 0f), ("Stunned", AnimatorConditionMode.IfNot, 0f));
        AnyState(machine, states["Knockback"], ("Knockback", AnimatorConditionMode.If, 0f), ("Dead", AnimatorConditionMode.IfNot, 0f), ("Stunned", AnimatorConditionMode.IfNot, 0f));
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void AddParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        AnimatorControllerParameter parameter = new AnimatorControllerParameter { name = name, type = type };
        controller.AddParameter(parameter);
    }

    private static AnimatorStateTransition Transition(AnimatorState source, AnimatorState destination, bool exitTime,
        float exitTimeValue, params (string name, AnimatorConditionMode mode, float value)[] conditions)
    {
        AnimatorStateTransition transition = source.AddTransition(destination);
        transition.hasExitTime = exitTime;
        transition.exitTime = exitTimeValue;
        transition.duration = 0f;
        transition.offset = 0f;
        foreach (var condition in conditions) transition.AddCondition(condition.mode, condition.value, condition.name);
        return transition;
    }

    private static void AnyState(AnimatorStateMachine machine, AnimatorState destination,
        params (string name, AnimatorConditionMode mode, float value)[] conditions)
    {
        AnimatorStateTransition transition = machine.AddAnyStateTransition(destination);
        transition.hasExitTime = false;
        transition.duration = 0f;
        transition.canTransitionToSelf = false;
        foreach (var condition in conditions) transition.AddCondition(condition.mode, condition.value, condition.name);
    }

    private static void AddLocomotionReturns(AnimatorState source, Dictionary<string, AnimatorState> states, bool useExitTime = true)
    {
        Transition(source, states["Idle"], useExitTime, 1f, ("Airborne", AnimatorConditionMode.IfNot, 0f), ("Dead", AnimatorConditionMode.IfNot, 0f), ("Stunned", AnimatorConditionMode.IfNot, 0f));
        Transition(source, states["Hover"], useExitTime, 1f, ("Airborne", AnimatorConditionMode.If, 0f), ("Moving", AnimatorConditionMode.IfNot, 0f), ("Dead", AnimatorConditionMode.IfNot, 0f), ("Stunned", AnimatorConditionMode.IfNot, 0f));
        Transition(source, states["Fly"], useExitTime, 1f, ("Airborne", AnimatorConditionMode.If, 0f), ("Moving", AnimatorConditionMode.If, 0f), ("Dead", AnimatorConditionMode.IfNot, 0f), ("Stunned", AnimatorConditionMode.IfNot, 0f));
    }

    private static GameObject CreateVfxPrefab(string name, AnimationClip clip)
    {
        string prefabPath = Prefabs + "/VFX_" + name + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)) AssetDatabase.DeleteAsset(prefabPath);

        GameObject go = new GameObject("VFX_" + name);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sortingOrder = 12;
        SheetSpec spec = VfxSheets.First(s => s.Clip == name);
        Sprite[] frames = LoadSprites(spec).ToArray();
        if (frames.Length > 0) renderer.sprite = frames[0];
        KunPengSpriteSequence sequence = go.AddComponent<KunPengSpriteSequence>();
        sequence.Configure(frames, spec.Fps, spec.Loop);
        KunPengVFXAutoDestroy cleanup = go.AddComponent<KunPengVFXAutoDestroy>();
        cleanup.SetLifetime(clip.length + 0.3f);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    private static AnimatorStateMachine GetBaseStateMachine(AnimatorController controller)
    {
        AnimatorControllerLayer[] layers = controller.layers;
        if (layers == null || layers.Length == 0)
        {
            controller.AddLayer("Base Layer");
            layers = controller.layers;
        }
        if (layers[0].stateMachine == null)
        {
            AnimatorStateMachine machine = new AnimatorStateMachine { name = "Base Layer" };
            AssetDatabase.AddObjectToAsset(machine, controller);
            layers[0].stateMachine = machine;
            controller.layers = layers;
        }
        return layers[0].stateMachine;
    }

    private static GameObject CreateMonsterPrefab(AnimatorController controller, AnimationClip idle,
        GameObject featherVfx, GameObject pillarsVfx, GameObject breathVfx)
    {
        string prefabPath = Prefabs + "/KunPeng.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)) AssetDatabase.DeleteAsset(prefabPath);

        GameObject root = new GameObject("KunPeng");
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer >= 0) root.layer = enemyLayer;
        if (UnityEditorInternal.InternalEditorUtility.tags.Contains("Enemy")) root.tag = "Enemy";
        Rigidbody2D body = root.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        CapsuleCollider2D collider = root.AddComponent<CapsuleCollider2D>();
        collider.direction = CapsuleDirection2D.Vertical;
        collider.size = new Vector2(2.4f, 2.5f);
        collider.offset = new Vector2(0f, 1.15f);

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        if (enemyLayer >= 0) visual.layer = enemyLayer;
        SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadSprites(CharacterSheets[0]).First();
        renderer.sortingOrder = 5;
        Animator animator = visual.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        visual.AddComponent<KunPengAnimationEvents>();

        KunPengAI ai = root.AddComponent<KunPengAI>();
        root.AddComponent<KunPengVfx>();
        SerializedObject aiSettings = new SerializedObject(ai);
        aiSettings.FindProperty("iceFeatherVfx").objectReferenceValue = featherVfx;
        aiSettings.FindProperty("icePillarsVfx").objectReferenceValue = pillarsVfx;
        aiSettings.FindProperty("frostBreathVfx").objectReferenceValue = breathVfx;
        aiSettings.FindProperty("warningSprite").objectReferenceValue =
            LoadSprites(VfxSheets.First(s => s.Clip == "Warning")).FirstOrDefault();
        aiSettings.FindProperty("iceFeatherDamage").floatValue = 15f;
        aiSettings.FindProperty("icePillarDamage").floatValue = 40f;
        aiSettings.FindProperty("frostBreathDamage").floatValue = 10f;
        aiSettings.FindProperty("detectRange").floatValue = 12f;
        aiSettings.FindProperty("loseRange").floatValue = 14f;
        aiSettings.FindProperty("flySpeed").floatValue = 3f;
        aiSettings.FindProperty("attackRange").floatValue = 7.5f;
        aiSettings.FindProperty("skillRange").floatValue = 9f;
        aiSettings.FindProperty("attackCooldown").floatValue = 2f;
        int playerLayer = LayerMask.NameToLayer("Player");
        int groundLayer = LayerMask.NameToLayer("Ground");
        aiSettings.FindProperty("playerMask").intValue = playerLayer >= 0 ? 1 << playerLayer : 0;
        aiSettings.FindProperty("groundMask").intValue = groundLayer >= 0 ? 1 << groundLayer : 0;
        aiSettings.ApplyModifiedPropertiesWithoutUndo();
        KunPengHealth bossHealth = root.AddComponent<KunPengHealth>();
        SerializedObject healthSettings = new SerializedObject(bossHealth);
        healthSettings.FindProperty("maxHealth").intValue = 500;
        healthSettings.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static IEnumerable<Sprite> LoadSprites(SheetSpec spec)
    {
        return AssetDatabase.LoadAllAssetsAtPath(SheetPath(spec)).OfType<Sprite>()
            .Where(s => s.name.StartsWith("KunPeng_" + spec.Clip + "_", StringComparison.Ordinal))
            .OrderBy(s => s.name, StringComparer.Ordinal);
    }

    private static void PlaceInScene(GameObject prefab)
    {
        const string scenePath = "Assets/Scenes/TestScene.unity";
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.path != scenePath)
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        // Đặt trong khung camera, gần Player nhưng vẫn cách đủ xa để AI kịp bay vào.
        Vector3 position = player ? player.transform.position + Vector3.right * 3.5f : new Vector3(3.5f, 0f, 0f);
        GameObject ground = GameObject.Find("Ground");
        if (ground)
        {
            Renderer groundRenderer = ground.GetComponent<Renderer>();
            Collider2D groundCollider = ground.GetComponent<Collider2D>();
            if (groundRenderer) position.y = groundRenderer.bounds.max.y;
            else if (groundCollider) position.y = groundCollider.bounds.max.y;
        }
        position.z = 0f;

        GameObject existing = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "KunPeng");
        if (existing) UnityEngine.Object.DestroyImmediate(existing);
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.transform.position = position;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
