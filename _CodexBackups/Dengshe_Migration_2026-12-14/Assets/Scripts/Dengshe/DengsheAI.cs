using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// AI Dengshe theo state machine: chờ, cất cánh, bay/đuổi, tấn công,
/// phản ứng khi bị đánh, hạ cánh và chết.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer), typeof(Animator))]
public sealed class DengsheAI : MonoBehaviour
{
    // Tên state được giữ trùng với state trong Dengshe.controller.
    public enum BossState
    {
        Idle, Fly, Attack, Wing_Attack, Tail_Whip, Skill,
        Hurt, Defense, Dodge, Die, Knockback, Takeoff, Landing
    }

    [Header("Phát hiện và bay")]
    [SerializeField] private float detectRange = 10f;
    [SerializeField] private float flightHeight = 2f;
    [SerializeField] private float hoverOffset = 1.2f;
    [SerializeField] private float stopDistance = 1.8f;
    [SerializeField] private float flySpeed = 2.8f;
    [SerializeField] private float takeoffSpeed = 4f;
    [SerializeField] private float landingSpeed = 4f;

    [Header("Tầm đánh và sát thương")]
    [SerializeField] private float biteRange = 1.8f;
    [SerializeField] private float wingRange = 3.5f;
    [SerializeField] private float tailRange = 3.8f;
    [SerializeField, Min(0f)] private float skillRange = 10f;
    [SerializeField] private float attackHeightRange = 5f;
    [SerializeField] private int biteDamage = 14;
    [SerializeField] private int wingDamage = 18;
    [SerializeField] private int tailDamage = 22;
    [SerializeField] private int skillDamage = 28;
    [SerializeField] private float attackCooldown = 1.5f;

    [Header("Phản ứng khi bị đánh")]
    [SerializeField] private float dodgeSpeed = 3.5f;
    [SerializeField] private float knockbackSpeed = 5f;
    [SerializeField, Range(0f, 1f)] private float defenseDamageReduction = 0.7f;
    [SerializeField, Min(0.1f)] private float emergencyDefenseDuration = 6f;

    [Header("Thích nghi cách đánh của Player")]
    [SerializeField] private int attacksToLearn = 4;
    [SerializeField] private int memorySize = 8;
    [SerializeField] private float counterCooldown = 1.4f;
    [SerializeField, Range(0.01f, 1f)] private float phase2HealthThreshold = 0.3f;
    [SerializeField] private float phase2SpeedMultiplier = 1.3f;
    [SerializeField] private float phase2DamageMultiplier = 1.25f;
    [SerializeField] private float phase2CooldownMultiplier = 0.7f;

    [Header("Phản ứng ngẫu nhiên khi bị đánh nhiều lần")]
    [SerializeField, Min(1)] private int hitsToTriggerRecoveryFlight = 4;
    [SerializeField, Min(0.1f)] private float recoveryFlightDuration = 5f;
    [SerializeField, Range(0f, 1f)] private float healFractionOfMissingHealth = 0.1f;

    [Header("Bay khi máu thấp")]
    [SerializeField, Min(0.1f)] private float phase2FlightDuration = 5f;

    [Header("Trạng thái hiện tại (để theo dõi trong Inspector)")]
    [SerializeField] private BossState currentState = BossState.Idle;

    private Rigidbody2D body;
    private SpriteRenderer sprite;
    private Animator animator;
    private DengsheHealth health;
    private Transform target;
    private Vector2 homePosition;
    private Vector2 desiredVelocity;
    private Vector2 recoilDirection;
    private Vector2 takeoffOrigin;
    private Vector2 landingPosition;
    private Vector2 recoveryHoverPoint;
    private Vector2? moveTarget;
    private readonly Queue<bool> recentAirAttacks = new Queue<bool>();
    private float moveSpeed;
    private float nextActionTime;
    private float nextCounterTime;
    private float stunnedUntil;
    private int facingDirection = 1;
    private bool initialized;
    private bool airborne;
    private bool hitApplied;
    private bool dead;
    private bool recoveryFlightRequested;
    private bool recoveryFlightActive;
    private bool phase2FlightActive;
    private bool landingToHome;
    private bool lowHealthFlightUsed;
    private int receivedHitCount;
    private float recoveryFlightEndsAt;
    private float phase2FlightEndsAt;
    private float emergencyDefenseUntil;

    // Khi máu dưới ngưỡng, Dengshe di chuyển nhanh và hồi đòn nhanh hơn.
    private bool IsPhase2 => health != null && health.HealthPercent <= phase2HealthThreshold;
    // MoveTowards áp dụng phase2SpeedMultiplier; giữ thuộc tính này ở tốc độ gốc để tránh nhân đôi.
    private float CurrentSpeed => flySpeed;
    private float CurrentAttackCooldown => attackCooldown * (IsPhase2 ? phase2CooldownMultiplier : 1f);

    public BossState CurrentState => currentState;
    public bool IsDodging => currentState == BossState.Dodge;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        health = GetComponent<DengsheHealth>();

        // Dengshe bay tự do, không bị trọng lực kéo xuống mặt đất.
        body.gravityScale = 0f;
        body.freezeRotation = true;
    }

    private void OnEnable()
    {
        MonsterLearningDirector.PlayerAttackObserved += ObservePlayerAttack;
    }

    private void OnDisable()
    {
        MonsterLearningDirector.PlayerAttackObserved -= ObservePlayerAttack;
    }

    private void Start()
    {
        homePosition = body.position;
        health.OnHealthChanged += OnHealthChanged;
        FindPlayer();

        // Báo lỗi sớm nếu Animator Controller thiếu state mà AI cần chạy.
        foreach (BossState state in System.Enum.GetValues(typeof(BossState)))
        {
            if (!animator.HasState(0, Animator.StringToHash("Base Layer." + state)))
            {
                Debug.LogError("Dengshe thiếu Animator State: " + state, this);
                enabled = false;
                return;
            }
        }

        initialized = true;
        ChangeState(BossState.Idle, true);
    }

    private void OnDestroy()
    {
        if (health != null) health.OnHealthChanged -= OnHealthChanged;
    }

    private void OnHealthChanged(int current, int maximum)
    {
        // Cập nhật phase 2 theo tỷ lệ máu và kết thúc AI khi hết máu.
        if (initialized && current <= 0) Die();
    }

    private void Update()
    {
        if (!initialized || dead) return;

        // Đứng yên trong thời gian hiệu ứng Freeze/Shock từ Player.
        if (Time.time < stunnedUntil)
        {
            desiredVelocity = Vector2.zero;
            moveTarget = null;
            if (currentState != BossState.Hurt) ChangeState(BossState.Hurt, true);
            return;
        }

        // Sau bốn cú trúng đòn, giữ thế thủ đủ sáu giây trước khi tiếp tục AI.
        if (Time.time < emergencyDefenseUntil)
        {
            desiredVelocity = Vector2.zero;
            moveTarget = null;
            AnimatorStateInfo defenseState = animator.GetCurrentAnimatorStateInfo(0);
            // Defense clip có Loop bật; chỉ khởi chạy lại nếu state bị đổi khỏi Defense.
            // Không dùng normalizedTime >= 1 vì giá trị này tăng liên tục trong clip Loop.
            if (currentState != BossState.Defense || !defenseState.IsName("Base Layer.Defense"))
                ChangeState(BossState.Defense, true);
            return;
        }
        if (emergencyDefenseUntil > 0f)
        {
            emergencyDefenseUntil = 0f;
            ChangeState(BossState.Idle, true);
        }

        // Chuyến bay ở phase 2 cũng có giới hạn thời gian. Kiểm tra ở đây để
        // Dengshe vẫn hạ cánh đúng hạn kể cả vừa đánh xong hoặc bị gián đoạn.
        if (phase2FlightActive && Time.time >= phase2FlightEndsAt)
        {
            phase2FlightActive = false;
            landingPosition = new Vector2(body.position.x, homePosition.y);
            landingToHome = false;
            ChangeState(BossState.Landing, true);
        }

        desiredVelocity = Vector2.zero;
        moveTarget = null;

        // Idle/Fly là trạng thái ra quyết định; các state còn lại chạy đến hết animation.
        if (currentState == BossState.Idle || currentState == BossState.Fly)
            UpdateDecision();
        else
            UpdateAction();
    }

    private void FixedUpdate()
    {
        if (!initialized || dead) return;

        // Dùng MovePosition hướng tới mục tiêu để bay không bị vượt quá điểm dừng.
        if (moveTarget.HasValue)
        {
            Vector2 delta = moveTarget.Value - body.position;
            if (delta.sqrMagnitude <= 0.01f)
                body.linearVelocity = Vector2.zero;
            else
                body.linearVelocity = Vector2.ClampMagnitude(delta / Time.fixedDeltaTime, moveSpeed);
        }
        else body.linearVelocity = desiredVelocity;
    }

    /// <summary>Cho spawner hoặc PlayerController đổi mục tiêu sau khi hồi sinh.</summary>
    public void SetTarget(Transform newTarget) => target = newTarget;

    private void FindPlayer()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject) target = playerObject.transform;
        else
        {
            PlayerHealth playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (playerHealth) target = playerHealth.transform;
            else target = null;
        }
    }

    private void UpdateDecision()
    {
        // Nếu đã đủ bốn lần trúng đòn, ưu tiên chuyến bay hồi phục trước các quyết định khác.
        if (recoveryFlightActive) { UpdateRecoveryFlight(); return; }
        if (recoveryFlightRequested && airborne)
        {
            StartRecoveryFlight();
            UpdateRecoveryFlight();
            return;
        }
        if (recoveryFlightRequested && !airborne) { ChangeState(BossState.Takeoff); return; }
        if (!IsPhase2) lowHealthFlightUsed = false;

        if (!target || !target.gameObject.activeInHierarchy) FindPlayer();
        bool playerDetected = target && Vector2.Distance(homePosition, target.position) <= detectRange;

        // Khi mất dấu Player, Dengshe quay về điểm gốc rồi hạ cánh.
        if (!playerDetected)
        {
            // Để AI có thể bay về điểm gốc rồi hạ cánh theo nhánh mất dấu Player.
            phase2FlightActive = false;
            ReturnHomeAndLand();
            return;
        }

        FaceTarget(target.position.x);
        if (!airborne && IsPhase2 && !lowHealthFlightUsed)
        {
            // Chỉ bắt đầu bay khi máu còn 30% hoặc ít hơn.
            ChangeState(BossState.Takeoff);
            return;
        }

        float horizontalDistance = Mathf.Abs(target.position.x - body.position.x);
        float verticalDistance = Mathf.Abs(target.position.y - body.position.y);
        float distance = Vector2.Distance(body.position, target.position);

        if (!airborne)
        {
            // Trước ngưỡng 30%, Dengshe vẫn đuổi theo trên mặt đất và phát Idle
            // vì bộ sprite hiện tại không có animation đi bộ riêng.
            if (Time.time >= nextActionTime && verticalDistance <= attackHeightRange &&
                SelectAttack(distance, horizontalDistance)) return;
            if (horizontalDistance > stopDistance)
            {
                ChangeState(BossState.Idle);
                MoveTowards(new Vector2(target.position.x, homePosition.y), CurrentSpeed);
            }
            else ChangeState(BossState.Idle);
            return;
        }

        if (Time.time >= nextActionTime && verticalDistance <= attackHeightRange && SelectAttack(distance, horizontalDistance))
            return;

        if (distance > stopDistance)
        {
            ChangeState(BossState.Fly);
            MoveTowards((Vector2)target.position + Vector2.up * hoverOffset, CurrentSpeed);
        }
        else ChangeState(BossState.Idle);
    }

    private bool SelectAttack(float distance, float horizontalDistance)
    {
        // Random đều giữa các đòn thường đang nằm trong tầm của Dengshe.
        BossState[] availableAttacks = new BossState[3];
        int attackCount = 0;
        if (horizontalDistance <= biteRange) availableAttacks[attackCount++] = BossState.Attack;
        if (horizontalDistance <= wingRange) availableAttacks[attackCount++] = BossState.Wing_Attack;
        if (horizontalDistance <= tailRange) availableAttacks[attackCount++] = BossState.Tail_Whip;

        // Khi có đòn thường hợp lệ, kỹ năng có 25% cơ hội; ở xa chỉ còn Skill.
        if (distance <= skillRange && (attackCount == 0 || Random.value < 0.25f))
        {
            ChangeState(BossState.Skill);
            return true;
        }

        if (attackCount == 0) return false;
        ChangeState(availableAttacks[Random.Range(0, attackCount)]);
        return true;
    }

    private void ReturnHomeAndLand()
    {
        // Nếu Dengshe chưa vào phase bay thì quay về điểm xuất phát sát mặt đất.
        if (!airborne)
        {
            if (Vector2.Distance(body.position, homePosition) <= 0.15f)
                ChangeState(BossState.Idle);
            else
            {
                ChangeState(BossState.Idle);
                MoveTowards(homePosition, CurrentSpeed);
            }
            return;
        }

        Vector2 hoverPoint = homePosition + Vector2.up * flightHeight;

        // Bay về phía trên điểm gốc trước để animation hạ cánh có đủ khoảng di chuyển.
        if (Vector2.Distance(body.position, hoverPoint) > 0.2f)
        {
            FaceTarget(hoverPoint.x);
            ChangeState(BossState.Fly);
            MoveTowards(hoverPoint, CurrentSpeed);
        }
        else
        {
            landingPosition = homePosition;
            landingToHome = true;
            ChangeState(BossState.Landing);
        }
    }

    /// <summary>Sau mỗi bốn hit thật, chọn ngẫu nhiên thủ hoặc bay hồi phục năm giây.</summary>
    public void RegisterHit()
    {
        if (dead || recoveryFlightActive || recoveryFlightRequested || Time.time < emergencyDefenseUntil) return;
        receivedHitCount++;
        if (receivedHitCount < hitsToTriggerRecoveryFlight) return;
        receivedHitCount = 0;

        if (Random.value < 0.5f)
        {
            emergencyDefenseUntil = Time.time + emergencyDefenseDuration;
            ChangeState(BossState.Defense, true);
        }
        else
        {
            recoveryFlightRequested = true;
        }
    }

    private void StartRecoveryFlight()
    {
        recoveryFlightRequested = false;
        recoveryFlightActive = true;
        recoveryFlightEndsAt = Time.time + recoveryFlightDuration;
        recoveryHoverPoint = body.position;
        receivedHitCount = 0;
    }

    private void UpdateRecoveryFlight()
    {
        if (Time.time >= recoveryFlightEndsAt)
        {
            // Chỉ hồi 10% lượng HP thiếu ở phase dưới/ngang ngưỡng 30%; trên ngưỡng,
            // chuyến bay chỉ dùng để né/đổi vị trí rồi hạ cánh.
            if (IsPhase2)
                health.HealMissingFraction(healFractionOfMissingHealth);
            recoveryFlightActive = false;
            lowHealthFlightUsed = IsPhase2;
            landingPosition = new Vector2(body.position.x, homePosition.y);
            landingToHome = false;
            ChangeState(BossState.Landing);
            return;
        }

        // Giữ Dengshe trên không tại vị trí bay đủ thời lượng đã cấu hình (mặc định 5 giây).
        ChangeState(BossState.Fly);
        MoveTowards(recoveryHoverPoint, CurrentSpeed);
    }

    private void UpdateAction()
    {
        switch (currentState)
        {
            case BossState.Takeoff:
                Vector2 takeoffTarget = takeoffOrigin + Vector2.up * flightHeight;
                MoveTowards(takeoffTarget, SpeedToFinishAt(takeoffTarget, takeoffSpeed));
                break;
            case BossState.Landing:
                MoveTowards(landingPosition, SpeedToFinishAt(landingPosition, landingSpeed));
                break;
            case BossState.Dodge:
                desiredVelocity = Vector2.left * facingDirection * dodgeSpeed;
                break;
            case BossState.Knockback:
                AnimatorStateInfo knockback = animator.GetCurrentAnimatorStateInfo(0);
                float progress = knockback.IsName("Base Layer.Knockback") ? Mathf.Clamp01(knockback.normalizedTime) : 0f;
                desiredVelocity = recoilDirection * knockbackSpeed * (1f - progress);
                break;
            case BossState.Attack:
                // Cú cắn lao nhẹ về trước trong đoạn giữa animation.
                AnimatorStateInfo attack = animator.GetCurrentAnimatorStateInfo(0);
                if (attack.IsName("Base Layer.Attack") && attack.normalizedTime >= 0.25f && attack.normalizedTime <= 0.5f)
                    desiredVelocity = Vector2.right * facingDirection * 1.5f;
                break;
        }

        if (!AnimationFinished()) return;
        // Không thoát state giữa chừng: chờ Rigidbody2D tới đúng điểm cất/hạ cánh.
        if (currentState == BossState.Takeoff &&
            Vector2.Distance(body.position, takeoffOrigin + Vector2.up * flightHeight) > 0.1f) return;
        if (currentState == BossState.Landing && Vector2.Distance(body.position, landingPosition) > 0.1f) return;
        if (currentState == BossState.Takeoff)
        {
            airborne = true;
            if (recoveryFlightRequested) StartRecoveryFlight();
            else if (IsPhase2)
            {
                lowHealthFlightUsed = true;
                phase2FlightActive = true;
                phase2FlightEndsAt = Time.time + phase2FlightDuration;
            }
        }
        if (currentState == BossState.Landing)
        {
            airborne = false;
            phase2FlightActive = false;
            if (landingToHome) lowHealthFlightUsed = false;
            landingToHome = false;
        }
        if (IsCombatState(currentState)) nextActionTime = Time.time + CurrentAttackCooldown;
        ChangeState(BossState.Idle);
    }

    private static bool IsCombatState(BossState state)
    {
        return state == BossState.Attack || state == BossState.Wing_Attack || state == BossState.Tail_Whip ||
               state == BossState.Skill || state == BossState.Defense || state == BossState.Dodge ||
               state == BossState.Hurt || state == BossState.Knockback;
    }

    private void MoveTowards(Vector2 point, float speed)
    {
        moveTarget = point;
        moveSpeed = speed * (IsPhase2 ? phase2SpeedMultiplier : 1f);
    }

    // Tăng tốc vừa đủ nếu cần để tới điểm cất/hạ cánh trước khi animation kết thúc.
    private float SpeedToFinishAt(Vector2 point, float minimumSpeed)
    {
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        if (!stateInfo.IsName("Base Layer." + currentState) || stateInfo.length <= 0f)
            return minimumSpeed;
        float timeLeft = Mathf.Max(Time.deltaTime, (1f - stateInfo.normalizedTime) * stateInfo.length);
        float neededSpeed = Vector2.Distance(body.position, point) / timeLeft;
        return Mathf.Max(minimumSpeed, neededSpeed);
    }

    private void FaceTarget(float x)
    {
        float difference = x - body.position.x;
        if (Mathf.Abs(difference) < 0.05f) return;
        facingDirection = difference > 0f ? 1 : -1;
        // Sprite sheet quay mặt phải mặc định nên chỉ flip khi Player ở bên trái.
        sprite.flipX = facingDirection < 0;
    }

    private void ChangeState(BossState next, bool force = false)
    {
        if (!force && currentState == next) return;
        if (next == BossState.Takeoff && !airborne) takeoffOrigin = body.position;
        currentState = next;
        desiredVelocity = Vector2.zero;
        moveTarget = null;
        hitApplied = false;
        animator.Play("Base Layer." + next, 0, 0f);
    }

    private bool AnimationFinished()
    {
        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        return info.IsName("Base Layer." + currentState) && info.normalizedTime >= 1f;
    }

    /// <summary>Được gọi từ Animation Event đúng frame va chạm của mỗi đòn đánh.</summary>
    public void AnimationHit()
    {
        if (!initialized || dead || hitApplied || !target) return;
        if (!animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer." + currentState)) return;

        float range;
        int damage;
        switch (currentState)
        {
            case BossState.Attack: range = biteRange; damage = biteDamage; break;
            case BossState.Wing_Attack: range = wingRange; damage = wingDamage; break;
            case BossState.Tail_Whip: range = tailRange; damage = tailDamage; break;
            case BossState.Skill: range = skillRange; damage = skillDamage; break;
            default: return;
        }

        hitApplied = true;
        if (IsPhase2) damage = Mathf.RoundToInt(damage * phase2DamageMultiplier);

        // Skill phun dải lửa nhìn thấy được từ miệng Dengshe tới đúng vị trí Player.
        if (currentState == BossState.Skill)
        {
            Vector2 fireOrigin = body.position + new Vector2(facingDirection * 0.85f, 1.05f);
            DengsheFireBreathVFX.Play(fireOrigin, target.position, skillRange,
                sprite.sortingLayerID, sprite.sortingOrder);
        }

        PlayerHealth playerHealth = target.GetComponent<PlayerHealth>();
        if (!playerHealth) playerHealth = target.GetComponentInParent<PlayerHealth>();
        if (!playerHealth) playerHealth = target.GetComponentInChildren<PlayerHealth>();
        if (!playerHealth || playerHealth.enabled == false) return;

        Vector2 playerPosition = playerHealth.transform.position;
        float dx = Mathf.Abs(playerPosition.x - transform.position.x);
        float dy = Mathf.Abs(playerPosition.y - transform.position.y);
        if (currentState == BossState.Skill)
        {
            // Vùng gây sát thương dùng cùng chiều dài với dải lửa; Player đang bay
            // vẫn trúng nếu nằm trong Skill Range và Attack Height Range.
            Vector2 fireOrigin = body.position + new Vector2(facingDirection * 0.85f, 1.05f);
            if (Vector2.Distance(fireOrigin, playerPosition) <= skillRange && dy <= attackHeightRange)
                playerHealth.TakeDamage(damage);
        }
        else if (dx <= range && dy <= attackHeightRange) playerHealth.TakeDamage(damage);
    }

    /// <summary>Ghi nhận đòn Player và chọn né/phòng thủ sau khi có đủ dữ liệu gần đây.</summary>
    public void ObservePlayerAttack(Transform player, int comboStep, bool isAirAttack)
    {
        if (dead || !player || (target && target != player) ||
            Mathf.Abs(player.position.x - transform.position.x) > detectRange) return;

        target = player;
        recentAirAttacks.Enqueue(isAirAttack);
        while (recentAirAttacks.Count > Mathf.Max(attacksToLearn, memorySize)) recentAirAttacks.Dequeue();
        if ((recentAirAttacks.Count < attacksToLearn && MonsterLearningDirector.Attacks < attacksToLearn) ||
            IsCombatState(currentState) || Time.time < nextCounterTime) return;

        int aerialCount = 0;
        foreach (bool aerial in recentAirAttacks) if (aerial) aerialCount++;
        float localAerialRatio = recentAirAttacks.Count == 0 ? 0f : aerialCount / (float)recentAirAttacks.Count;
        bool oftenAerial = localAerialRatio >= 0.5f || MonsterLearningDirector.PrefersAerial;
        bool heavyCombo = !isAirAttack && comboStep >= 2 && MonsterLearningDirector.PrefersHeavyCombo;
        bool rapidAttacks = MonsterLearningDirector.IsAggressive;
        if (!oftenAerial && !heavyCombo && !rapidAttacks) return;

        nextCounterTime = Time.time + counterCooldown;
        FaceTarget(player.position.x);
        string learnedResponse = MonsterLearningDirector.ChooseCounter(Random.value);
        ChangeState(oftenAerial || learnedResponse == "Dodge" || learnedResponse == "AntiAir"
            ? BossState.Dodge : BossState.Defense);
    }

    /// <summary>Trả sát thương cuối cùng và cho biết Dengshe đã đỡ/né đòn chưa.</summary>
    public int AdjustIncomingDamage(int damage, out bool countered)
    {
        countered = false;
        if (currentState == BossState.Dodge)
        {
            countered = true;
            return 0;
        }
        if (currentState == BossState.Defense || Time.time < emergencyDefenseUntil)
        {
            countered = true;
            return Mathf.Max(1, Mathf.RoundToInt(damage * (1f - defenseDamageReduction)));
        }
        return damage;
    }

    /// <summary>Chạy Hurt hoặc Knockback sau khi Dengshe nhận sát thương.</summary>
    public void OnDamaged(Vector2 attackerPosition, bool heavyAttack, bool countered)
    {
        if (dead || countered) return;
        if (currentState == BossState.Takeoff || currentState == BossState.Landing)
            airborne = Vector2.Distance(body.position, homePosition) > 0.15f;

        if (heavyAttack)
        {
            recoilDirection = (body.position - attackerPosition).normalized;
            if (recoilDirection.sqrMagnitude < 0.01f) recoilDirection = Vector2.left * facingDirection;
            ChangeState(BossState.Knockback, true);
        }
        else ChangeState(BossState.Hurt, true);
    }

    /// <summary>Dừng di chuyển và tấn công tạm thời do Freeze hoặc Shock.</summary>
    public void ApplyStun(float duration)
    {
        if (dead) return;
        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + Mathf.Max(0f, duration));
        ChangeState(BossState.Hurt, true);
    }

    private void Die()
    {
        if (dead) return;
        dead = true;
        ChangeState(BossState.Die, true);
        body.linearVelocity = Vector2.zero;
        foreach (Collider2D hitCollider in GetComponents<Collider2D>()) hitCollider.enabled = false;
        body.simulated = false;
        // Giữ object để animation chết phát xong rồi mới dọn khỏi scene.
        Destroy(gameObject, 1.8f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(Application.isPlaying && initialized ? (Vector3)homePosition : transform.position, detectRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, biteRange);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, wingRange);
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, skillRange);
    }
}
