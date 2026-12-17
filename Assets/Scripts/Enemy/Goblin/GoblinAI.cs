using UnityEngine;
using Assets.Scripts.Enemy;

/// <summary>
/// "CƠ THỂ" của Goblin: di chuyển, đánh, animation, hurt, CC, chết.
/// Phần suy nghĩ/học theo người chơi nằm ở AdaptiveBrain (dùng chung cho mọi boss).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class GoblinAI : MonoBehaviour
{
    private enum State
    {
        Patrol,
        Chase,
        Attack,
        Hurt,
        CrowdControlled, // Dùng cho Stun, Freeze, Shock
        Dodge,           // Né đòn (lùi nhanh, rồi phản đòn)
        Retreat,         // Lùi lại chờ thời cơ
        Dead
    }

    [Header("Sprite Orientation")]
    [Tooltip("Tích chọn nếu hình ảnh gốc quay mặt về bên PHẢI. Bỏ tích nếu quay bên TRÁI.")]
    public bool spriteFacesRight = true;

    [Header("Move & Patrol Settings")]
    public float moveSpeed = 2.5f;
    public float chaseSpeedMultiplier = 1.6f;
    public float patrolDistance = 4f;

    [Header("Detection & Attack Ranges")]
    public float detectRange = 7f;
    public float attackRange = 1.8f;
    public LayerMask playerLayer;

    [Header("Attack Timing & Hitbox")]
    public float hitTime = 0.3f;
    public float attackDuration = 0.7f;
    public float attackCooldown = 1.0f;
    public int damage = 20;
    public Transform attackPoint;
    public float attackRadius = 1.2f;

    [Header("CC Settings")]
    public float defaultCCDuration = 1.5f;

    [Header("Ground Check Settings")]
    public string groundLayerName = "Group";
    public float groundRayExtraDistance = 0.25f;
    public float groundSitOffset = 0.18f;

    [Header("Cách thực hiện né / lùi (riêng của Goblin)")]
    public float dodgeSpeed = 6f;
    public float dodgeDuration = 0.25f;
    public bool counterAfterDodge = true;     // Né xong, nếu người chơi vừa chém hụt thì phản đòn ngay
    public bool dodgeSuperArmor = true;       // Đang né thì không bị khựng (vẫn mất máu)
    public float retreatSpeed = 3.5f;
    public float retreatDuration = 0.6f;
    public string dodgeAnimTrigger = "";      // Để trống nếu chưa có animation né (dùng anim chạy)

    private State currentState;

    private Rigidbody2D rb;
    private Animator anim;
    private CapsuleCollider2D col;
    private EnemyHealth enemyHealth;
    private Transform player;

    private Vector2 startPoint;
    private int patrolDir = 1;
    private float attackTimer;
    private float cooldownTimer;
    private bool hasDealtDamage;

    private bool hasDied;
    private bool isWaitingGroundToDie;
    private bool hasTriggeredDeathAnim;

    // Bộ não dùng chung (có thể để trống: goblin sẽ chạy AI mặc định)
    private AdaptiveBrain brain;
    private float startHp;
    private float evadeTimer, evadeSpeed, evadeDuration;
    private bool counterAfterEvade;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        col = GetComponent<CapsuleCollider2D>();
        enemyHealth = GetComponent<EnemyHealth>();
        brain = GetComponent<AdaptiveBrain>();

        if (enemyHealth == null)
        {
            Debug.LogError($"LỖI: {name} đang thiếu component EnemyHealth!", this);
        }
        if (brain == null)
        {
            Debug.LogWarning($"[Goblin] {name} chưa có AdaptiveBrain, sẽ dùng AI mặc định (không học).", this);
        }

        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    void Start()
    {
        startPoint = transform.position;
        currentState = State.Patrol;
        if (enemyHealth != null) startHp = enemyHealth.hp; // nhớ máu ban đầu để tính % máu
    }

    void OnEnable()
    {
        EnemyEvents.OnHit += HandleEventHit;
        EnemyEvents.OnStatus += HandleEventStatus;
        EnemyEvents.OnDeath += HandleEventDeath;
    }

    void OnDisable()
    {
        EnemyEvents.OnHit -= HandleEventHit;
        EnemyEvents.OnStatus -= HandleEventStatus;
        EnemyEvents.OnDeath -= HandleEventDeath;
    }

    private float desiredMoveX;
    private bool isChasing;

    void Update()
    {
        if (currentState == State.Dead || hasDied) return;

        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        DetectPlayer();
        StateMachine();
        UpdateAnimator();
    }

    void FixedUpdate()
    {
        if (currentState == State.Dead || hasDied) return;

        if (currentState == State.Patrol || currentState == State.Chase || currentState == State.Attack
            || currentState == State.Dodge || currentState == State.Retreat)
        {
            rb.linearVelocity = new Vector2(desiredMoveX, rb.linearVelocity.y);
        }
    }

    // =========================================================
    // 1. QUÉT TÌM NGƯỜI CHƠI
    // =========================================================
    void DetectPlayer()
    {
        Collider2D hit = Physics2D.OverlapCircle(transform.position, detectRange, playerLayer);
        player = hit ? hit.transform : null;

        // Báo cho bộ não biết mục tiêu (nó tự tìm PlayerActionTracker)
        if (player != null && brain != null) brain.SetTarget(player);
    }

    // =========================================================
    // 2. MÁY TRẠNG THÁI (STATE MACHINE)
    // =========================================================
    void StateMachine()
    {
        switch (currentState)
        {
            case State.Patrol:
                if (player != null)
                {
                    currentState = State.Chase;
                    return;
                }
                HandlePatrol();
                break;

            case State.Chase:
                if (player == null)
                {
                    currentState = State.Patrol;
                    return;
                }
                HandleChase();
                break;

            case State.Attack:
                StopMovement();
                HandleAttack();
                break;

            case State.Dodge:
            case State.Retreat:
                HandleEvade();
                break;

            case State.Hurt:
            case State.CrowdControlled:
                StopMovement();
                break;
        }
    }

    // =========================================================
    // 3. HÀNH VI TUẦN TRA & TRUY ĐUỔI
    // =========================================================
    void HandlePatrol()
    {
        isChasing = false;
        float leftBound = startPoint.x - patrolDistance;
        float rightBound = startPoint.x + patrolDistance;

        if (transform.position.x >= rightBound) patrolDir = -1;
        else if (transform.position.x <= leftBound) patrolDir = 1;

        desiredMoveX = patrolDir * moveSpeed;
        FlipTowards(patrolDir);
    }

    void HandleChase()
    {
        float distToPlayer = Vector2.Distance(transform.position, player.position);
        float dirToPlayer = Mathf.Sign(player.position.x - transform.position.x);

        FlipTowards(dirToPlayer);

        // Hỏi bộ não: có nên làm gì đặc biệt không?
        if (brain != null)
        {
            LearnedAction learned = brain.Think(distToPlayer, HpRatio(), attackRange);
            if (learned != LearnedAction.Default && ExecuteLearned(learned)) return;

            // Bộ não đang cân nhắc -> đứng nhìn người chơi, chưa lao vào đánh
            if (brain.IsPending)
            {
                isChasing = false;
                StopMovement();
                return;
            }
        }

        if (distToPlayer <= attackRange)
        {
            isChasing = false;
            StopMovement();
            if (cooldownTimer <= 0f)
            {
                StartAttack();
            }
        }
        else
        {
            isChasing = true;
            desiredMoveX = dirToPlayer * moveSpeed * chaseSpeedMultiplier;
        }
    }

    void StopMovement()
    {
        desiredMoveX = 0f;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    float HpRatio()
    {
        if (enemyHealth == null || startHp <= 0f) return 1f;
        return Mathf.Clamp01((float)enemyHealth.hp / startHp);
    }

    // =========================================================
    // 3b. THỰC HIỆN QUYẾT ĐỊNH CỦA BỘ NÃO (cách làm riêng của Goblin)
    // =========================================================

    /// <summary>Trả về true nếu đã đổi state (né/lùi).</summary>
    bool ExecuteLearned(LearnedAction action)
    {
        Debug.Log($"[Goblin] Não quyết định: {action}");
        switch (action)
        {
            case LearnedAction.Dodge:
                // Sau lưng là vách hoặc vực thì không né (tránh tự rơi xuống vực)
                if (!HasRoomBehind(dodgeSpeed * dodgeDuration)) return false;
                StartEvade(State.Dodge, dodgeSpeed, dodgeDuration, counterAfterDodge);
                if (!string.IsNullOrEmpty(dodgeAnimTrigger)) anim.SetTrigger(dodgeAnimTrigger);
                return true;

            case LearnedAction.Retreat:
                if (!HasRoomBehind(retreatSpeed * retreatDuration)) return false;
                StartEvade(State.Retreat, retreatSpeed, retreatDuration, false);
                return true;

            case LearnedAction.Counter:
                cooldownTimer = 0f; // cho phép đánh ngay, HandleChase sẽ tự StartAttack khi đủ gần
                return false;
        }
        return false;
    }

    /// <summary>Phía sau lưng goblin (ngược hướng người chơi) có đủ chỗ để lùi không?</summary>
    bool HasRoomBehind(float distance)
    {
        int mask = LayerMask.GetMask(groundLayerName);
        if (mask == 0 || col == null || player == null) return true; // thiếu thông tin thì cứ né

        float back = -Mathf.Sign(player.position.x - transform.position.x);
        float reach = distance + 0.3f;
        Bounds b = col.bounds;

        // Có vách chắn phía sau không?
        if (Physics2D.Raycast(b.center, new Vector2(back, 0f), reach, mask).collider != null)
            return false;

        // Điểm đáp có nền đỡ không? (tránh né rơi xuống vực)
        Vector2 landing = new Vector2(b.center.x + back * reach, b.min.y + 0.1f);
        return Physics2D.Raycast(landing, Vector2.down, 0.6f, mask).collider != null;
    }

    void StartEvade(State state, float speed, float duration, bool counter)
    {
        currentState = state;
        evadeSpeed = speed;
        evadeDuration = duration;
        counterAfterEvade = counter;
        evadeTimer = 0f;
    }

    /// <summary>Lùi ra xa người chơi (vẫn quay mặt về phía họ), hết giờ thì quay lại Chase.</summary>
    void HandleEvade()
    {
        isChasing = false;
        float dir = player != null ? Mathf.Sign(player.position.x - transform.position.x) : 0f;
        if (dir != 0f) FlipTowards(dir);

        desiredMoveX = -dir * evadeSpeed;

        evadeTimer += Time.deltaTime;
        if (evadeTimer >= evadeDuration)
        {
            // Chỉ phản đòn ngay nếu người chơi thật sự vừa chém hụt. Né vào hư không thì không lao vào nữa.
            if (counterAfterEvade && brain != null && brain.PlayerJustAttacked(evadeDuration + 0.3f))
                cooldownTimer = 0f;
            currentState = (player != null) ? State.Chase : State.Patrol;
        }
    }

    // =========================================================
    // 4. HÀNH VI TẤN CÔNG
    // =========================================================
    void StartAttack()
    {
        currentState = State.Attack;
        attackTimer = 0f;
        hasDealtDamage = false;
        if (brain != null) brain.CancelPending();
        anim.SetTrigger("Attack");
    }

    void HandleAttack()
    {
        attackTimer += Time.deltaTime;

        if (!hasDealtDamage && attackTimer >= hitTime)
        {
            DealDamage();
            hasDealtDamage = true;
        }

        if (attackTimer >= attackDuration)
        {
            anim.ResetTrigger("Attack");
            cooldownTimer = attackCooldown;
            currentState = (player != null) ? State.Chase : State.Patrol;
        }
    }

    void DealDamage()
    {
        if (!attackPoint) return;

        Collider2D hit = Physics2D.OverlapCircle(attackPoint.position, attackRadius, playerLayer);
        if (hit != null)
        {
            PlayerHealth hp = hit.GetComponentInParent<PlayerHealth>();
            if (hp != null) hp.TakeDamage(damage);
        }
    }

    // =========================================================
    // 5. XỬ LÝ SÁT THƯƠNG, KHỐNG CHẾ & CHẾT
    // =========================================================
    void HandleEventHit(EnemyHealth e, int dmg)
    {
        if (e != enemyHealth || hasDied || currentState == State.Dead) return;
        if (enemyHealth != null && (enemyHealth.isDead || enemyHealth.hp <= 0)) return;

        if (currentState == State.CrowdControlled) return;

        // Đang né thì không bị khựng (vẫn mất máu vì EnemyHealth đã trừ rồi)
        if (currentState == State.Dodge && dodgeSuperArmor) return;

        if (brain != null) brain.CancelPending();
        currentState = State.Hurt;
        StopMovement();
        anim.SetTrigger("Hurt");

        CancelInvoke(nameof(RecoverFromState));
        Invoke(nameof(RecoverFromState), 0.25f);
    }

    void HandleEventStatus(EnemyHealth e, StatusType type)
    {
        if (e != enemyHealth || hasDied || currentState == State.Dead) return;

        int effectType = 0;
        float ccDuration = defaultCCDuration;
        switch (type)
        {
            case StatusType.Shock: effectType = 1; ccDuration = 0.35f; break;
            case StatusType.Silence: effectType = 2; break;
            case StatusType.Freeze: effectType = 3;ccDuration = 1.2f; break;
        }

        if (effectType > 0)
        {
            ApplyCrowdControl(effectType, ccDuration);
        }
    }

    void HandleEventDeath(EnemyHealth e)
    {
        if (e != enemyHealth || hasDied) return;
        hasDied = true;
        Die();
    }

    void ApplyCrowdControl(int effectType, float duration)
    {
        if (hasDied || currentState == State.Dead) return;

        if (brain != null) brain.CancelPending();
        currentState = State.CrowdControlled;
        StopMovement();

        anim.SetInteger("EffectType", effectType);
        anim.SetTrigger("HitEffect");

        CancelInvoke(nameof(RecoverFromState));
        Invoke(nameof(RecoverFromState), duration);
    }

    void RecoverFromState()
    {
        if (hasDied || currentState == State.Dead) return;

        currentState = (player != null) ? State.Chase : State.Patrol;

        anim.SetInteger("EffectType", 0);
    }

    void Die()
    {
        currentState = State.Dead;
        isWaitingGroundToDie = true;
        hasTriggeredDeathAnim = false;
        if (brain != null) brain.CancelPending();

        StopAllCoroutines();
        CancelInvoke();

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        if (IsGrounded())
        {
            FinishLandingAndPlayDie();
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (!isWaitingGroundToDie || hasTriggeredDeathAnim) return;

        int groundLayer = LayerMask.NameToLayer(groundLayerName);
        bool matchedLayer = groundLayer != -1 && collision.gameObject.layer == groundLayer;
        bool matchedTag = collision.gameObject.CompareTag("Ground");

        if (matchedLayer || matchedTag)
        {
            FinishLandingAndPlayDie();
        }
    }

    void FinishLandingAndPlayDie()
    {
        if (hasTriggeredDeathAnim) return;

        isWaitingGroundToDie = false;
        hasTriggeredDeathAnim = true;

        int groundMask = LayerMask.GetMask(groundLayerName);
        if (groundMask != 0)
        {
            Vector2 rayOrigin = col != null
                ? new Vector2(col.bounds.center.x, col.bounds.center.y)
                : (Vector2)transform.position;

            RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.down, 10f, groundMask);
            if (hit.collider != null)
            {
                Vector3 pos = transform.position;
                pos.y = hit.point.y + groundSitOffset;
                transform.position = pos;
                Debug.Log($"[FinishDie] rayHit=True, hitY={hit.point.y:F2}, newY={pos.y:F2}");
            }
            else
            {
                Debug.Log($"[FinishDie] rayHit=False, curY={transform.position.y:F2}");
            }
        }

        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;

        if (anim.speed <= 0f)
            anim.speed = 1f;

        anim.SetTrigger("Die");
    }

    bool IsGrounded()
    {
        int groundMask = LayerMask.GetMask(groundLayerName);
        if (groundMask == 0 || col == null) return false;

        Vector2 origin = new Vector2(col.bounds.center.x, col.bounds.min.y + 0.02f);
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 0.08f, groundMask);
        return hit.collider != null;
    }

    // =========================================================
    // 6. HỖ TRỢ LẬT MẶT & ANIMATOR
    // =========================================================
    void FlipTowards(float moveDirection)
    {
        if (Mathf.Abs(moveDirection) < 0.01f) return;

        float facingSign = spriteFacesRight ? Mathf.Sign(moveDirection) : -Mathf.Sign(moveDirection);

        Vector3 scale = transform.localScale;
        scale.x = facingSign * Mathf.Abs(scale.x);
        transform.localScale = scale;
    }

    void UpdateAnimator()
    {
        // Dùng Mathf.Abs(desiredMoveX) để animation không bị nhấp nháy khi va chạm làm giảm vận tốc tức thời
        anim.SetFloat("Speed", Mathf.Abs(desiredMoveX));
        anim.SetBool("IsChasing", isChasing);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        if (attackPoint)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
        }
    }
}