using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JadeSerpentGame.Editor
{
    /// <summary>Tạo prefab trong scene xem trước. Không đặt đối tượng vào scene của người chơi.</summary>
    public static class JadeSerpentPrefabBuilder
    {
        private const string Root = "Assets/JadeSerpent";
        private const string Prefabs = Root + "/Prefabs";
        private const string Path = Prefabs + "/ThanhXa.prefab";
        private const string ConfigPath = Root + "/Config/ThanhXa.asset";
        private const string Clips = Root + "/Animations/Body/JadeSerpent_";
        private const string ControllerPath = Root + "/Animations/JadeSerpent_Body.controller";
        private const string MaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        private static void Check(bool test, string field)
        {
            if (!test) throw new InvalidDataException("Thanh Xà — kiểm tra thất bại ở " + field);
        }

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var value = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!value) throw new FileNotFoundException(path);
            return value;
        }

        private static int Layer(string name)
        {
            int id = LayerMask.NameToLayer(name);
            Check(id >= 0, name);
            return id;
        }

        private static void Folder(string name)
        {
            if (!AssetDatabase.IsValidFolder(Root + "/" + name))
                Check(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Root, name)), name);
        }

        private static Transform Node(Scene scene, Transform parent, string name, float x = 0f, float y = 0f)
        {
            var go = EditorUtility.CreateGameObjectWithHideFlags(name, HideFlags.DontSaveInEditor);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.hideFlags = HideFlags.None;
            go.layer = Layer("Enemy");
            if (parent) go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            return go.transform;
        }

        [MenuItem("Tools/Thanh Xà/03 - Tạo prefab Thanh Xà")]
        public static void Build()
        {
            Check(!EditorApplication.isPlayingOrWillChangePlaymode, "chế độ chỉnh sửa");
            // Chạy lại chỉ kiểm tra, tránh ghi đè prefab đã được người dùng tinh chỉnh.
            if (File.Exists(Path)) { Verify(); return; }
            JadeSerpentAnimatorBuilder.Verify();
            var controller = Load<RuntimeAnimatorController>(ControllerPath);
            var material = Load<Material>(MaterialPath);
            var idle = AssetDatabase.LoadAllAssetsAtPath(Root + "/Sprites/Body/JadeSerpent_01_Idle.png")
                .OfType<Sprite>().Single(s => s.name == "JadeSerpent_01_Idle_01");
            int attack = Layer("EnemyAttack");
            int ground = Layer("Ground");
            int player = Layer("Player");
            Layer("Enemy");
            Folder("Config");
            Folder("Prefabs");
            if (!File.Exists(ConfigPath))
            {
                var config = ScriptableObject.CreateInstance<JadeSerpentConfig>();
                config.biteRange = 1.8f;
                config.poisonMinRange = 2f;
                config.poisonRange = 6.5f;
                AssetDatabase.CreateAsset(config, ConfigPath);
                AssetDatabase.SaveAssetIfDirty(config);
            }
            var settings = Load<JadeSerpentConfig>(ConfigPath);

            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = Node(scene, null, "ThanhXa");
                root.gameObject.tag = "Enemy";
                var rb = root.gameObject.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.mass = 1f;
                rb.gravityScale = 3f;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

                var body = root.gameObject.AddComponent<BoxCollider2D>();
                body.size = new Vector2(2f, .48f);
                body.offset = new Vector2(0f, .24f);
                var rig = root.gameObject.AddComponent<JadeSerpentRig>();
                rig.body = body;
                rig.config = settings;
                rig.groundMask = 1 << ground;
                rig.playerMask = 1 << player;

                var facing = rig.facingRoot = Node(scene, root, "FacingRoot");
                // Chỉ thu nhỏ Visual. 64 px trong suốt dưới thân tương ứng 0,352 đơn vị.
                var visual = Node(scene, facing, "Visual", 0f, -64f * .55f / 100f);
                visual.localScale = Vector3.one * .55f;
                var renderer = visual.gameObject.AddComponent<SpriteRenderer>();
                renderer.sharedMaterial = material;
                renderer.sortingLayerName = "Enemy";
                renderer.sortingOrder = 5;
                renderer.sprite = idle;
                renderer.color = Color.white;
                rig.animator = visual.gameObject.AddComponent<Animator>();
                rig.animator.runtimeAnimatorController = controller;
                rig.animator.applyRootMotion = false;
                rig.animator.updateMode = AnimatorUpdateMode.Normal;
                rig.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                rig.relay = visual.gameObject.AddComponent<JadeSerpentAnimationEvents>();

                var boxes = Node(scene, facing, "Hitboxes");
                var bite = Node(scene, boxes, "BiteHitbox", -1.15f, .5f);
                bite.gameObject.layer = attack;
                rig.bite = bite.gameObject.AddComponent<BoxCollider2D>();
                rig.bite.size = new Vector2(1.1f, .8f);
                rig.bite.isTrigger = true;
                // Chỉ truy vấn hình hộp ở AE_BiteHit, không gây va chạm liên tục.
                rig.bite.enabled = false;
                var neck = Node(scene, boxes, "NeckHurtbox", -.65f, .65f);
                rig.neck = neck.gameObject.AddComponent<BoxCollider2D>();
                rig.neck.size = new Vector2(.65f, .7f);
                rig.neck.isTrigger = true;

                // Miệng lúc cắn thấp hơn lúc phun độc. Hai tọa độ lấy từ khung 05 tương ứng.
                rig.biteMouth = Node(scene, facing, "BiteMouthPoint", -1.01f, .33f);
                rig.poisonMouth = Node(scene, facing, "MouthPoint", -1f, .76f);
                rig.biteVFX = Node(scene, facing, "BiteVFXPoint", -1.15f, .5f);
                rig.frontGroundCheck = Node(scene, facing, "FrontGroundCheck", -1.2f, -.05f);
                var sensors = Node(scene, root, "Sensors");
                rig.groundCheck = Node(scene, sensors, "GroundCheck", 0f, -.05f);
                rig.healthAnchor = Node(scene, root, "HealthAnchor", 0f, 1.8f);
                rig.Face(-1);
                Check(PrefabUtility.SaveAsPrefabAsset(root.gameObject, Path), Path);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
            Verify();
        }

        private static void At(Transform point, Transform root, float x, float y)
        {
            Check(point && Vector3.Distance(point.position, root.TransformPoint(x, y, 0f)) < .0001f,
                point ? point.name : "thiếu mốc");
        }

        // Lấy mẫu đúng giữa khung số 5 tránh sai số tại ranh giới hai sprite.
        private static void Sample(JadeSerpentRig rig, string clipName, float time, string spriteName)
        {
            var clip = Load<AnimationClip>(Clips + clipName + ".anim");
            clip.SampleAnimation(rig.animator.gameObject, time);
            var render = rig.animator.GetComponent<SpriteRenderer>();
            Check(render.sprite && render.sprite.name == "JadeSerpent_" + clipName + "_" + spriteName,
                clipName + " sprite " + spriteName);
        }

        [MenuItem("Tools/Thanh Xà/Kiểm tra prefab Thanh Xà")]
        public static void Verify()
        {
            Check(!EditorApplication.isPlayingOrWillChangePlaymode, "chế độ chỉnh sửa");
            var prefab = Load<GameObject>(Path);
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var rig = instance.GetComponent<JadeSerpentRig>();
                Check(rig && rig.body && rig.neck && rig.bite && rig.facingRoot && rig.animator &&
                      rig.relay && rig.config && rig.config == Load<JadeSerpentConfig>(ConfigPath), "tham chiếu");
                var root = rig.transform;
                Check(root.localScale == Vector3.one && rig.Facing == -1 && instance.CompareTag("Enemy") &&
                      instance.layer == Layer("Enemy") && rig.playerMask.value == (1 << Layer("Player")) &&
                      rig.groundMask.value == (1 << Layer("Ground")), "layer và hướng gốc");
                var rb = instance.GetComponent<Rigidbody2D>();
                Check(rb && rb.simulated && rb.bodyType == RigidbodyType2D.Dynamic && rb.gravityScale == 3f &&
                      rb.constraints == RigidbodyConstraints2D.FreezeRotation &&
                      rb.collisionDetectionMode == CollisionDetectionMode2D.Continuous, "Rigidbody2D");
                Check(rig.body.enabled && !rig.body.isTrigger && rig.body.size == new Vector2(2f, .48f) &&
                      rig.body.offset == new Vector2(0f, .24f) && rig.body.transform == root, "thân");
                Check(rig.neck.enabled && rig.neck.isTrigger && rig.neck.size == new Vector2(.65f, .7f) &&
                      rig.neck.gameObject.layer == Layer("Enemy"), "cổ");
                Check(!rig.bite.enabled && rig.bite.isTrigger && rig.bite.size == new Vector2(1.1f, .8f) &&
                      rig.bite.gameObject.layer == Layer("EnemyAttack"), "vùng cắn");
                var visual = rig.animator.transform;
                var render = visual.GetComponent<SpriteRenderer>();
                Check(render && render.sprite && render.sprite.name == "JadeSerpent_01_Idle_01" &&
                      !render.flipX && render.color == Color.white && render.sharedMaterial == Load<Material>(MaterialPath) &&
                      visual.localScale == Vector3.one * .55f && !rig.animator.applyRootMotion &&
                      rig.animator.cullingMode == AnimatorCullingMode.AlwaysAnimate &&
                      rig.animator.runtimeAnimatorController == Load<RuntimeAnimatorController>(ControllerPath) &&
                      rig.relay.transform == visual, "Visual");
                Check(rig.InBiteRange(1.8f) && !rig.InBiteRange(1.801f) && !rig.InPoisonRange(1.999f) &&
                      rig.InPoisonRange(2f) && rig.InPoisonRange(6.5f) && !rig.InPoisonRange(6.501f), "tầm đánh");
                foreach (var clip in rig.animator.runtimeAnimatorController.animationClips)
                    foreach (var signal in AnimationUtility.GetAnimationEvents(clip))
                        Check(typeof(JadeSerpentAnimationEvents).GetMethod(signal.functionName,
                            new[] { typeof(AnimationEvent) }) != null, signal.functionName);
                foreach (var dir in new[] { -1, 1 })
                {
                    rig.Face(dir);
                    Check(rig.Facing == dir && !render.flipX, "hướng");
                    At(visual, root, 0, -.352f);
                    At(rig.bite.transform, root, dir * 1.15f, .5f);
                    At(rig.neck.transform, root, dir * .65f, .65f);
                    At(rig.biteVFX, root, dir * 1.15f, .5f);
                    At(rig.frontGroundCheck, root, dir * 1.2f, -.05f);
                    At(rig.groundCheck, root, 0f, -.05f);
                    At(rig.healthAnchor, root, 0f, 1.8f);
                    Sample(rig, "04_Attack", 4.5f / 12f, "05");
                    At(rig.biteMouth, root, dir * 1.01f, .33f);
                    Sample(rig, "05_Skill", 4.5f / 12f, "05");
                    At(rig.poisonMouth, root, dir * 1f, .76f);
                    Sample(rig, "08_Death", 7.5f / 12f, "08");
                    Check(Mathf.Abs(visual.TransformPoint(0f, .64f, 0f).y - root.position.y) < .0001f,
                        "tiếp đất");
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
            Debug.Log("Thanh Xà Prefab OK | 2 hướng | Attack 05 | Skill 05 | Death 08 | 1.8 / 2–6.5");
        }
    }
}
