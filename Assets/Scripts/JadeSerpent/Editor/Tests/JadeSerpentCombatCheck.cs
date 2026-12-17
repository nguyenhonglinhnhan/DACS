using System;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JadeSerpentGame.Editor
{
    // Chỉ chạy khi chọn menu. Dùng scene thử riêng, không chạm Player hoặc Ground trong TestScene.
    [InitializeOnLoad]
    internal static class JadeSerpentCombatCheck
    {
        private const string Key = "DACS.JadeSerpent.CombatCheck";
        private const string ScenePath = JadeSerpentCombatBuilder.Root + "/Editor/Tests/ThanhXaCombatCheck.unity";
        private static IEnumerator steps;
        private static double timeout;
        private static bool previousBackground;
        private static string step;
        private static int passed;

        static JadeSerpentCombatCheck()
        {
            EditorApplication.playModeStateChanged += OnMode;
        }

        [MenuItem("Tools/Thanh Xà/Chạy thử AI trong scene riêng")]
        private static void Start()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            JadeSerpentCombatBuilder.Verify();
            JadeSerpentHealthBuilder.Verify();
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                var active = SceneManager.GetActiveScene();
                var test = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                try
                {
                    if (!EditorSceneManager.SaveScene(test, ScenePath))
                        throw new InvalidOperationException("Không lưu được scene thử.");
                }
                finally
                {
                    SceneManager.SetActiveScene(active);
                    EditorSceneManager.CloseScene(test, true);
                }
            }

            var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (!asset) throw new InvalidOperationException(ScenePath);
            Launch(asset, false);
        }

        [MenuItem("Tools/Thanh Xà/Thử giao chiến trong TestScene")]
        private static void StartTestScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != JadeSerpentSceneBuilder.ScenePath || SceneManager.sceneCount != 1 ||
                !UnityEngine.Object.FindFirstObjectByType<JadeSerpentAI>())
                throw new InvalidOperationException("Chỉ mở TestScene đã đặt Thanh Xà trước khi thử.");
            JadeSerpentCombatBuilder.Verify();
            JadeSerpentHealthBuilder.Verify();
            // Kiểm tra vị trí gốc trong Edit Mode, trước khi quái khác bắt đầu truy đuổi.
            Physics2D.SyncTransforms();
            var rig = UnityEngine.Object.FindFirstObjectByType<JadeSerpentRig>();
            var taotie = UnityEngine.Object.FindFirstObjectByType<TaotieBoss.TaotieAI>();
            if (!taotie ||
                rig.body.bounds.Intersects(taotie.GetComponent<Collider2D>().bounds))
                throw new InvalidOperationException("Kiểm tra lại khoảng cách ban đầu giữa các quái mặt đất.");
            Debug.Log("Thanh Xà SCENE OK | Thân Thanh Xà tách khỏi Taotie trước Play Mode");
            Launch(null, true);
        }

        private static void Launch(SceneAsset asset, bool useTestScene)
        {
            SessionState.SetBool(Key + ".testScene", useTestScene);
            var old = EditorSceneManager.playModeStartScene;
            SessionState.SetString(Key + ".previous", old ? AssetDatabase.GetAssetPath(old) : "");
            SessionState.SetBool(Key, true);
            EditorSceneManager.playModeStartScene = asset;
            EditorApplication.EnterPlaymode();
        }

        private static void RestoreStartScene()
        {
            string path = SessionState.GetString(Key + ".previous", "");
            EditorSceneManager.playModeStartScene = path.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        }

        private static void OnMode(PlayModeStateChange mode)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (mode == PlayModeStateChange.EnteredEditMode)
            {
                RestoreStartScene();
                SessionState.EraseBool(Key);
                SessionState.EraseBool(Key + ".testScene");
                SessionState.EraseString(Key + ".previous");
                return;
            }
            if (mode == PlayModeStateChange.ExitingPlayMode)
            {
                if (steps != null || timeout > 0) Application.runInBackground = previousBackground;
                timeout = 0;
                EditorApplication.update -= Tick;
                steps = null;
                return;
            }
            if (mode != PlayModeStateChange.EnteredPlayMode) return;
            RestoreStartScene();
            bool useTestScene = SessionState.GetBool(Key + ".testScene", false);
            if (SceneManager.GetActiveScene().path != (useTestScene ? JadeSerpentSceneBuilder.ScenePath : ScenePath))
            {
                Debug.LogError("Thanh Xà QA: không đúng scene thử.");
                EditorApplication.ExitPlaymode();
                return;
            }
            passed = 0;
            step = "khởi tạo";
            steps = useTestScene ? RunTestScene() : Run();
            // Chỉ chạy nền trong phiên QA. Khi Unity ngừng mô phỏng, đồng hồ
            // Play Mode cũng dừng để tránh báo lỗi giả do chuyển cửa sổ.
            previousBackground = Application.runInBackground;
            Application.runInBackground = true;
            timeout = Time.unscaledTimeAsDouble + 45;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isPaused || steps == null) return;
            try
            {
                if (Time.unscaledTimeAsDouble >= timeout) throw new TimeoutException(step);
                if (steps.MoveNext()) return;
                Debug.Log($"Thanh Xà QA PASS | {passed} kiểm tra Play Mode");
            }
            catch (Exception error)
            {
                Debug.LogError($"Thanh Xà QA FAIL | {step} | {error}");
            }
            steps = null;
            EditorApplication.update -= Tick;
            EditorApplication.ExitPlaymode();
        }

        private static void Expect(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(label);
            passed++;
            Debug.Log("Thanh Xà QA OK | " + label);
        }

        private static GameObject Box(string name, Vector2 center, Vector2 size)
        {
            var go = new GameObject(name);
            go.layer = LayerMask.NameToLayer("Ground");
            go.transform.position = center;
            go.AddComponent<BoxCollider2D>().size = size;
            return go;
        }

        private static PlayerController MakePlayer()
        {
            // Sao chép kích thước collider thân và độ lệch gốc đang dùng trong TestScene.
            var go = new GameObject("Player");
            go.SetActive(false);
            go.tag = "Player";
            go.layer = LayerMask.NameToLayer("Player");
            var body = go.AddComponent<Rigidbody2D>();
            body.constraints = RigidbodyConstraints2D.FreezeAll;
            var box = go.AddComponent<BoxCollider2D>();
            box.offset = new Vector2(-.17929816f, -.77322185f);
            box.size = new Vector2(.50022745f, .9535563f);
            go.AddComponent<SpriteRenderer>();
            var animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                AssetDatabase.GUIDToAssetPath("1cae1f606b127e34691a1c948761d6b4"));
            var player = go.AddComponent<PlayerController>();
            var hit = new GameObject("HitBox");
            hit.transform.SetParent(go.transform, false);
            hit.layer = go.layer;
            player.hitBox = hit.AddComponent<BoxCollider2D>();
            player.hitBox.isTrigger = true;
            player.groundCheck = new GameObject("GroundCheck").transform;
            player.groundCheck.SetParent(go.transform, false);
            player.groundCheck.localPosition = Vector3.down * 1.25f;
            player.groundLayer = LayerMask.GetMask("Ground");
            go.SetActive(true);
            return player;
        }


        // Chạy trên chính các đối tượng TestScene, không dịch chuyển hoặc tắt những quái khác.
        private static IEnumerator RunTestScene()
        {
            step = "giao chiến trong TestScene";
            var input = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            var actors = UnityEngine.Object.FindObjectsByType<JadeSerpentAI>(FindObjectsSortMode.None);
            Expect(input && actors.Length == 1 && GameObject.Find("Ground"), "TestScene có Player, Ground và đúng một Thanh Xà");
            var ai = actors[0];
            var rig = ai.GetComponent<JadeSerpentRig>();
            var hp = ai.GetComponent<JadeSerpentHealth>();
            var group = ai.GetComponentInChildren<CanvasGroup>();
            var bird = UnityEngine.Object.FindFirstObjectByType<KunPengAI>();
            var serpent = UnityEngine.Object.FindFirstObjectByType<DengsheAI>();
            var taotie = UnityEngine.Object.FindFirstObjectByType<TaotieBoss.TaotieAI>();
            Expect(bird && serpent && taotie, "Cùng scene với KunPeng, Dengshe và Taotie");
            float floor = GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.y;
            float end = Time.time + .14f;
            while (Time.time < end) yield return null;
            Expect(Mathf.Abs(rig.body.bounds.min.y - floor) < .05f && ai.GetComponent<JadeSerpentMovement>().Grounded,
                $"Đứng trên sàn tại {ai.transform.position:F3}");
            Expect((rig.body.excludeLayers.value & (1 << taotie.gameObject.layer)) != 0,
                "Thân rắn lọc va chạm đẩy từ quái cùng phe");

            // Phát hoạt ảnh và coroutine đánh thật, bỏ bước ghi hồ sơ cho đòn tự động.
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var playerType = typeof(PlayerController);
            playerType.GetField("comboStep", flags).SetValue(input, 1);
            input.StartCoroutine((IEnumerator)playerType.GetMethod("AttackRoutine", flags).Invoke(input, null));
            end = Time.time + .45f;
            while (hp.HP == hp.MaxHP && Time.time < end) yield return null;
            Expect(Mathf.Abs(hp.HP - (hp.MaxHP - input.combo1Damage * .95f)) < .01f,
                $"Combo 1 của Player trong TestScene trúng một lần, còn {hp.HP:F2} HP");
            bool visible = false, fired = false;
            float attackStartX = ai.transform.position.x;
            var target = (TaotieBoss.ITaotieTarget)input;
            end = Time.time + 4f;
            while (Time.time < end)
            {
                visible |= ai.Engaged && group.alpha > .5f;
                fired |= ai.State == JadeSerpentState.PoisonSkill || ai.State == JadeSerpentState.Bite;
                if (input.TryGetComponent<JadeSerpentPoison>(out var poison) && poison.enabled) break;
                yield return null;
            }
            Debug.Log($"Thanh Xà TRACE | {ai.State} X={ai.transform.position.x:F2} Player={target.Hurtbox.bounds.center:F2} HP={input.CurrentHealth}");
            Expect(visible && fired, "Phát hiện Player, hiện thanh máu và phản công");
            Expect(Mathf.Abs(ai.transform.position.x - attackStartX) < .1f,
                "Không bị đẩy qua Player khi chuẩn bị và ra đòn");
            Expect(input.TryGetComponent<JadeSerpentPoison>(out var status) && status.enabled,
                "Player nhận đòn kèm độc của Thanh Xà khi các quái khác cùng hoạt động");
            Expect(bird.isActiveAndEnabled && serpent.isActiveAndEnabled &&
                   taotie.isActiveAndEnabled && input.isActiveAndEnabled, "Player và ba AI tiếp tục hoạt động");
        }

        private static IEnumerator Run()
        {
            CheckSharedBrain();
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(JadeSerpentCombatBuilder.Actor);
            var config = UnityEngine.Object.Instantiate(source.GetComponent<JadeSerpentRig>().config);
            // Các phép đo sát thương dùng vị trí cố định. Tuần tra được kiểm tra riêng.
            config.patrolSpeed = 0f;
            try
            {
                var checks = RunCombat(config);
                while (checks.MoveNext()) yield return checks.Current;
            }
            finally { UnityEngine.Object.Destroy(config); }
        }

        private static void CheckSharedBrain()
        {
            var player = new GameObject("BrainTestPlayer");
            var enemy = new GameObject("BrainTestEnemy");
            player.SetActive(false);
            var tracker = player.AddComponent<PlayerActionTracker>();
            tracker.useSaveFile = false;
            tracker.showDebug = false;
            player.SetActive(true);
            try
            {
                var brain = AdaptiveBrain.For(enemy.transform);
                brain.mistakeChance = 0f;
                for (int i = 0; i < 8; i++) tracker.Record(PlayerAction.Melee);
                Expect(brain.EvaluateDecision(player.transform, 1f, 1f, 2f, true, false, false) == LearnedAction.Dodge,
                    "Bộ não chung chọn né khi người chơi thường đánh gần");
                Expect(brain.EvaluateDecision(player.transform, 1f, 1f, 2f, true, false, false) == LearnedAction.Default,
                    "Bộ não chung tôn trọng hồi chiêu né");
                tracker.Record(PlayerAction.Melee, 1f, 0, 0f);
                Expect(brain.EvaluateDecision(player.transform, 1f, 1f, 2f, false, true, false) == LearnedAction.Counter,
                    "Bộ não chung phản đòn khi người chơi hồi chiêu");
                brain.useAdaptiveAI = false;
                Expect(brain.EvaluateDecision(player.transform, 1f, 1f, 2f, true, true, true) == LearnedAction.Default,
                    "Có thể tắt bộ não thích nghi");
            }
            finally
            {
                UnityEngine.Object.Destroy(player);
                UnityEngine.Object.Destroy(enemy);
            }
        }

        private static IEnumerator RunCombat(JadeSerpentConfig combatConfig)
        {
            var camera = new GameObject("QA Camera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 3.5f;
            camera.transform.position = new Vector3(-2f, 1.4f, -10f);
            Box("Ground", new Vector2(0f,-.5f), new Vector2(36f,1f));
            var wall = Box("Wall", new Vector2(-2,1), new Vector2(.25f,2));
            wall.SetActive(false);
            var player = MakePlayer();
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(JadeSerpentCombatBuilder.Actor);
            var enemy = UnityEngine.Object.Instantiate(source, new Vector3(0, .025f, 0), Quaternion.identity);
            var ai = enemy.GetComponent<JadeSerpentAI>();
            var rig = enemy.GetComponent<JadeSerpentRig>();
            rig.config = combatConfig;
            var combat = enemy.GetComponent<JadeSerpentCombat>();
            void Place(float dx, float height = 0)
            {
                player.rb.position = new Vector2(enemy.transform.position.x + dx + .17929816f, height + 1.25f);
                Physics2D.SyncTransforms();
            }
            Place(-8.25f);
            float end = Time.time + 1.15f;
            while (Time.time < end) yield return null;
            Expect(ai.State == JadeSerpentState.Idle && Mathf.Abs(enemy.transform.position.x) < .02f, "Đứng yên ngoài tầm");
            wall.SetActive(true);
            Place(-3.5f);
            end = Time.time + .42f;
            while (Time.time < end) yield return null;
            Expect(!ai.Engaged && player.CurrentHealth == 100, "Tường chắn tầm nhìn");
            wall.SetActive(false);
            Place(-6.9f);
            step = "trườn và phun độc bên trái";
            end = Time.time + 2f;
            while (!combat.ProjectileActive && Time.time < end) yield return null;
            Expect(enemy.transform.position.x < -.1f && rig.Facing == -1, "Trườn về đúng hướng");
            Expect(combat.ProjectileActive && ai.State == JadeSerpentState.PoisonSkill, "Đạn rời miệng qua AE_FirePoison");
            // Ra khỏi tầm trước khi quái hết hồi chiêu để đo toàn bộ cú lướt kế tiếp.
            Place(-5.9f, 1.5f);
            end = Time.time + .90f;
            while (Time.time < end) yield return null;
            Place(-10.5f, 1.5f);
            end = Time.time + .60f;
            while (Time.time < end) yield return null;
            Expect(player.CurrentHealth == 100 && !combat.ProjectileActive, $"Nhảy qua đạn, HP {player.CurrentHealth}, đạn đang bay {combat.ProjectileActive}");

            step = "lướt và cắn";
            Expect(ai.State == JadeSerpentState.Idle, $"Tách tình huống lướt, trạng thái {ai.State}");
            float start = enemy.transform.position.x;
            Place(-3.5f);
            end = Time.time + 1f;
            while (ai.State != JadeSerpentState.Dash && Time.time < end) yield return null;
            Expect(ai.State == JadeSerpentState.Dash, "Lướt khi phun độc đang hồi");
            while (ai.State == JadeSerpentState.Dash) yield return null;
            float dash = start - enemy.transform.position.x;
            Debug.Log($"Thanh Xà QA DASH | đầu {start:F3}, cuối {enemy.transform.position.x:F3}, HP {player.CurrentHealth}");
            Expect(dash > 1.4f && dash <= 2.03f && player.CurrentHealth == 100, $"Lướt {dash:F2}, không gây sát thương");
            end = Time.time + 2.4f;
            while (player.CurrentHealth == 100 && Time.time < end) yield return null;
            Expect(player.CurrentHealth == 80, $"Cắn đúng một lần, HP {player.CurrentHealth}");
            Place(-8.5f);
            end = Time.time + 3.18f;
            while (Time.time < end) yield return null;
            Expect(player.CurrentHealth == 68, $"Ba nhịp độc, HP {player.CurrentHealth}");

            step = "đổi phía và trúng độc";
            Place(4.6f);
            end = Time.time + 2.5f;
            while (player.CurrentHealth == 68 && Time.time < end) yield return null;
            Expect(rig.Facing == 1 && player.CurrentHealth == 53, $"Đạn bên phải gây 15, HP {player.CurrentHealth}");
            step = "né cú cắn và lặp đòn";
            Place(1.55f);
            end = Time.time + 1.8f;
            while (ai.State != JadeSerpentState.Bite && Time.time < end) yield return null;
            Expect(ai.State == JadeSerpentState.Bite, "Bắt đầu cắn lần tiếp theo");
            Place(1.55f, 1.45f);
            while (ai.State == JadeSerpentState.Bite) yield return null;
            Expect(player.CurrentHealth >= 45, $"Nhảy né cú cắn, HP {player.CurrentHealth}");
            Place(1.55f);
            end = Time.time + 2.6f;
            while (player.CurrentHealth > 40 && Time.time < end) yield return null;
            Expect(player.CurrentHealth <= 33 && player.CurrentHealth >= 21, $"Có thể cắn lại sau hồi chiêu, HP {player.CurrentHealth}");

            // Kiểm tra tiếp trên cùng prefab, chờ hồi cắn và hết độc cũ.
            step = "thanh máu và nhận đòn từ PlayerController";
            var health = enemy.GetComponent<JadeSerpentHealth>();
            var ui = enemy.GetComponentInChildren<BossUI.SharedWorldHealthBar>();
            var group = ui.GetComponent<CanvasGroup>();
            var bar = ui.GetComponent<RectTransform>();
            bool Near(float a, float b) => Mathf.Abs(a - b) < .01f;
            bool Playing(string clip) => rig.animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer." + clip);
            Place(-9f);
            end = Time.time + 3.4f;
            while (Time.time < end) yield return null;
            Expect(Near(health.HP, 250f) && Near(health.MaxHP, 250f) && Near(ui.hpMask.rect.width, 630f),
                "Khởi tạo 250 HP và đầy thanh xanh");
            Expect(ai.State == JadeSerpentState.Idle && group.alpha == 0f, "Ẩn thanh khi ngoài giao tranh");

            // Dùng hàm và thông số sát thương thực của DACS, không phát thao tác bàn phím.
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var deal = typeof(PlayerController).GetMethod("DealDamage", flags);
            var combo = typeof(PlayerController).GetField("comboStep", flags);
            var air = typeof(PlayerController).GetField("isAirAttack", flags);
            player.enemyLayer = LayerMask.GetMask("Enemy");
            void Strike(int index, bool aerial = false, int facing = 1)
            {
                player.hitBox.transform.localPosition = new Vector3(.62f * facing, -.34f, 0);
                Physics2D.SyncTransforms();
                combo.SetValue(player, index);
                air.SetValue(player, aerial);
                deal.Invoke(player, null);
                combo.SetValue(player, 0);
                air.SetValue(player, false);
            }

            Place(-1.55f);
            end = Time.time + 1.4f;
            while (ai.State != JadeSerpentState.Bite && Time.time < end) yield return null;
            Expect(ai.State == JadeSerpentState.Bite, "Thanh Xà bắt đầu cắn trước khi trúng đòn");
            end = Time.time + .11f;
            while (Time.time < end) yield return null;
            int initial = player.CurrentHealth;
            Expect(group.alpha > 0f && bar.lossyScale.x > 0f && bar.position.y > rig.body.bounds.max.y,
                "Thanh máu hiện phía trên khi giao tranh");
            Strike(1);
            Expect(player.hitBox.bounds.Intersects(rig.body.bounds) && player.hitBox.bounds.Intersects(rig.neck.bounds) &&
                   Near(health.HP, 245.25f), $"Đòn 1 chạm thân và cổ chỉ tính một lần, HP {health.HP:F2}");
            Expect(ai.State == JadeSerpentState.Hurt && ui.hpMask.rect.width < ui.damageMask.rect.width &&
                   Near(ui.damageMask.rect.width, 630f), "Hurt và phần sát thương màu vàng giữ mốc cũ");
            end = Time.time + .10f;
            while (Time.time < end) yield return null;
            Expect(Playing("Hurt"), "Animator phát Hurt");
            Place(-1.55f, .20f);
            var hurtId = ai.ActionId;
            Strike(2);
            Expect(!player.hitBox.bounds.Intersects(rig.body.bounds) && Near(health.HP, 233.85f) &&
                   ai.ActionId == hurtId, $"Đòn 2 chỉ trúng cổ, trừ HP trong thời gian chờ phản ứng, HP {health.HP:F2}");
            end = Time.time + .47f;
            while (Time.time < end) yield return null;
            Expect(initial == player.CurrentHealth && Near(ui.hpMask.rect.width, ui.damageMask.rect.width) &&
                   Near(ui.hpMask.rect.width, 630f * health.HP / health.MaxHP), "Ngắt cú cắn và thu phần vàng về đúng HP");

            step = "đánh bật hai hướng";
            Place(-1.55f);
            float from = enemy.transform.position.x;
            Strike(3);
            Expect(ai.State == JadeSerpentState.Knockback && Near(health.HP, 210.10f),
                $"Đòn 3 đánh bật, HP {health.HP:F2}");
            end = Time.time + .12f;
            while (Time.time < end) yield return null;
            Expect(Playing("Knockback"), "Animator phát Knockback");
            end = Time.time + .35f;
            while (Time.time < end) yield return null;
            float delta = enemy.transform.position.x - from;
            Expect(delta > .75f && delta <= 1.22f, $"Đẩy sang phải {delta:F2} đơn vị");
            Place(1.4f, .18f);
            end = Time.time + 1.5f;
            while (rig.Facing != 1 && Time.time < end) yield return null;
            Expect(rig.Facing == 1 && bar.lossyScale.x > 0f && Near(bar.position.x, enemy.transform.position.x),
                "Đổi hướng không lật thanh máu");
            from = enemy.transform.position.x;
            Strike(0, true, -1);
            Expect(ai.State == JadeSerpentState.Knockback && Near(health.HP, 193f), $"Đòn trên không, HP {health.HP:F2}");
            Place(-9f);
            end = Time.time + .48f;
            while (Time.time < end) yield return null;
            delta = from - enemy.transform.position.x;
            Expect(delta > .75f && delta <= 1.22f, $"Đẩy sang trái {delta:F2} đơn vị");

            step = "kết liễu và khung chết";
            Place(5.4f);
            end = Time.time + 3f;
            while (!combat.ProjectileActive && Time.time < end) yield return null;
            Expect(combat.ProjectileActive, "Đã phun đạn trước khi bị kết liễu");
            int deaths = 0;
            health.Died += () => deaths++;
            Place(1.4f);
            player.combo3Damage = 999; // Chỉ thay đổi Player thử trong scene tạm.
            Strike(3, false, -1);
            Expect(!health.IsAlive && health.HP == 0f && ai.State == JadeSerpentState.Death &&
                   !combat.ProjectileActive && !ai.Engaged && !rig.neck.enabled, "HP về 0, hủy đạn và dừng chiến đấu");
            Expect(health.TakeDamage(20, Vector2.zero) == 0f && deaths == 1 &&
                   !ui.hpMask.gameObject.activeSelf && !ui.damageMask.gameObject.activeSelf,
                   "Chỉ chết một lần, thanh máu rỗng");
            end = Time.time + .14f;
            while (Time.time < end) yield return null;
            Expect(Playing("Death") && group.alpha > 0f, "Animator phát Death, còn khung thanh máu");
            end = Time.time + .68f;
            while (Time.time < end) yield return null;
            Expect(group.alpha == 0f && Playing("Death") && rig.animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= .99f &&
                   enemy.activeSelf && Mathf.Abs(enemy.transform.position.y) < .08f, "Ẩn UI và giữ khung chết cuối trên mặt đất");
            end = Time.time + 1.7f;
            while (enemy.activeSelf && Time.time < end) yield return null;
            Expect(!enemy.activeSelf && deaths == 1 && ai.State == JadeSerpentState.Death,
                "Ẩn xác sau thời gian giữ, không quay lại Idle");


            step = "học hồ sơ chiến đấu";
            enemy = UnityEngine.Object.Instantiate(source, new Vector3(0, .025f, 0), Quaternion.identity);
            ai = enemy.GetComponent<JadeSerpentAI>();
            rig = enemy.GetComponent<JadeSerpentRig>();
            rig.config = combatConfig;
            Place(-8.5f);
            end = Time.time + 1.05f;
            while (Time.time < end) yield return null;
            var profile = UnityEngine.Object.FindFirstObjectByType<MonsterLearningDirector>();
            Expect(profile && UnityEngine.Object.FindObjectsByType<MonsterLearningDirector>(FindObjectsSortMode.None).Length == 1,
                   "Chỉ dùng một bộ nhớ chung MonsterLearningDirector");
            var decide = typeof(JadeSerpentAI).GetMethod("Decide", flags);
            var observed = typeof(MonsterLearningDirector).GetField("PlayerAttackObserved",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var target = player.GetComponent<BoxCollider2D>();
            void AskAI() => decide.Invoke(ai, new object[] { target });
            int initialCount = MonsterLearningDirector.Attacks;
            float initialAir = MonsterLearningDirector.AerialRatio;
            float initialHeavy = MonsterLearningDirector.HeavyComboRatio;
            // Giả lập lịch sử màn trước trong RAM, hoàn nguyên trước khi Unity vẽ khung kế tiếp.
            // Không gọi RecordPlayerAttack, ResetProfile hoặc thay đổi PlayerPrefs.
            using (var so = new SerializedObject(profile))
            {
                var count = so.FindProperty("attacks");
                var airHits = so.FindProperty("aerialAttacks");
                var heavy = so.FindProperty("heavyComboAttacks");
                int oldAir = airHits.intValue, oldHeavy = heavy.intValue;
                void SetProfile(int n, int a, int h)
                {
                    count.intValue = n;
                    airHits.intValue = a;
                    heavy.intValue = h;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                try
                {
                    SetProfile(3, 3, 0);
                    Expect(!MonsterLearningDirector.PrefersAerial, "Chưa kết luận thói quen khi mới thấy 3 đòn");
                    SetProfile(10, 7, 0);
                    Place(-1.55f, 1.45f);
                    AskAI();
                    Expect(ai.Engaged && ai.CurrentResponse == JadeSerpentAI.Response.WaitForLanding &&
                           ai.State == JadeSerpentState.Idle, "7/10 đòn trên không, chờ hạ thấp thay vì cắn hụt");
                    SetProfile(10, 0, 4);
                    Place(-3.4f);
                    typeof(JadeSerpentAI).GetField("poisonReady", flags).SetValue(ai, Time.time + 1f);
                    AskAI();
                    Expect(ai.CurrentResponse == JadeSerpentAI.Response.HoldForPoison,
                        "4/10 đòn combo nặng, giữ khoảng cách khi độc sắp hồi");
                    Place(-1.55f);
                    wall.transform.position = new Vector3(1.55f, 1f, 0f);
                    wall.SetActive(true);
                    Physics2D.SyncTransforms();
                    Expect(!ai.GetComponent<JadeSerpentMovement>().CanRetreat(1, .9f), "Tường phía sau chặn đường lùi");
                    wall.SetActive(false);
                    Physics2D.SyncTransforms();
                    var notify = (Action<Transform,int,bool>)observed.GetValue(null);
                    notify(player.transform, 2, false);
                    AskAI();
                    Expect(ai.CurrentResponse == JadeSerpentAI.Response.BackOff,
                           "Nhận sự kiện combo chung và chọn lùi trước áp lực cận chiến");
                }
                finally { SetProfile(initialCount, oldAir, oldHeavy); }
            }
            Expect(initialCount == MonsterLearningDirector.Attacks && initialAir == MonsterLearningDirector.AerialRatio &&
                   initialHeavy == MonsterLearningDirector.HeavyComboRatio, "Hồ sơ học thực được giữ nguyên sau thử nghiệm");
            float startX = enemy.transform.position.x;
            end = Time.time + .42f;
            while (Time.time < end) yield return null;
            float gap = enemy.transform.position.x - startX;
            Expect(gap > .58f && gap <= .92f && rig.Facing == -1, $"Lùi được {gap:F2} đơn vị, vẫn nhìn Player");

        }
    }
}
