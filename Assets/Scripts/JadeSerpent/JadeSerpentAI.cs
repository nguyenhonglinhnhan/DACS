//using TaotieBoss;
//using UnityEngine;

//namespace JadeSerpentGame
//{
//    /// <summary>Quyết định chiến đấu của Thanh Xà. Chỉ các sự kiện Animator mới phát đòn.</summary>
//    [DisallowMultipleComponent]
//    [RequireComponent(typeof(JadeSerpentRig), typeof(JadeSerpentMovement), typeof(JadeSerpentCombat))]
//    public sealed class JadeSerpentAI : MonoBehaviour
//    {
//        private JadeSerpentRig rig;
//        private Rigidbody2D body;
//        private JadeSerpentMovement movement;
//        private JadeSerpentCombat combat;
//        private ITaotieTarget player;
//        private JadeSerpentConfig Config => rig.config;
//        private float biteReady, poisonReady, dashReady, decideAt, searchAt, endAt;
//        private int motion, direction;
//        private JadeSerpentHealth health;
//        private float nextHurt, pressureUntil, retreatReady;
//        private float patrolOrigin;
//        private int patrolDirection;

//        // Thông tin để kiểm tra quyết định đang chạy mà không sửa hồ sơ chung.
//        public enum Response { Normal, WaitForLanding, BackOff, HoldForPoison }
//        public Response CurrentResponse { get; private set; }
//        private bool started, released, dashStopped, finished;
//        private long actionId;

//        public JadeSerpentState State { get; private set; }
//        public bool Engaged { get; private set; }
//        public long ActionId => actionId;
//        private AdaptiveBrain brain;
//        private LearnedAction learned;
//        private void Awake()
//        {
//            brain = GetComponent<AdaptiveBrain>();
//            rig = GetComponent<JadeSerpentRig>();
//            health = GetComponent<JadeSerpentHealth>();
//            movement = GetComponent<JadeSerpentMovement>();
//            combat = GetComponent<JadeSerpentCombat>();
//            body = GetComponent<Rigidbody2D>();
//        }

//        private void Start()
//        {
//            if (started || State == JadeSerpentState.Death) return;
//            started = true;
//            patrolOrigin = body.position.x;
//            patrolDirection = rig.Facing;
//            Begin();
//        }

//        private void OnEnable()
//        {
//            if (health)
//            {
//                health.Damaged += React;
//                health.Died += Die;
//            }
//            MonsterLearningDirector.PlayerAttackObserved += ObserveAttack;
//            if (started && State != JadeSerpentState.Death) Begin();
//        }

//        private void Begin()
//        {
//            if (!rig.config || !rig.animator || !rig.animator.runtimeAnimatorController || !rig.relay)
//            {
//                Debug.LogError("Thanh Xà thiếu cấu hình hoặc Animator.", this);
//                enabled = false;
//                return;
//            }
//            rig.relay.Bind(AnimationSignal);
//            decideAt = searchAt = biteReady = poisonReady = dashReady = 0f;
//            pressureUntil = retreatReady = 0f;
//            CurrentResponse = Response.Normal;
//            motion = 0;
//            Engaged = false;
//            Enter(JadeSerpentState.Spawn);
//        }

//        // PlayerController đã ghi đòn vào bộ nhớ chung. Chỉ nghe sự kiện, không ghi lại.
//        // Một đòn ở xa hoặc ở phía bên kia tường không kích hoạt phản ứng cục bộ.
//        private void ObserveAttack(Transform attacker, int comboStep, bool airborne)
//        {
//            if (!Engaged || airborne || State == JadeSerpentState.Death ||
//                !JadeSerpentCombat.Alive(player) || attacker != player.TargetTransform) return;
//            var target = player.Hurtbox;
//            if (rig.HorizontalDistance(target) > 2.35f ||
//                !combat.Clear(rig.body.bounds.center, target.bounds.center)) return;
//            if ((comboStep >= 2 && MonsterLearningDirector.PrefersHeavyCombo) ||
//                MonsterLearningDirector.IsAggressive)
//                pressureUntil = Time.time + 1.15f;
//        }

//        private void OnDisable()
//        {
//            if (health)
//            {
//                health.Damaged -= React;
//                health.Died -= Die;
//            }
//            MonsterLearningDirector.PlayerAttackObserved -= ObserveAttack;
//            if (rig && rig.relay) rig.relay.Bind(null);
//            if (movement) movement.Stop();
//            player = null;
//            Engaged = false;
//        }

//        // PlayerController của DACS cung cấp cả collider thân và API nhận đòn qua ITaotieTarget.
//        // Tìm lại khi Player hồi sinh, không tìm đối tượng toàn scene trong mỗi Update.
//        private bool Acquire()
//        {
//            if (JadeSerpentCombat.Alive(player)) return true;
//            if (Time.time < searchAt) return false;
//            searchAt = Time.time + .25f;
//            var go = GameObject.FindGameObjectWithTag("Player");
//            player = go ? go.GetComponentInParent<ITaotieTarget>() : null;
//            if (!JadeSerpentCombat.Alive(player))
//                player = FindFirstObjectByType<PlayerController>();
//            return JadeSerpentCombat.Alive(player);
//        }

//        // Một đòn mạnh được ưu tiên hơn Hurt. Thời gian chờ chỉ giới hạn hoạt ảnh,
//        // mọi đòn hợp lệ vẫn trừ HP. Enter đổi actionId để hủy đòn chưa phát.
//        private void React(Vector2 origin, bool knockback)
//        {
//            if (!started || State == JadeSerpentState.Death) return;
//            if (!knockback && (State == JadeSerpentState.Knockback || State == JadeSerpentState.Spawn ||
//                               Time.time < nextHurt)) return;
//            nextHurt = Time.time + Config.hurtReactionCooldown;
//            Enter(knockback ? JadeSerpentState.Knockback : JadeSerpentState.Hurt, true);
//            if (knockback)
//            {
//                int away = body.position.x >= origin.x ? 1 : -1;
//                movement.MoveAway(away, Config.knockbackDistance, JadeMotion.Duration(State));
//            }
//        }

//        private void Die()
//        {
//            if (State == JadeSerpentState.Death) return;
//            // Hủy đạn còn bay và mọi hành động. Vẫn cho xác chạm đất nếu đang rơi.
//            Engaged = false;
//            player = null;
//            combat.enabled = false;
//            rig.neck.enabled = false;
//            Enter(JadeSerpentState.Death);
//        }

//        private void Enter(JadeSerpentState next, bool restart = false)
//        {
//            if (!restart && motion != 0 && State == next) return;
//            movement.Stop();
//            State = next;
//            CurrentResponse = Response.Normal;
//            actionId++;
//            released = dashStopped = finished = false;
//            int previous = motion;
//            motion = JadeMotion.Id(next);
//            endAt = Time.time + JadeMotion.Duration(next);
//            var animator = rig.animator;
//            animator.SetBool("IsDead", next == JadeSerpentState.Death);
//            animator.SetInteger("Motion", motion);
//            animator.SetFloat("ActionSpeed", next == JadeSerpentState.PoisonSkill ? .8f : 1f);
//            rig.relay.Arm(actionId, motion);
//            // Phát lại từ khung đầu cho mỗi đòn, giữ nguyên pha chuyển động khi đang trườn.
//            if (previous != motion || JadeMotion.Duration(next) > 0f)
//                animator.Play("Base Layer." + JadeMotion.Name(motion), 0, 0f);
//        }

//        private void Update()
//        {
//            if (State == JadeSerpentState.Death)
//            {
//                // Không để xác cản đường. Giữ khung cuối sau khi phát đủ 8 khung chết.
//                if (body.simulated && movement.Grounded) body.simulated = false;
//                if (Time.time >= endAt + Config.corpseHold) gameObject.SetActive(false);
//                return;
//            }
//            bool grounded = movement.Grounded;
//            rig.animator.SetBool("Grounded", grounded);
//            rig.animator.SetFloat("MoveSpeed", Mathf.Abs(body.linearVelocityX));
//            if (JadeMotion.Duration(State) > 0f)
//            {
//                // Finish chỉ báo đã tới khung cuối. Đợi hết thời lượng để không cắt khung này.
//                // Nếu thiếu Finish thì tự thoát, tuyệt đối không tự sinh sát thương bù.
//                if (Time.time < endAt || (!finished && Time.time < endAt + .12f)) return;
//                if (State == JadeSerpentState.Spawn)
//                    Enter(JadeSerpentState.Idle);
//                else
//                {
//                    float recovery = State == JadeSerpentState.Bite ? Config.biteRecovery :
//                        State == JadeSerpentState.PoisonSkill ? Config.poisonRecovery : Config.dashRecovery;
//                    Enter(JadeSerpentState.Recovery);
//                    endAt = Time.time + Mathf.Max(Config.globalRecovery, recovery);
//                    return;
//                }
//            }
//            if (State == JadeSerpentState.Recovery && Time.time < endAt) return;
//            if (Time.time < decideAt && State != JadeSerpentState.Recovery) return;
//            decideAt = Time.time + Mathf.Max(.05f, Config.decisionInterval);
//            CurrentResponse = Response.Normal;
//            if (!grounded)
//            {
//                pressureUntil = 0f;
//                Engaged = false;
//                Enter(JadeSerpentState.Idle);
//                return;
//            }
//            if (!Acquire())
//            {
//                pressureUntil = 0f;
//                Engaged = false;
//                Patrol();
//                return;
//            }
//            Decide(player.Hurtbox);
//        }

//        private void Patrol()
//        {
//            float range = Mathf.Max(0f, Config.patrolRange);
//            if (Config.patrolSpeed <= 0f || range <= .05f)
//            {
//                Enter(JadeSerpentState.Idle);
//                return;
//            }

//            float x = body.position.x;
//            float left = patrolOrigin - range, right = patrolOrigin + range;
//            // Sau khi đuổi theo Player, quay về khu vực tuần tra ban đầu.
//            bool returning = x < left - .05f || x > right + .05f;
//            if (returning) patrolDirection = x < left ? 1 : -1;
//            else if (x <= left + .05f) patrolDirection = 1;
//            else if (x >= right - .05f) patrolDirection = -1;
//            if (patrolDirection == 0) patrolDirection = rig.Facing;

//            float distance = returning ? Mathf.Abs(patrolOrigin - x) :
//                Mathf.Abs((patrolDirection > 0 ? right : left) - x);
//            float probe = Mathf.Min(distance, Config.patrolSpeed * Time.fixedDeltaTime);
//            if (!movement.CanPatrol(patrolDirection, probe))
//            {
//                if (returning) { Enter(JadeSerpentState.Idle); return; }
//                patrolDirection = -patrolDirection;
//                distance = Mathf.Abs((patrolDirection > 0 ? right : left) - x);
//                probe = Mathf.Min(distance, Config.patrolSpeed * Time.fixedDeltaTime);
//                if (!movement.CanPatrol(patrolDirection, probe))
//                {
//                    Enter(JadeSerpentState.Idle);
//                    return;
//                }
//            }

//            rig.Face(patrolDirection);
//            Enter(returning ? JadeSerpentState.Return : JadeSerpentState.Patrol);
//            movement.Patrol(patrolDirection, distance);
//        }

//        private void Decide(Collider2D target)
//        {
//            Bounds bounds = target.bounds;
//            Vector2 eye = (Vector2)rig.body.bounds.center + Vector2.up * .25f;
//            float distance = rig.HorizontalDistance(target);
//            Engaged = distance <= Config.detectRange && Mathf.Abs(bounds.center.y - eye.y) <= Config.detectRange
//                      && combat.Clear(eye, bounds.center);
//            if (!Engaged)
//            {
//                pressureUntil = 0f;
//                Patrol();
//                return;
//            }

//            direction = bounds.center.x > rig.body.bounds.center.x ? 1 : -1;
//            rig.Face(direction);
//            // Dùng tỉ lệ tích lũy ở các màn trước. Chờ khi chân Player cao hơn cả
//            // vùng cắn và đường đạn để tránh phí hồi chiêu vào khoảng không.
//            float biteTop = rig.bite.transform.TransformPoint(rig.bite.offset + Vector2.up * (rig.bite.size.y * .5f)).y;
//            float shotTop = rig.poisonMouth.position.y + Config.projectileRadius;
//            if (distance <= Config.dashMaxRange && bounds.min.y > Mathf.Max(biteTop, shotTop) &&
//                MonsterLearningDirector.PrefersAerial)
//            {
//                Enter(JadeSerpentState.Idle);
//                CurrentResponse = Response.WaitForLanding;
//                return;
//            }

//            // Lùi một nhịp trước chuỗi đòn nặng hoặc dồn dập. Không né khi đang tung
//            // chiêu, không miễn sát thương và không lùi vào quái khác hay rơi khỏi sàn.
//            const float backStep = .9f;
//            if (Time.time < pressureUntil && Time.time >= retreatReady && distance <= 2.35f &&
//                Config.moveSpeed > 0f && movement.CanRetreat(-direction, backStep))
//            {
//                float duration = backStep / Config.moveSpeed;
//                Enter(JadeSerpentState.Crawl, true);
//                movement.MoveAway(-direction, backStep, duration);
//                decideAt = Time.time + duration;
//                retreatReady = Time.time + 2.5f;
//                pressureUntil = 0f;
//                CurrentResponse = Response.BackOff;
//                return;
//            }

//            Vector2 mouth = rig.poisonMouth.position;
//            bool shotClear = bounds.min.y <= mouth.y + Config.projectileRadius &&
//                             bounds.max.y >= mouth.y - Config.projectileRadius &&
//                             combat.Clear(mouth, new Vector2(bounds.center.x, mouth.y));
//            var choice = Choose(rig, distance, Time.time >= biteReady, Time.time >= poisonReady,
//                shotClear, Time.time >= dashReady && distance >= Config.dashMinRange &&
//                distance <= Config.dashMaxRange && movement.CanAdvance(target, direction, Config.dashDistance));

//            // Nếu biết Player thường nối combo, giữ cự ly cho lần phun sắp sẵn sàng.
//            // Khi độc còn phải hồi lâu, vẫn lướt và áp sát theo quy tắc cũ.
//            if (choice == JadeAction.Dash && shotClear && rig.InPoisonRange(distance) &&
//                poisonReady - Time.time <= 1.2f && MonsterLearningDirector.PrefersHeavyCombo)
//            {
//                Enter(JadeSerpentState.Idle);
//                CurrentResponse = Response.HoldForPoison;
//                return;
//            }

//            switch (choice)
//            {
//                case JadeAction.Bite:
//                    biteReady = Time.time + Config.biteCooldown;
//                    Enter(JadeSerpentState.Bite);
//                    break;
//                case JadeAction.Projectile:
//                    poisonReady = Time.time + Config.poisonCooldown;
//                    Enter(JadeSerpentState.PoisonSkill);
//                    break;
//                case JadeAction.Dash:
//                    dashReady = Time.time + Config.dashCooldown;
//                    Enter(JadeSerpentState.Dash);
//                    break;
//                case JadeAction.Crawl:
//                    if (movement.CanAdvance(target, direction, Config.moveSpeed * Time.fixedDeltaTime))
//                    {
//                        Enter(JadeSerpentState.Crawl);
//                        movement.Walk(target, direction);
//                    }
//                    else Enter(JadeSerpentState.Idle);
//                    break;
//                default:
//                    Enter(JadeSerpentState.Idle);
//                    break;
//            }
//        }

//        // Cùng một quy tắc cho gameplay và các ca kiểm thử biên của Editor.
//        public static JadeAction Choose(JadeSerpentRig rig, float distance, bool biteAvailable,
//            bool poisonAvailable, bool shotClear, bool safeDash)
//        {
//            if (distance < 0f || distance > rig.config.detectRange) return JadeAction.Wait;
//            if (rig.InBiteRange(distance)) return biteAvailable ? JadeAction.Bite : JadeAction.Wait;
//            if (rig.InPoisonRange(distance) && poisonAvailable && shotClear) return JadeAction.Projectile;
//            if (!poisonAvailable && safeDash && distance >= rig.config.dashMinRange &&
//                distance <= rig.config.dashMaxRange) return JadeAction.Dash;
//            return JadeAction.Crawl;
//        }

//        private void AnimationSignal(string name, long id, int sourceMotion, AnimationClip clip, float keyTime)
//        {
//            if (!isActiveAndEnabled || id != actionId || sourceMotion != motion || !clip ||
//                clip.name != $"JadeSerpent_{motion:00}_{JadeMotion.Name(motion)}") return;
//            switch (name)
//            {
//                case "AE_BiteHit" when State == JadeSerpentState.Bite && !released:
//                    if (Mathf.Abs(keyTime - 4f / 12f) > .025f) return;
//                    released = true;
//                    combat.Bite(player, direction);
//                    break;
//                case "AE_FirePoison" when State == JadeSerpentState.PoisonSkill && !released:
//                    if (Mathf.Abs(keyTime - 4f / 12f) > .025f) return;
//                    released = true;
//                    combat.Fire(player, direction);
//                    break;
//                case "AE_StartDash" when State == JadeSerpentState.Dash && !released && !dashStopped:
//                    released = true;
//                    if (JadeSerpentCombat.Alive(player)) movement.StartDash(player.Hurtbox, direction);
//                    break;
//                case "AE_StopDash" when State == JadeSerpentState.Dash:
//                    dashStopped = true;
//                    movement.Stop();
//                    break;
//                case "AE_FinishHurt" when State == JadeSerpentState.Hurt:
//                case "AE_FinishKnockback" when State == JadeSerpentState.Knockback:
//                case "AE_FinishSpawn" when State == JadeSerpentState.Spawn:
//                case "AE_FinishAction" when State == JadeSerpentState.Bite ||
//                                            State == JadeSerpentState.PoisonSkill || State == JadeSerpentState.Dash:
//                    finished = true;
//                    break;
//            }
//        }
//    }
//}
using TaotieBoss;
using UnityEngine;

namespace JadeSerpentGame
{
    /// <summary>Quyết định chiến đấu của Thanh Xà. Chỉ các sự kiện Animator mới phát đòn.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(JadeSerpentRig), typeof(JadeSerpentMovement), typeof(JadeSerpentCombat))]
    public sealed class JadeSerpentAI : MonoBehaviour
    {
        private JadeSerpentRig rig;
        private Rigidbody2D body;
        private JadeSerpentMovement movement;
        private JadeSerpentCombat combat;
        private ITaotieTarget player;
        private JadeSerpentConfig Config => rig.config;
        private float biteReady, poisonReady, dashReady, decideAt, searchAt, endAt;
        private int motion, direction;
        private JadeSerpentHealth health;
        private float nextHurt, pressureUntil, retreatReady;
        private float patrolOrigin;
        private int patrolDirection;

        // --- AdaptiveBrain: bộ não học theo người chơi (tùy chọn, không gắn thì boss chạy như cũ) ---
        private AdaptiveBrain brain;
        private LearnedAction learned = LearnedAction.Default;
        private float learnedUntil;
        // Quyết định của bộ não chỉ có giá trị trong khoảng này; quá hạn coi như tình huống đã đổi.
        private const float LearnedLifetime = .5f;

        // Thông tin để kiểm tra quyết định đang chạy mà không sửa hồ sơ chung.
        public enum Response { Normal, WaitForLanding, BackOff, HoldForPoison, LearnedDodge, LearnedCounter }
        public Response CurrentResponse { get; private set; }
        private bool started, released, dashStopped, finished;
        private long actionId;

        public JadeSerpentState State { get; private set; }
        public bool Engaged { get; private set; }
        public long ActionId => actionId;

        private void Awake()
        {
            rig = GetComponent<JadeSerpentRig>();
            health = GetComponent<JadeSerpentHealth>();
            movement = GetComponent<JadeSerpentMovement>();
            combat = GetComponent<JadeSerpentCombat>();
            body = GetComponent<Rigidbody2D>();
            brain = GetComponent<AdaptiveBrain>();
        }

        private void Start()
        {
            if (started || State == JadeSerpentState.Death) return;
            started = true;
            patrolOrigin = body.position.x;
            patrolDirection = rig.Facing;
            Begin();
        }

        private void OnEnable()
        {
            if (health)
            {
                health.Damaged += React;
                health.Died += Die;
            }
            MonsterLearningDirector.PlayerAttackObserved += ObserveAttack;
            if (started && State != JadeSerpentState.Death) Begin();
        }

        private void Begin()
        {
            if (!rig.config || !rig.animator || !rig.animator.runtimeAnimatorController || !rig.relay)
            {
                Debug.LogError("Thanh Xà thiếu cấu hình hoặc Animator.", this);
                enabled = false;
                return;
            }
            rig.relay.Bind(AnimationSignal);
            decideAt = searchAt = biteReady = poisonReady = dashReady = 0f;
            pressureUntil = retreatReady = 0f;
            ClearLearned();
            CurrentResponse = Response.Normal;
            motion = 0;
            Engaged = false;
            Enter(JadeSerpentState.Spawn);
        }

        // PlayerController đã ghi đòn vào bộ nhớ chung. Chỉ nghe sự kiện, không ghi lại.
        // Một đòn ở xa hoặc ở phía bên kia tường không kích hoạt phản ứng cục bộ.
        private void ObserveAttack(Transform attacker, int comboStep, bool airborne)
        {
            if (!Engaged || airborne || State == JadeSerpentState.Death ||
                !JadeSerpentCombat.Alive(player) || attacker != player.TargetTransform) return;
            var target = player.Hurtbox;
            if (rig.HorizontalDistance(target) > 2.35f ||
                !combat.Clear(rig.body.bounds.center, target.bounds.center)) return;
            if ((comboStep >= 2 && MonsterLearningDirector.PrefersHeavyCombo) ||
                MonsterLearningDirector.IsAggressive)
                pressureUntil = Time.time + 1.15f;
        }

        private void OnDisable()
        {
            if (health)
            {
                health.Damaged -= React;
                health.Died -= Die;
            }
            MonsterLearningDirector.PlayerAttackObserved -= ObserveAttack;
            if (rig && rig.relay) rig.relay.Bind(null);
            if (movement) movement.Stop();
            ClearLearned();
            player = null;
            Engaged = false;
        }

        // Hủy quyết định đang chờ của bộ não và quyết định đã chọn nhưng chưa dùng.
        private void ClearLearned()
        {
            learned = LearnedAction.Default;
            if (brain) brain.CancelPending();
        }

        // PlayerController của DACS cung cấp cả collider thân và API nhận đòn qua ITaotieTarget.
        // Tìm lại khi Player hồi sinh, không tìm đối tượng toàn scene trong mỗi Update.
        private bool Acquire()
        {
            if (JadeSerpentCombat.Alive(player)) return true;
            if (Time.time < searchAt) return false;
            searchAt = Time.time + .25f;
            var go = GameObject.FindGameObjectWithTag("Player");
            player = go ? go.GetComponentInParent<ITaotieTarget>() : null;
            if (!JadeSerpentCombat.Alive(player))
                player = FindFirstObjectByType<PlayerController>();
            return JadeSerpentCombat.Alive(player);
        }

        // Một đòn mạnh được ưu tiên hơn Hurt. Thời gian chờ chỉ giới hạn hoạt ảnh,
        // mọi đòn hợp lệ vẫn trừ HP. Enter đổi actionId để hủy đòn chưa phát.
        private void React(Vector2 origin, bool knockback)
        {
            if (!started || State == JadeSerpentState.Death) return;
            if (!knockback && (State == JadeSerpentState.Knockback || State == JadeSerpentState.Spawn ||
                               Time.time < nextHurt)) return;
            nextHurt = Time.time + Config.hurtReactionCooldown;
            Enter(knockback ? JadeSerpentState.Knockback : JadeSerpentState.Hurt, true);
            if (knockback)
            {
                int away = body.position.x >= origin.x ? 1 : -1;
                movement.MoveAway(away, Config.knockbackDistance, JadeMotion.Duration(State));
            }
        }

        private void Die()
        {
            if (State == JadeSerpentState.Death) return;
            // Hủy đạn còn bay và mọi hành động. Vẫn cho xác chạm đất nếu đang rơi.
            Engaged = false;
            player = null;
            combat.enabled = false;
            rig.neck.enabled = false;
            Enter(JadeSerpentState.Death);
        }

        private void Enter(JadeSerpentState next, bool restart = false)
        {
            if (!restart && motion != 0 && State == next) return;
            movement.Stop();
            State = next;
            CurrentResponse = Response.Normal;
            // Bị đánh, bị đẩy lùi, đang tung chiêu hoặc chết: quyết định cũ của bộ não không còn đúng.
            if (next == JadeSerpentState.Hurt || next == JadeSerpentState.Knockback ||
                next == JadeSerpentState.Bite || next == JadeSerpentState.PoisonSkill ||
                next == JadeSerpentState.Dash || next == JadeSerpentState.Death)
                ClearLearned();
            actionId++;
            released = dashStopped = finished = false;
            int previous = motion;
            motion = JadeMotion.Id(next);
            endAt = Time.time + JadeMotion.Duration(next);
            var animator = rig.animator;
            animator.SetBool("IsDead", next == JadeSerpentState.Death);
            animator.SetInteger("Motion", motion);
            animator.SetFloat("ActionSpeed", next == JadeSerpentState.PoisonSkill ? .8f : 1f);
            rig.relay.Arm(actionId, motion);
            // Phát lại từ khung đầu cho mỗi đòn, giữ nguyên pha chuyển động khi đang trườn.
            if (previous != motion || JadeMotion.Duration(next) > 0f)
                animator.Play("Base Layer." + JadeMotion.Name(motion), 0, 0f);
        }

        private void Update()
        {
            if (State == JadeSerpentState.Death)
            {
                // Không để xác cản đường. Giữ khung cuối sau khi phát đủ 8 khung chết.
                if (body.simulated && movement.Grounded) body.simulated = false;
                if (Time.time >= endAt + Config.corpseHold) gameObject.SetActive(false);
                return;
            }
            bool grounded = movement.Grounded;
            rig.animator.SetBool("Grounded", grounded);
            rig.animator.SetFloat("MoveSpeed", Mathf.Abs(body.linearVelocityX));
            // Bộ não đếm độ trễ phản ứng bằng Time.deltaTime nên phải được gọi MỖI FRAME,
            // kể cả khi rắn đang trong thời lượng của một đòn.
            ThinkWithBrain(grounded);
            if (JadeMotion.Duration(State) > 0f)
            {
                // Finish chỉ báo đã tới khung cuối. Đợi hết thời lượng để không cắt khung này.
                // Nếu thiếu Finish thì tự thoát, tuyệt đối không tự sinh sát thương bù.
                if (Time.time < endAt || (!finished && Time.time < endAt + .12f)) return;
                if (State == JadeSerpentState.Spawn)
                    Enter(JadeSerpentState.Idle);
                else
                {
                    float recovery = State == JadeSerpentState.Bite ? Config.biteRecovery :
                        State == JadeSerpentState.PoisonSkill ? Config.poisonRecovery : Config.dashRecovery;
                    Enter(JadeSerpentState.Recovery);
                    endAt = Time.time + Mathf.Max(Config.globalRecovery, recovery);
                    return;
                }
            }
            if (State == JadeSerpentState.Recovery && Time.time < endAt) return;
            if (Time.time < decideAt && State != JadeSerpentState.Recovery) return;
            decideAt = Time.time + Mathf.Max(.05f, Config.decisionInterval);
            CurrentResponse = Response.Normal;
            if (!grounded)
            {
                pressureUntil = 0f;
                Engaged = false;
                Enter(JadeSerpentState.Idle);
                return;
            }
            if (!Acquire())
            {
                pressureUntil = 0f;
                Engaged = false;
                Patrol();
                return;
            }
            Decide(player.Hurtbox);
        }

        // Hỏi AdaptiveBrain mỗi frame. Think chỉ trả về Dodge/Counter/Retreat đúng lúc hết độ trễ
        // phản ứng; kết quả được lưu lại và dùng ở lần Decide() kế tiếp (trong LearnedLifetime giây).
        private void ThinkWithBrain(bool grounded)
        {
            if (!brain || !grounded || !Engaged || !JadeSerpentCombat.Alive(player)) return;
            brain.SetTarget(player.TargetTransform);
            float hpRatio = health && health.MaxHP > 0f ? health.HP / health.MaxHP : 1f;
            float distance = rig.HorizontalDistance(player.Hurtbox);
            LearnedAction result = brain.Think(distance, hpRatio, Config.biteRange);
            if (result == LearnedAction.Default) return;
            learned = result;
            learnedUntil = Time.time + LearnedLifetime;
        }

        // Thực hiện quyết định của bộ não. Trả về true nếu đã chọn xong hành động cho nhịp này.
        private bool ApplyLearned(float distance)
        {
            if (learned == LearnedAction.Default) return false;
            LearnedAction action = learned;
            learned = LearnedAction.Default;
            if (Time.time > learnedUntil) return false;

            if (action == LearnedAction.Dodge || action == LearnedAction.Retreat)
            {
                // Né/lùi một bước ngắn: không miễn sát thương, không lùi vào quái khác hay rơi khỏi sàn.
                const float step = 1.2f;
                if (Config.moveSpeed <= 0f || !movement.CanRetreat(-direction, step)) return false;
                float duration = step / Config.moveSpeed;
                Enter(JadeSerpentState.Crawl, true);
                movement.MoveAway(-direction, step, duration);
                decideAt = Time.time + duration;
                CurrentResponse = Response.LearnedDodge;
                return true;
            }

            if (action == LearnedAction.Counter && rig.InBiteRange(distance) && Time.time >= biteReady)
            {
                // Người chơi đang hở sau đòn đánh: cắn phản đòn.
                biteReady = Time.time + Config.biteCooldown;
                Enter(JadeSerpentState.Bite);
                CurrentResponse = Response.LearnedCounter;
                return true;
            }
            return false;
        }

        private void Patrol()
        {
            float range = Mathf.Max(0f, Config.patrolRange);
            if (Config.patrolSpeed <= 0f || range <= .05f)
            {
                Enter(JadeSerpentState.Idle);
                return;
            }

            float x = body.position.x;
            float left = patrolOrigin - range, right = patrolOrigin + range;
            // Sau khi đuổi theo Player, quay về khu vực tuần tra ban đầu.
            bool returning = x < left - .05f || x > right + .05f;
            if (returning) patrolDirection = x < left ? 1 : -1;
            else if (x <= left + .05f) patrolDirection = 1;
            else if (x >= right - .05f) patrolDirection = -1;
            if (patrolDirection == 0) patrolDirection = rig.Facing;

            float distance = returning ? Mathf.Abs(patrolOrigin - x) :
                Mathf.Abs((patrolDirection > 0 ? right : left) - x);
            float probe = Mathf.Min(distance, Config.patrolSpeed * Time.fixedDeltaTime);
            if (!movement.CanPatrol(patrolDirection, probe))
            {
                if (returning) { Enter(JadeSerpentState.Idle); return; }
                patrolDirection = -patrolDirection;
                distance = Mathf.Abs((patrolDirection > 0 ? right : left) - x);
                probe = Mathf.Min(distance, Config.patrolSpeed * Time.fixedDeltaTime);
                if (!movement.CanPatrol(patrolDirection, probe))
                {
                    Enter(JadeSerpentState.Idle);
                    return;
                }
            }

            rig.Face(patrolDirection);
            Enter(returning ? JadeSerpentState.Return : JadeSerpentState.Patrol);
            movement.Patrol(patrolDirection, distance);
        }

        private void Decide(Collider2D target)
        {
            Bounds bounds = target.bounds;
            Vector2 eye = (Vector2)rig.body.bounds.center + Vector2.up * .25f;
            float distance = rig.HorizontalDistance(target);
            Engaged = distance <= Config.detectRange && Mathf.Abs(bounds.center.y - eye.y) <= Config.detectRange
                      && combat.Clear(eye, bounds.center);
            if (!Engaged)
            {
                pressureUntil = 0f;
                ClearLearned();
                Patrol();
                return;
            }

            direction = bounds.center.x > rig.body.bounds.center.x ? 1 : -1;
            rig.Face(direction);

            // Quyết định học được từ AdaptiveBrain (né / lùi / phản đòn) được ưu tiên trước
            // các quy tắc có sẵn bên dưới.
            if (ApplyLearned(distance)) return;

            // Dùng tỉ lệ tích lũy ở các màn trước. Chờ khi chân Player cao hơn cả
            // vùng cắn và đường đạn để tránh phí hồi chiêu vào khoảng không.
            float biteTop = rig.bite.transform.TransformPoint(rig.bite.offset + Vector2.up * (rig.bite.size.y * .5f)).y;
            float shotTop = rig.poisonMouth.position.y + Config.projectileRadius;
            if (distance <= Config.dashMaxRange && bounds.min.y > Mathf.Max(biteTop, shotTop) &&
                MonsterLearningDirector.PrefersAerial)
            {
                Enter(JadeSerpentState.Idle);
                CurrentResponse = Response.WaitForLanding;
                return;
            }

            // Lùi một nhịp trước chuỗi đòn nặng hoặc dồn dập. Không né khi đang tung
            // chiêu, không miễn sát thương và không lùi vào quái khác hay rơi khỏi sàn.
            const float backStep = .9f;
            if (Time.time < pressureUntil && Time.time >= retreatReady && distance <= 2.35f &&
                Config.moveSpeed > 0f && movement.CanRetreat(-direction, backStep))
            {
                float duration = backStep / Config.moveSpeed;
                Enter(JadeSerpentState.Crawl, true);
                movement.MoveAway(-direction, backStep, duration);
                decideAt = Time.time + duration;
                retreatReady = Time.time + 2.5f;
                pressureUntil = 0f;
                CurrentResponse = Response.BackOff;
                return;
            }

            Vector2 mouth = rig.poisonMouth.position;
            bool shotClear = bounds.min.y <= mouth.y + Config.projectileRadius &&
                             bounds.max.y >= mouth.y - Config.projectileRadius &&
                             combat.Clear(mouth, new Vector2(bounds.center.x, mouth.y));
            var choice = Choose(rig, distance, Time.time >= biteReady, Time.time >= poisonReady,
                shotClear, Time.time >= dashReady && distance >= Config.dashMinRange &&
                distance <= Config.dashMaxRange && movement.CanAdvance(target, direction, Config.dashDistance));

            // Nếu biết Player thường nối combo, giữ cự ly cho lần phun sắp sẵn sàng.
            // Khi độc còn phải hồi lâu, vẫn lướt và áp sát theo quy tắc cũ.
            if (choice == JadeAction.Dash && shotClear && rig.InPoisonRange(distance) &&
                poisonReady - Time.time <= 1.2f && MonsterLearningDirector.PrefersHeavyCombo)
            {
                Enter(JadeSerpentState.Idle);
                CurrentResponse = Response.HoldForPoison;
                return;
            }

            switch (choice)
            {
                case JadeAction.Bite:
                    biteReady = Time.time + Config.biteCooldown;
                    Enter(JadeSerpentState.Bite);
                    break;
                case JadeAction.Projectile:
                    poisonReady = Time.time + Config.poisonCooldown;
                    Enter(JadeSerpentState.PoisonSkill);
                    break;
                case JadeAction.Dash:
                    dashReady = Time.time + Config.dashCooldown;
                    Enter(JadeSerpentState.Dash);
                    break;
                case JadeAction.Crawl:
                    if (movement.CanAdvance(target, direction, Config.moveSpeed * Time.fixedDeltaTime))
                    {
                        Enter(JadeSerpentState.Crawl);
                        movement.Walk(target, direction);
                    }
                    else Enter(JadeSerpentState.Idle);
                    break;
                default:
                    Enter(JadeSerpentState.Idle);
                    break;
            }
        }

        // Cùng một quy tắc cho gameplay và các ca kiểm thử biên của Editor.
        public static JadeAction Choose(JadeSerpentRig rig, float distance, bool biteAvailable,
            bool poisonAvailable, bool shotClear, bool safeDash)
        {
            if (distance < 0f || distance > rig.config.detectRange) return JadeAction.Wait;
            if (rig.InBiteRange(distance)) return biteAvailable ? JadeAction.Bite : JadeAction.Wait;
            if (rig.InPoisonRange(distance) && poisonAvailable && shotClear) return JadeAction.Projectile;
            if (!poisonAvailable && safeDash && distance >= rig.config.dashMinRange &&
                distance <= rig.config.dashMaxRange) return JadeAction.Dash;
            return JadeAction.Crawl;
        }

        private void AnimationSignal(string name, long id, int sourceMotion, AnimationClip clip, float keyTime)
        {
            if (!isActiveAndEnabled || id != actionId || sourceMotion != motion || !clip ||
                clip.name != $"JadeSerpent_{motion:00}_{JadeMotion.Name(motion)}") return;
            switch (name)
            {
                case "AE_BiteHit" when State == JadeSerpentState.Bite && !released:
                    if (Mathf.Abs(keyTime - 4f / 12f) > .025f) return;
                    released = true;
                    combat.Bite(player, direction);
                    break;
                case "AE_FirePoison" when State == JadeSerpentState.PoisonSkill && !released:
                    if (Mathf.Abs(keyTime - 4f / 12f) > .025f) return;
                    released = true;
                    combat.Fire(player, direction);
                    break;
                case "AE_StartDash" when State == JadeSerpentState.Dash && !released && !dashStopped:
                    released = true;
                    if (JadeSerpentCombat.Alive(player)) movement.StartDash(player.Hurtbox, direction);
                    break;
                case "AE_StopDash" when State == JadeSerpentState.Dash:
                    dashStopped = true;
                    movement.Stop();
                    break;
                case "AE_FinishHurt" when State == JadeSerpentState.Hurt:
                case "AE_FinishKnockback" when State == JadeSerpentState.Knockback:
                case "AE_FinishSpawn" when State == JadeSerpentState.Spawn:
                case "AE_FinishAction" when State == JadeSerpentState.Bite ||
                                            State == JadeSerpentState.PoisonSkill || State == JadeSerpentState.Dash:
                    finished = true;
                    break;
            }
        }
    }
}
