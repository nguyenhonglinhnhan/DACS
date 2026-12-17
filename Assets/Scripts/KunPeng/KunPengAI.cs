using System.Collections;
using UnityEngine;

/// <summary>AI bay và chiến đấu cơ bản cho KunPeng; Animator nằm trên Visual con.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public sealed class KunPengAI : MonoBehaviour
{
    private enum AttackKind { None, IceFeather, IcePillars, FrostBreath }

    [Header("Phát hiện và bay")]
    [SerializeField, Min(0.1f)] private float detectRange = 10f;
    [SerializeField, Min(0.1f)] private float loseRange = 13f;
    [SerializeField, Min(0f)] private float flightHeight = 2.4f;
    [SerializeField, Min(0f)] private float hoverOffset = 1.6f;
    [SerializeField, Min(0.1f)] private float flySpeed = 3.2f;
    [SerializeField, Min(0.1f)] private float landingSpeed = 4f;
    [SerializeField, Min(0.1f)] private float stopDistance = 2.2f;
    [SerializeField, Min(0.1f)] private float evadeThreatRange = 3.5f;
    [SerializeField, Min(0.1f)] private float evadeDistance = 0.8f;
    [SerializeField, Min(0.1f)] private float evadeCooldown = 1.25f;
    [SerializeField, Min(0.1f)] private float evadeDuration = 0.25f;

    [Header("Tấn công")]
    [SerializeField, Min(0.1f)] private float attackRange = 7.5f;
    [SerializeField, Min(0.1f)] private float skillRange = 9f;
    [SerializeField, Min(0.1f)] private float attackHeightRange = 6f;
    [SerializeField, Min(0.1f)] private float attackCooldown = 2f;
    [SerializeField, Min(0)] private int attackDamage = 18;
    [SerializeField, Min(0)] private int skillDamage = 28;
    [SerializeField, Min(0)] private float iceFeatherDamage = 15f;
    [SerializeField, Min(0)] private float icePillarDamage = 40f;
    [SerializeField, Min(0)] private float frostBreathDamage = 10f;
    [SerializeField] private LayerMask playerMask;
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private Sprite warningSprite;

    [Header("Combo cố định V2")]
    [Tooltip("Số đòn IceFeather đã được Animation Event xác nhận trong nhịp combo hiện tại.")]
    [SerializeField, Min(0)] private int normalAttackCount;
    [Tooltip("Số lần IcePillars đã được tung ra trong chu kỳ combo hiện tại.")]
    [SerializeField, Range(0, 2)] private int skill1Count;

    [Header("Hiệu ứng đòn đánh")]
    [SerializeField] private GameObject iceFeatherVfx;
    [SerializeField] private GameObject icePillarsVfx;
    [SerializeField] private GameObject frostBreathVfx;

    [Header("Trạng thái (Inspector)")]
    [SerializeField] private bool alerted;
    [SerializeField] private bool airborne;
    [SerializeField] private bool dead;

    private Rigidbody2D body;
    private Collider2D bodyCollider;
    private Animator animator;
    private SpriteRenderer sprite;
    private KunPengHealth health;
    private KunPengVfx vfx;
    private Transform target;
    private Vector2 homePosition;
    private Vector2 moveTarget;
    private bool hasMoveTarget;
    private float activeMoveSpeed;
    private bool actionRunning;
    private bool actionStateEntered;
    private bool hitApplied;
    private bool isLanding;
    private bool takingOff;
    private float nextAttackTime;
    private float nextFeatherTime;
    private float nextPillarTime;
    private float nextBreathTime;
    private float stunnedUntil;
    private float airborneHabit;
    private float stationaryHabit;
    private float closeRangeHabit;
    private int facing = 1;
    private AttackKind currentAttack;
    private bool enraged;
    private float evadeUntil;
    private float nextReactiveEvadeTime;

    public bool IsDead => dead;
    // HUD dùng đúng tín hiệu phát hiện Player của AI, kể cả khi KunPeng đã bay xa điểm xuất phát.
    public bool IsAlerted => alerted;
    public int NormalAttackCount => normalAttackCount;
    public int Skill1Count => skill1Count;
    public string NextComboAction => NextComboMove.ToString();

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        animator = GetComponentInChildren<Animator>();
        sprite = GetComponentInChildren<SpriteRenderer>();
        health = GetComponent<KunPengHealth>();
        vfx = GetComponent<KunPengVfx>();
        if (!vfx) vfx = gameObject.AddComponent<KunPengVfx>();
        vfx.Configure(this, iceFeatherVfx, icePillarsVfx, frostBreathVfx, warningSprite,
            playerMask, groundMask, transform);
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    private void Start()
    {
        homePosition = FindGroundedHomePosition();
        FindPlayer();
        EnsurePlayerAdapter();
        if (target) Face(target.position.x - body.position.x);
    }

    private void Update()
    {
        if (dead || !animator) return;

        if (Time.time < stunnedUntil)
        {
            hasMoveTarget = false;
            animator.SetBool("Moving", false);
            return;
        }
        if (animator.GetBool("Stunned")) animator.SetBool("Stunned", false);

        if (!target || !target.gameObject.activeInHierarchy) FindPlayer();
        EnsurePlayerAdapter();
        if (!target)
        {
            GoIdleOrLand();
            return;
        }
        KunPengPlayerTarget receiver = target.GetComponentInParent<KunPengPlayerTarget>();
        if (receiver && receiver.IsDead)
        {
            target = null;
            GoIdleOrLand();
            return;
        }

        UpdatePlayerHabits();
        CheckEnrage();
        float distanceToTarget = Vector2.Distance(body.position, target.position);
        if (!alerted && distanceToTarget <= detectRange)
        {
            alerted = true;
            BeginTakeoff();
            return;
        }
        else if (alerted && distanceToTarget > loseRange)
        {
            GoIdleOrLand();
            return;
        }

        if (!alerted || isLanding) return;
        if (!airborne)
        {
            BeginTakeoff();
            return;
        }
        if (takingOff) return;
        Face(target.position.x - body.position.x);

        float horizontal = Mathf.Abs(target.position.x - body.position.x);
        float vertical = Mathf.Abs(target.position.y - body.position.y);
        float distance = Vector2.Distance(body.position, target.position);
        if (Time.time < evadeUntil) return;

        // Né theo áp lực cự ly gần mỗi frame, không đợi hết hồi chiêu tấn công.
        if (TryReactiveEvade(horizontal, vertical)) return;

        if (actionRunning)
        {
            AnimatorStateInfo actionState = animator.GetCurrentAnimatorStateInfo(0);
            bool isActionState = IsActionState(actionState);
            if (isActionState) actionStateEntered = true;

            // Animation Event là cách chính; fallback này tránh đòn bị mất nếu clip thiếu event.
            if (!hitApplied && IsCurrentAttackState(actionState) &&
                actionState.normalizedTime >= GetHitTime(currentAttack))
                AnimationHit();
            // Khi Animator đã rời clip hành động (sang Hover/Idle/Fly), giải phóng AI.
            // Nếu chỉ chờ normalizedTime >= 1 trên state tấn công, cờ sẽ kẹt sau transition.
            if (actionStateEntered && !animator.IsInTransition(0) &&
                (!isActionState || actionState.normalizedTime >= 1f))
            {
                actionRunning = false;
                actionStateEntered = false;
            }
            else return;
        }

        if (Time.time >= nextAttackTime && vertical <= attackHeightRange && distance <= skillRange)
        {
            var response = AdaptiveBrain.For(this).EvaluateDecision(target,distance,
                health && health.MaxHealth>0 ? (float)health.CurrentHealth/health.MaxHealth : 1f,
                attackRange,true,false,true);
            if (response == LearnedAction.Dodge || response == LearnedAction.Retreat)
            {
                float away = body.position.x >= target.position.x ? 1f : -1f;
                Vector2 destination = body.position + Vector2.right * away * .8f;
                if (!Physics2D.Linecast(body.position,destination,groundMask).collider)
                {
                    evadeUntil = Time.time + .25f;
                    MoveTowards(destination,flySpeed);
                    animator.SetBool("Moving",true);
                    return;
                }
            }
            AttackKind selected = ChooseComboMove(horizontal, distance);
            if (selected != AttackKind.None)
            {
                StartAttack(selected);
                return;
            }
        }

        if (distance > stopDistance)
        {
            Vector2 desired = new Vector2(target.position.x, AttackableHoverY());
            MoveTowards(desired, flySpeed * (enraged ? 1.2f : 1f));
            animator.SetBool("Moving", true);
        }
        else
        {
            float hoverY = AttackableHoverY();
            if (Mathf.Abs(body.position.y - hoverY) > .08f)
            {
                MoveTowards(new Vector2(body.position.x, hoverY), flySpeed);
                animator.SetBool("Moving", true);
            }
            else
            {
                hasMoveTarget = false;
                animator.SetBool("Moving", false);
            }
        }
    }

    private bool TryReactiveEvade(float horizontal, float vertical)
    {
        if (Time.time < nextReactiveEvadeTime || horizontal > evadeThreatRange ||
            vertical > attackHeightRange || !IsPlayerClosingInOrSwinging())
            return false;

        // Không hủy Hurt/Knockback/Enrage; chỉ cho phép ngắt đòn đánh của chính KunPeng.
        if (actionRunning && !IsAttackAnimationActive()) return false;

        float away = body.position.x >= target.position.x ? 1f : -1f;
        Vector2 destination = body.position + Vector2.right * away * evadeDistance;
        if (Physics2D.Linecast(body.position, destination, groundMask).collider)
        {
            away = -away;
            destination = body.position + Vector2.right * away * evadeDistance;
            if (Physics2D.Linecast(body.position, destination, groundMask).collider)
                return false;
        }

        if (actionRunning)
        {
            actionRunning = false;
            actionStateEntered = false;
            hitApplied = true;
            currentAttack = AttackKind.None;
            animator.ResetTrigger("Attack");
            animator.ResetTrigger("Skill1");
            animator.ResetTrigger("Skill2");
            animator.Play("Base Layer.Fly", 0, 0f);
        }

        nextReactiveEvadeTime = Time.time + evadeCooldown;
        evadeUntil = Time.time + evadeDuration;
        MoveTowards(destination, flySpeed);
        animator.SetBool("Moving", true);
        return true;
    }

    private bool IsPlayerClosingInOrSwinging()
    {
        Rigidbody2D playerBody = target.GetComponent<Rigidbody2D>();
        float horizontalVelocity = playerBody ? playerBody.linearVelocity.x : 0f;
        float towardKunPeng = Mathf.Sign(body.position.x - target.position.x);
        bool closingIn = Mathf.Abs(horizontalVelocity) >= 0.45f &&
                         Mathf.Sign(horizontalVelocity) == towardKunPeng;

        PlayerActionTracker tracker = target.GetComponentInParent<PlayerActionTracker>();
        if (!tracker) tracker = target.GetComponentInChildren<PlayerActionTracker>();
        return closingIn || (tracker && tracker.IsSwinging);
    }

    private bool IsAttackAnimationActive()
    {
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (IsCurrentAttackState(state)) return true;
        return animator.IsInTransition(0) && IsCurrentAttackState(animator.GetNextAnimatorStateInfo(0));
    }

    private void FixedUpdate()
    {
        if (dead) return;
        if (!hasMoveTarget)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 delta = moveTarget - body.position;
        if (isLanding && Mathf.Abs(body.position.y - homePosition.y) <= 0.04f)
        {
            body.linearVelocity = Vector2.zero;
            hasMoveTarget = false;
            airborne = false;
            isLanding = false;
            animator.SetBool("Airborne", false);
            return;
        }
        if (delta.sqrMagnitude <= (isLanding ? 0.0016f : 0.01f))
        {
            body.linearVelocity = Vector2.zero;
            hasMoveTarget = false;
            takingOff = false;
        }
        else
        {
            body.linearVelocity = Vector2.ClampMagnitude(delta / Time.fixedDeltaTime, activeMoveSpeed);
        }
    }

    private void FindPlayer()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject) target = playerObject.transform;
        else
        {
            PlayerHealth health = FindFirstObjectByType<PlayerHealth>();
            target = health ? health.transform : null;
        }
    }

    private void EnsurePlayerAdapter()
    {
        if (!target) return;
        PlayerHealth playerHealth = target.GetComponentInParent<PlayerHealth>();
        PlayerController playerController = target.GetComponentInParent<PlayerController>();
        GameObject playerRoot = playerHealth ? playerHealth.gameObject :
            (playerController ? playerController.gameObject : target.gameObject);
        if (!playerHealth && !playerController) return;
        KunPengPlayerTarget adapter = playerRoot.GetComponent<KunPengPlayerTarget>();
        if (!adapter) adapter = playerRoot.AddComponent<KunPengPlayerTarget>();
        target = playerRoot.transform;
    }

    // Theo dõi lối đánh gần đây để phục vụ mở rộng AI; combo hiện tại vẫn theo thứ tự cố định V2.
    private void UpdatePlayerHabits()
    {
        if (!target) return;
        Rigidbody2D playerBody = target.GetComponent<Rigidbody2D>();
        Vector2 velocity = playerBody ? playerBody.linearVelocity : Vector2.zero;
        float blend = 1f - Mathf.Exp(-Time.deltaTime / 5f);
        airborneHabit = Mathf.Lerp(airborneHabit, Mathf.Abs(velocity.y) > 1f ? 1f : 0f, blend);
        stationaryHabit = Mathf.Lerp(stationaryHabit, Mathf.Abs(velocity.x) < 0.25f ? 1f : 0f, blend);
        closeRangeHabit = Mathf.Lerp(closeRangeHabit,
            Vector2.Distance(target.position, body.position) < 2.5f ? 1f : 0f, blend);
    }

    /// <summary>
    /// Combo V2: 5 IceFeather -> IcePillars -> 5 IceFeather -> IcePillars
    /// -> 1 IceFeather -> FrostBreath. Không đổi sang đòn khác khi chiêu kế tiếp đang hồi.
    /// </summary>
    private AttackKind NextComboMove
    {
        get
        {
            if (skill1Count < 2)
                return normalAttackCount < 5 ? AttackKind.IceFeather : AttackKind.IcePillars;

            return normalAttackCount < 1 ? AttackKind.IceFeather : AttackKind.FrostBreath;
        }
    }

    private AttackKind ChooseComboMove(float horizontal, float distance)
    {
        switch (NextComboMove)
        {
            case AttackKind.IceFeather:
                return Time.time >= nextFeatherTime && horizontal <= skillRange
                    ? AttackKind.IceFeather : AttackKind.None;
            case AttackKind.IcePillars:
                return Time.time >= nextPillarTime && distance <= skillRange
                    ? AttackKind.IcePillars : AttackKind.None;
            case AttackKind.FrostBreath:
                return Time.time >= nextBreathTime && horizontal <= 5f
                    ? AttackKind.FrostBreath : AttackKind.None;
            default:
                return AttackKind.None;
        }
    }

    private void CheckEnrage()
    {
        if (enraged || !health || health.CurrentHealth > health.MaxHealth * 0.3f) return;
        enraged = true;
        hitApplied = true;
        animator.ResetTrigger("Enrage");
        animator.SetTrigger("Enrage");
        actionRunning = true;
    }

    private void BeginTakeoff()
    {
        if (airborne || dead) return;
        airborne = true;
        isLanding = false;
        takingOff = true;
        animator.SetBool("Airborne", true);
        animator.ResetTrigger("Takeoff");
        animator.SetTrigger("Takeoff");
        Vector2 origin = body.position;
        float ceiling = homePosition.y + Mathf.Max(0.1f, flightHeight);
        float desiredY = Mathf.Clamp(AttackableHoverY(), homePosition.y, ceiling);
        MoveTowards(new Vector2(origin.x, desiredY), flySpeed);
    }

    private Vector2 FindGroundedHomePosition()
    {
        Vector2 home = body.position;
        if (groundMask.value == 0 || !bodyCollider) return home;
        float bottomFromBody = bodyCollider.bounds.min.y - body.position.y;
        Vector2 rayOrigin = new Vector2(body.position.x, bodyCollider.bounds.max.y + 0.05f);
        RaycastHit2D floor = Physics2D.Raycast(rayOrigin, Vector2.down, 100f, groundMask);
        if (floor.collider) home.y = floor.point.y - bottomFromBody;
        return home;
    }

    private float AttackableHoverY()
    {
        float desiredY = target.position.y + hoverOffset;
        var player = target.GetComponentInParent<PlayerController>();
        if (player && player.hitBox && bodyCollider)
        {
            // Leave a small overlap so a standing melee hitbox reaches the body.
            float bottomFromBody = bodyCollider.bounds.min.y - body.position.y;
            desiredY = Mathf.Min(desiredY, player.hitBox.bounds.max.y - bottomFromBody - 0.7f);
        }
        return Mathf.Max(homePosition.y, desiredY);
    }

    private void GoIdleOrLand()
    {
        alerted = false;
        // Keep the current landing target until FixedUpdate reaches the home height.
        if (isLanding) return;
        takingOff = false;
        actionRunning = false;
        actionStateEntered = false;
        hitApplied = true;
        hasMoveTarget = false;
        animator.SetBool("Moving", false);
        if (airborne && !isLanding)
        {
            isLanding = true;
            animator.SetBool("Airborne", false);
            animator.ResetTrigger("Landing");
            animator.SetTrigger("Landing");
            moveTarget = new Vector2(body.position.x, homePosition.y);
            activeMoveSpeed = landingSpeed;
            hasMoveTarget = true;
        }
        else if (!airborne && !animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle"))
            animator.Play("Base Layer.Idle", 0, 0f);
    }

    private void StartAttack(AttackKind kind)
    {
        currentAttack = kind;
        hitApplied = false;
        actionRunning = true;
        actionStateEntered = false;
        float cooldownMultiplier = enraged ? 0.75f : 1f;
        nextAttackTime = Time.time + attackCooldown * cooldownMultiplier;
        if (kind == AttackKind.IceFeather) nextFeatherTime = Time.time + 2f * cooldownMultiplier;
        else if (kind == AttackKind.IcePillars) nextPillarTime = Time.time + 12f * cooldownMultiplier;
        else if (kind == AttackKind.FrostBreath) nextBreathTime = Time.time + 8f * cooldownMultiplier;
        hasMoveTarget = false;
        animator.SetBool("Moving", false);
        switch (kind)
        {
            case AttackKind.IceFeather: animator.SetTrigger("Attack"); break;
            case AttackKind.IcePillars: animator.SetTrigger("Skill1"); break;
            case AttackKind.FrostBreath: animator.SetTrigger("Skill2"); break;
        }
    }

    /// <summary>Được gọi bằng Animation Event ở thời điểm va chạm của từng đòn.</summary>
    public void AnimationHit()
    {
        if (!target || hitApplied || dead || !actionRunning || currentAttack == AttackKind.None ||
            !IsCurrentAttackState(animator.GetCurrentAnimatorStateInfo(0))) return;
        hitApplied = true;
        // Release chỉ được tính khi Animation Event (hoặc fallback của đúng clip) chạy.
        // Vì vậy bị ngắt trước thời điểm này sẽ giữ nguyên bước combo; trượt vẫn tính là đã tung.
        RegisterComboRelease(currentAttack);
        float multiplier = enraged ? 1.3f : 1f;
        switch (currentAttack)
        {
            case AttackKind.IceFeather:
                vfx.PlayIceFeather(target, facing, iceFeatherDamage * multiplier);
                break;
            case AttackKind.IcePillars:
                vfx.PlayIcePillars(target, facing, icePillarDamage * multiplier);
                break;
            case AttackKind.FrostBreath:
                vfx.PlayFrostBreath(target, facing, frostBreathDamage * multiplier);
                break;
        }
    }

    private void RegisterComboRelease(AttackKind releasedAttack)
    {
        switch (releasedAttack)
        {
            case AttackKind.IceFeather:
                normalAttackCount++;
                break;
            case AttackKind.IcePillars:
                normalAttackCount = 0;
                skill1Count = Mathf.Min(2, skill1Count + 1);
                break;
            case AttackKind.FrostBreath:
                normalAttackCount = 0;
                skill1Count = 0;
                break;
        }
    }

    /// <summary>Chuyển sát thương qua adapter HP có sẵn của Player.</summary>
    public void DeliverPlayerHit(Transform player, float damage, Vector2 impulse,
        float slowMultiplier = 1f, float slowSeconds = 0f, float freezeSeconds = 0f)
    {
        if (!player) return;
        KunPengPlayerTarget receiver = player.GetComponentInParent<KunPengPlayerTarget>();
        if (!receiver)
        {
            PlayerHealth playerHealth = player.GetComponentInParent<PlayerHealth>();
            if (playerHealth)
            {
                receiver = playerHealth.GetComponent<KunPengPlayerTarget>();
                if (!receiver) receiver = playerHealth.gameObject.AddComponent<KunPengPlayerTarget>();
            }
        }
        if (!receiver || receiver.IsDead) return;
        receiver.ReceiveKunPengHit(new KunPengHit(damage, impulse, body.position,
            slowMultiplier, slowSeconds, freezeSeconds));
    }

    public void ApplyStun(float duration)
    {
        if (dead || !animator) return;
        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + Mathf.Max(0f, duration));
        actionRunning = false;
        actionStateEntered = false;
        hitApplied = true;
        hasMoveTarget = false;
        if (vfx) vfx.CancelEffects();
        animator.SetBool("Stunned", true);
    }

    public void OnDamaged(bool heavyAttack)
    {
        if (dead || !animator) return;
        actionRunning = true;
        hitApplied = true;
        if (vfx) vfx.CancelEffects();
        animator.ResetTrigger(heavyAttack ? "Knockback" : "Hurt");
        animator.SetTrigger(heavyAttack ? "Knockback" : "Hurt");
    }

    public void Die()
    {
        if (dead) return;
        dead = true;
        hasMoveTarget = false;
        if (vfx) vfx.CancelEffects();
        body.linearVelocity = Vector2.zero;
        // Cho KunPeng rơi bằng collider đang có; chỉ dọn va chạm sau khi đã chạm đất
        // và Death clip chạy xong để nó không rơi xuyên sàn hoặc chắn đường Player mãi.
        body.gravityScale = 1f;
        animator.SetBool("Dead", true);
        StartCoroutine(DisableCollisionAfterDeathFall());
    }

    private IEnumerator DisableCollisionAfterDeathFall()
    {
        Collider2D bodyCollider = GetComponent<Collider2D>();
        LayerMask floorMask = groundMask;
        if (floorMask.value == 0)
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            floorMask = groundLayer >= 0 ? (LayerMask)(1 << groundLayer) : (LayerMask)~0;
        }

        // Chờ cả clip chết lẫn va chạm với sàn để không đóng băng xác giữa không trung.
        while (true)
        {
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            bool animationFinished = state.IsName("Base Layer.Death") && state.normalizedTime >= 1f;

            bool touchingGround = false;
            if (bodyCollider && bodyCollider.enabled)
            {
                Bounds bounds = bodyCollider.bounds;
                Vector2 rayOrigin = new Vector2(bounds.center.x, bounds.min.y + 0.03f);
                touchingGround = Physics2D.Raycast(rayOrigin, Vector2.down, 0.08f, floorMask).collider;
            }

            if (animationFinished && touchingGround) break;
            yield return null;
        }

        body.linearVelocity = Vector2.zero;
        body.gravityScale = 0f;
        body.bodyType = RigidbodyType2D.Kinematic;
        foreach (Collider2D col in GetComponents<Collider2D>()) col.enabled = false;
    }

    private void MoveTowards(Vector2 point, float speed)
    {
        moveTarget = point;
        activeMoveSpeed = speed;
        hasMoveTarget = true;
    }

    private void Face(float horizontal)
    {
        if (Mathf.Abs(horizontal) < 0.03f) return;
        facing = horizontal > 0f ? 1 : -1;
        // Sprite gốc của KunPeng nhìn sang trái; lật khi cần quay sang phải.
        if (sprite) sprite.flipX = facing > 0;
    }

    private static bool IsActionState(AnimatorStateInfo state)
    {
        return state.IsName("Base Layer.Attack_IceFeather") || state.IsName("Base Layer.Skill01_IcePillars") ||
               state.IsName("Base Layer.Skill02_FrostBreath") || state.IsName("Base Layer.Hurt") ||
               state.IsName("Base Layer.Knockback") || state.IsName("Base Layer.Turn") || state.IsName("Base Layer.Enrage");
    }

    private bool IsCurrentAttackState(AnimatorStateInfo state)
    {
        switch (currentAttack)
        {
            case AttackKind.IceFeather: return state.IsName("Base Layer.Attack_IceFeather");
            case AttackKind.IcePillars: return state.IsName("Base Layer.Skill01_IcePillars");
            case AttackKind.FrostBreath: return state.IsName("Base Layer.Skill02_FrostBreath");
            default: return false;
        }
    }

    private static float GetHitTime(AttackKind attack)
    {
        switch (attack)
        {
            case AttackKind.IceFeather: return 0.5f;
            case AttackKind.IcePillars: return 7f / 12f;
            case AttackKind.FrostBreath: return 0.5f;
            default: return 1f;
        }
    }
}
