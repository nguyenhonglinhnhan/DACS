using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;
using TaotieBoss;
using JadeSerpentGame;
using SG;
public class PlayerController : MonoBehaviour, ITaotieTarget
{
    // =========================================================
    // COMPONENTS
    // =========================================================

    [Header("Components")]
    public Rigidbody2D rb;
    public Animator anim;
    public SpriteRenderer sr;

    // =========================================================
    // MOVEMENT
    // =========================================================

    [Header("Movement")]
    public float moveSpeed = 6f;
    public float jumpForce = 14f;

    [Header("Gravity")]
    public float gravityScale = 3f;
    public float fallMultiplier = 2.5f;

    // =========================================================
    // DASH
    // =========================================================

    [Header("Dash")]
    public float dashSpeed = 18f;
    public float dashDuration = 0.15f;
    public float dashCooldown = 0.5f;

    bool isDashing;
    float dashTimer;
    float dashCooldownTimer;

    // =========================================================
    // GROUND
    // =========================================================

    [Header("Ground")]
    public Transform groundCheck;
    public float groundRadius = 0.15f;
    public LayerMask groundLayer;

    bool isGrounded;

    // =========================================================
    // COMBAT
    // =========================================================

    [Header("Combat")]
    public BoxCollider2D hitBox;
    public LayerMask enemyLayer;
    Vector3 hitBoxLocalPos;

    [Header("Damage")]
    public int combo1Damage = 5;
    public int combo2Damage = 12;
    public int combo3Damage = 25;
    public int airAttackDamage = 18;

    [Header("Knockback")]
    public float combo3Knockback = 8f;
    public float airAttackKnockback = 10f;

    [Header("Combo")]
    public float comboResetTime = 0.8f;

    int comboStep;
    float comboResetTimer;

    bool isAttacking;
    bool inputBuffered;
    bool isAirAttack;

    Coroutine attackRoutine;
    // =========================================================
    // HEALTH
    // =========================================================

    [Header("Health")]
    public int maxHealth = 100;

    int currentHealth;

    bool isDead;
    public bool IsDead => isDead;
    public int CurrentHealth => currentHealth;

    // Taotie dùng thanh máu và collider thân sẵn có của Player, không dùng HitBox đánh.
    PlayerHealth taotieHealthSource;
    Collider2D taotieHurtbox;
    public event System.Action<TaotiePlayerAction> CombatAction;
    // Gửi mục tiêu và HP trước đòn đánh để HUD hiển thị đúng phần máu vừa mất.
    public event System.Action<Transform, float> BossHitConfirmed;
    bool ITaotieTarget.IsAlive => this && isActiveAndEnabled && !isDead &&
        (!taotieHealthSource || !taotieHealthSource.IsDead);
    Transform ITaotieTarget.TargetTransform => transform;
    Collider2D ITaotieTarget.Hurtbox => taotieHurtbox;

    bool ITaotieTarget.ReceiveTaotieHit(int damage, Vector2 knockback)
    {
        if (!((ITaotieTarget)this).IsAlive || isDashing || damage <= 0) return false;
        if (taotieHealthSource) taotieHealthSource.TakeDamage(damage);
        else TakeDamageFromKunPeng(damage);
        if (((ITaotieTarget)this).IsAlive) ApplyKunPengImpact(knockback, 1f, 0f, 0f);
        return true;
    }

    void ITaotieTarget.ApplyTaotiePull(Vector2 velocity, float fixedDeltaTime)
    {
        if (!((ITaotieTarget)this).IsAlive || isDashing || !rb || Time.time < kunPengKnockbackUntil) return;
        // Tính lại vận tốc ngang mỗi bước vật lý để lực hút không cộng dồn.
        // Người chơi vẫn chạy ra ngoài, nhảy hoặc lướt thoát được.
        float inputX = isAttacking && !isAirAttack ? 0f : move * moveSpeed * kunPengSlowMultiplier;
        rb.linearVelocity = new Vector2(inputX + velocity.x, rb.linearVelocity.y);
    }

    // Trạng thái do kỹ năng của KunPeng áp dụng; không thay đổi HP hay HUD hiện có.
    float kunPengSlowMultiplier = 1f;
    float kunPengSlowUntil;
    float kunPengFreezeUntil;
    float kunPengKnockbackUntil;

    // =========================================================
    // INPUT
    // =========================================================
    PlayerInputActions inputActions;

    float move;
    bool jump;
    bool dash;

    float facing = 1f;
    // =========================================================
    // UNITY
    // =========================================================
    PlayerActionTracker tracker;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        tracker = GetComponent<PlayerActionTracker>();
        if (tracker == null) tracker = GetComponentInChildren<PlayerActionTracker>();
        if (tracker == null)
        {
            tracker = gameObject.AddComponent<PlayerActionTracker>();
            tracker.showDebug = false;
        }
        // Khởi tạo Input System
        inputActions = new PlayerInputActions();

        rb.gravityScale = gravityScale;

        currentHealth = maxHealth;
        taotieHealthSource = GetComponent<PlayerHealth>();
        foreach (var body in GetComponents<Collider2D>())
            if (!body.isTrigger) { taotieHurtbox = body; break; }

        hitBoxLocalPos = hitBox.transform.localPosition;
    }
    // =========================================================
    // INPUT SYSTEM
    // =========================================================

    /// <summary>
    /// Bật Input System khi object active
    /// </summary>
    void OnEnable()
    {
        // Unity có thể gọi OnEnable lại sau domain reload; tạo lại wrapper nếu nó đã mất.
        if (inputActions == null)
            inputActions = new PlayerInputActions();
        inputActions.Enable();
    }



    /// <summary>
    /// Tắt Input System khi object disable
    /// </summary>
    void OnDisable()
    {
        // Tránh NullReference khi component bị disable trước khi Awake khởi tạo Input System.
        if (inputActions != null)
            inputActions.Disable();
    }

    void OnDestroy()
    {
        // Giải phóng các InputAction khi Player bị hủy hoặc scene được unload.
        if (inputActions == null) return;
        inputActions.Disable();
        inputActions.Dispose();
        inputActions = null;
    }

    void Update()
    {
        if (isDead)
            return;

        ReadInput();

        if (Time.time < kunPengFreezeUntil)
        {
            move = 0f;
            jump = false;
            dash = false;
        }
        if (Time.time >= kunPengSlowUntil) kunPengSlowMultiplier = 1f;

        GroundCheck();

        HandleJump();
        HandleDash();
        HandleMove();

        HandleBetterFall();

        HandleAnimation();

        HandleComboReset();
    }

    // =========================================================
    // INPUT
    // =========================================================

    void ReadInput()
    {
        // Phòng trường hợp script được khôi phục trong lúc đang chạy.
        if (inputActions == null)
        {
            inputActions = new PlayerInputActions();
            inputActions.Enable();
        }

        // =====================================================
        // MOVE
        // =====================================================

        move =
            inputActions.Player.Move
            .ReadValue<Vector2>().x;

        // =====================================================
        // JUMP
        // =====================================================

        jump =
            inputActions.Player.Jump.triggered;

        // =====================================================
        // DASH
        // =====================================================

        dash =
            inputActions.Player.Dash.triggered;

        // =====================================================
        // ATTACK
        // =====================================================

        if (inputActions.Player.Attack.triggered)
        {
            if (isAttacking)
            {
                inputBuffered = true;
            }
            else
            {
                StartAttack();
            }
        }
    }

    // =========================================================
    // MOVE
    // =========================================================

    void HandleMove()
    {
        if (isDashing || Time.time < kunPengKnockbackUntil)
            return;

        // ground combo khóa di chuyển
        if (isAttacking && !isAirAttack)
            return;

        rb.linearVelocity = new Vector2(
            move * moveSpeed * kunPengSlowMultiplier,
            rb.linearVelocity.y
        );

        if (move != 0)
            facing = Mathf.Sign(move);

        sr.flipX = facing < 0;
        // =====================================================
        // Flip hitbox theo hướng nhân vật
        // =====================================================

        Vector3 pos = hitBox.transform.localPosition;

        pos.x = Mathf.Abs(hitBoxLocalPos.x) * facing;

        hitBox.transform.localPosition = pos;
    }
    void Track(PlayerAction action, float recovery = 0f, int dodgeDir = 0, float activeTime = .1f)
    {
        if (tracker == null) return;
        tracker.Record(action, recovery, dodgeDir, activeTime);
    }
    // =========================================================
    // JUMP
    // =========================================================

    void HandleJump()
    {
        if (jump && isGrounded && !isDashing && Time.time >= kunPengFreezeUntil && Time.time >= kunPengKnockbackUntil)
        {
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                jumpForce
            );
            Track(PlayerAction.Jump);
            CombatAction?.Invoke(TaotiePlayerAction.Jump);
        }

    }

    // =========================================================
    // BETTER FALL
    // =========================================================

    void HandleBetterFall()
    {
        if (rb.linearVelocity.y < 0)
        {
            rb.linearVelocity += Vector2.up *
                Physics2D.gravity.y *
                (fallMultiplier - 1) *
                Time.deltaTime;
        }
    }

    // =========================================================
    // DASH
    // =========================================================

    void HandleDash()
    {
        if (Time.time < kunPengFreezeUntil || Time.time < kunPengKnockbackUntil)
        {
            dash = false;
            return;
        }
        if (dashCooldownTimer > 0)
            dashCooldownTimer -= Time.deltaTime;

        if (
            dash &&
            !isDashing &&
            !isAttacking &&
            dashCooldownTimer <= 0
        )
        {
            StartDash();
        }

        if (!isDashing)
            return;

        dashTimer -= Time.deltaTime;

        if (dashTimer <= 0)
            EndDash();
    }

    /// <summary>Áp dụng lực đẩy, làm chậm hoặc khóa chạy/nhảy từ đòn của KunPeng.</summary>
    public void ApplyKunPengImpact(Vector2 impulse, float slowMultiplier, float slowSeconds, float freezeSeconds)
    {
        if (isDead) return;
        if (impulse.sqrMagnitude > 0f && rb)
        {
            rb.AddForce(impulse, ForceMode2D.Impulse);
            kunPengKnockbackUntil = Mathf.Max(kunPengKnockbackUntil, Time.time + 0.22f);
        }
        if (slowSeconds > 0f)
        {
            kunPengSlowMultiplier = Mathf.Min(kunPengSlowMultiplier, Mathf.Clamp(slowMultiplier, 0.1f, 1f));
            kunPengSlowUntil = Mathf.Max(kunPengSlowUntil, Time.time + slowSeconds);
        }
        if (freezeSeconds > 0f)
            kunPengFreezeUntil = Mathf.Max(kunPengFreezeUntil, Time.time + freezeSeconds);
    }

    /// <summary>Dùng khi scene chưa gắn PlayerHealth; tái sử dụng HP đang có trên controller.</summary>
    public void TakeDamageFromKunPeng(float damage)
    {
        if (isDead || damage <= 0f) return;
        currentHealth = Mathf.Max(0, currentHealth - Mathf.CeilToInt(damage));
        if (currentHealth > 0) return;
        isDead = true;
        if (anim && HasAnimatorTrigger(anim, "Die")) anim.SetTrigger("Die");
        if (rb)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
        if (GameManager.Instance) GameManager.Instance.GameOver();
    }

    private static bool HasAnimatorTrigger(Animator animator, string triggerName)
    {
        foreach (AnimatorControllerParameter parameter in animator.parameters)
            if (parameter.name == triggerName && parameter.type == AnimatorControllerParameterType.Trigger) return true;
        return false;
    }

    void StartDash()
    {
        isDashing = true;
        CombatAction?.Invoke(TaotiePlayerAction.Dodge);

        dashTimer = dashDuration;
        dashCooldownTimer = dashCooldown;

        rb.gravityScale = 0;

        float dir =
            move != 0
            ? Mathf.Sign(move)
            : facing;

        Track(PlayerAction.Dodge, 0f, (int)dir);

        rb.linearVelocity = new Vector2(
            dir * dashSpeed,
            0
        );

        anim.SetBool("IsDashing", true);
    }

    void EndDash()
    {
        isDashing = false;

        rb.gravityScale = gravityScale;

        anim.SetBool("IsDashing", false);
    }

    // =========================================================
    // ATTACK
    // =========================================================

    void StartAttack()
    {
        if (attackRoutine != null)
            StopCoroutine(attackRoutine);

        isAirAttack = !isGrounded;

        // AIR ATTACK không cộng combo
        if (!isAirAttack)
        {
            comboStep++;

            if (comboStep > 3)
                comboStep = 1;

            comboResetTimer = comboResetTime;
        }

        //Thời gian người chơi bị "khóa" trong đòn đánh = sơ hở để boss phản đòn
        float recovery = isAirAttack
        ? 0.46f
        : 0.07f + GetAttackDuration(comboStep) + 0.15f;
        Track(PlayerAction.Melee, recovery, 0,
            isAirAttack ? .28f : .07f + GetAttackDuration(comboStep));
        // Lưu hồ sơ vào bộ nhớ AI chung trước khi báo cho quái trong Scene hiện tại.
        // Các quái ở Scene sau cũng sẽ dùng được thống kê này.
        MonsterLearningDirector.RecordPlayerAttack(transform, comboStep, isAirAttack);
        CombatAction?.Invoke(TaotiePlayerAction.Melee);

        attackRoutine = StartCoroutine(
            AttackRoutine()
        );
    }

    IEnumerator AttackRoutine()
    {
        isAttacking = true;

        // =====================================================
        // AIR ATTACK
        // =====================================================

        if (isAirAttack)
        {
            anim.SetTrigger("AirAttack");

            rb.linearVelocity = new Vector2(
                facing * 6f,
                2f
            );

            yield return new WaitForSeconds(0.28f);

            DealDamage();

            yield return new WaitForSeconds(0.18f);
        }

        // =====================================================
        // GROUND COMBO
        // =====================================================

        else
        {
            anim.SetInteger("Combo", comboStep);
            anim.SetTrigger("Attack");

            yield return new WaitForSeconds(0.07f);

            DealDamage();

            yield return new WaitForSeconds(
                GetAttackDuration(comboStep)
            );
        }

        EndAttack();

        // combo buffer
        if (inputBuffered)
        {
            inputBuffered = false;
            StartAttack();
        }
    }

    void EndAttack()
    {
        isAttacking = false;
        isAirAttack = false;
    }

    float GetAttackDuration(int step)
    {
        switch (step)
        {
            case 1:
                return 0.15f;

            case 2:
                return 0.20f;

            case 3:
                return 0.28f;
        }

        return 0.15f;
    }

    void DealDamage()
    {
        if (hitBox == null)
            return;

        Collider2D[] hits = Physics2D.OverlapBoxAll(
            hitBox.bounds.center,
            hitBox.bounds.size,
            0,
            enemyLayer
        );

        // Khi một nhát trúng nhiều boss, chỉ báo một lần cho boss còn sống gần nhất.
        // Không thay đổi danh sách đối tượng chịu sát thương hay thứ tự xử lý đòn.
        Transform closest = null;
        float previousHP = 0f;
        float bestDistance = float.PositiveInfinity;
        void RecordHit(Transform victim, float before, float after)
        {
            if (after <= 0 || after >= before) return;
            float distance = ((Vector2)(victim.position - transform.position)).sqrMagnitude;
            if (distance >= bestDistance) return;
            closest = victim;
            previousHP = before;
            bestDistance = distance;
        }

        // Mỗi nhát chỉ trừ máu một lần trên mỗi Thanh Xà, dù chạm cả cổ và thân.
        System.Collections.Generic.HashSet<JadeSerpentHealth> serpents = null;
        System.Collections.Generic.HashSet<SerpentGuardianAI> guardians = null;
        var newMonsters = new System.Collections.Generic.HashSet<MonoBehaviour>();
        foreach (Collider2D hit in hits)
        {
            var wolf = hit.GetComponentInParent<FrostGame.Enemies.FrostWolfController>();
            if (wolf)
            {
                if (newMonsters.Add(wolf))
                {
                    float before = wolf.CurrentHealth;
                    wolf.ReceiveDamage(new FrostGame.Enemies.DamagePacket(GetDamage(), 0,
                        FrostGame.Enemies.ElementType.None, transform.position, gameObject,
                        knockback: isAirAttack || comboStep == 3 ? 4f : 0f));
                    RecordHit(wolf.transform, before, wolf.CurrentHealth);
                }
                continue;
            }
            var hound = hit.GetComponentInParent<AbyssHoundHealth>();
            if (hound)
            {
                if (newMonsters.Add(hound))
                {
                    float before = hound.Current;
                    hound.TakeHit(new HoundHit(GetDamage(), transform.position,
                        isAirAttack || comboStep == 3 ? 4f : 0f));
                    RecordHit(hound.transform, before, hound.Current);
                }
                continue;
            }
            var guardian = hit.GetComponentInParent<SerpentGuardianAI>();
            if (guardian)
            {
                guardians ??= new System.Collections.Generic.HashSet<SerpentGuardianAI>();
                if (guardians.Add(guardian))
                    guardian.ReceiveHit(new CombatHit(GetDamage(), transform.position,
                        isAirAttack || comboStep == 3 ? 4f : 0f));
                continue;
            }
            var serpent = hit.GetComponentInParent<JadeSerpentHealth>();
            if (serpent)
            {
                serpents ??= new System.Collections.Generic.HashSet<JadeSerpentHealth>();
                if (serpents.Add(serpent))
                    serpent.TakeDamage(GetDamage(), transform.position, isAirAttack || comboStep == 3);
                continue;
            }

            EnemyHealth enemy = hit.GetComponent<EnemyHealth>();
            int damage = GetDamage();
            if (enemy != null)
            {
                enemy.TakeDamage(damage);
                if (!isAirAttack && comboStep == 2) enemy.ApplyFreeze(1.2f);
                if (!isAirAttack && comboStep == 3) enemy.ApplyShock(0.35f);
            }
            else
            {
                // Mỗi Taotie chỉ có collider thân nằm trên layer Enemy.
                if (hit.TryGetComponent<TaotieHealth>(out var taotie))
                {
                    int before = taotie.HP;
                    taotie.ReceivePlayerHit(damage, comboStep, isAirAttack, transform.position, hitBox);
                    RecordHit(taotie.transform, before, taotie.HP);
                    continue;
                }
                // Dengshe dùng Bridge mới để đồng bộ HP, phản ứng và AI với Animator.
                DengsheAnimatorBridge dengshe = hit.GetComponentInParent<DengsheAnimatorBridge>();
                if (dengshe != null)
                {
                    float before = dengshe.Hp;
                    dengshe.ReceivePlayerAttack(damage, comboStep, isAirAttack);
                    RecordHit(dengshe.transform, before, dengshe.Hp);
                    Debug.Log("Hit Dengshe: " + damage);
                    continue;
                }

                KunPengHealth kunPeng = hit.GetComponent<KunPengHealth>();
                if (kunPeng == null) continue;
                int kunPengBefore = kunPeng.CurrentHealth;
                kunPeng.TakeDamage(damage, comboStep, isAirAttack);
                RecordHit(kunPeng.transform, kunPengBefore, kunPeng.CurrentHealth);
                if (!isAirAttack && comboStep == 2) kunPeng.ApplyFreeze(1.2f);
                if (!isAirAttack && comboStep == 3) kunPeng.ApplyShock(0.35f);
            }

            Debug.Log("Hit Enemy: " + damage);
        }
        if (closest) BossHitConfirmed?.Invoke(closest, previousHP);
    }
    int GetDamage()
    {
        if (isAirAttack)
            return airAttackDamage;

        switch (comboStep)
        {
            case 1:
                return combo1Damage;

            case 2:
                return combo2Damage;

            case 3:
                return combo3Damage;
        }

        return combo1Damage;
    }

    // =========================================================
    // COMBO RESET
    // =========================================================

    void HandleComboReset()
    {
        if (comboStep == 0)
            return;

        comboResetTimer -= Time.deltaTime;

        if (comboResetTimer <= 0)
        {
            comboStep = 0;
        }
    }

    // =========================================================
    // ANIMATION
    // =========================================================

    void HandleAnimation()
    {
        anim.SetFloat(
            "Speed",
            Mathf.Abs(rb.linearVelocity.x)
        );

        anim.SetFloat(
            "YVelocity",
            rb.linearVelocity.y
        );

        anim.SetBool(
            "IsGrounded",
            isGrounded
        );
    }

    // =========================================================
    // GROUND CHECK
    // =========================================================

    void GroundCheck()
    {
        isGrounded =
            Physics2D.OverlapCircle(
                groundCheck.position,
                groundRadius,
                groundLayer
            );
    }

    // =========================================================
    // GIZMOS
    // =========================================================

    void OnDrawGizmosSelected()
    {
        if (hitBox == null)
            return;

        Gizmos.color = Color.red;

        Gizmos.DrawWireCube(
            hitBox.bounds.center,
            hitBox.bounds.size
        );
    }
}


