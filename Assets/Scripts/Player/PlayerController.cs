using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;
using TaotieBoss;
using JadeSerpentGame;
using SG;
using UnityEngine.UI;
using TMPro;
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

    [Header("Air Attack")]
    [Tooltip("Chém trên không có hồi mana như đòn chém thường hay không.")]
    public bool airAttackRestoresMana = false;

    [Tooltip("Lơ lửng khi chém trên không để chạy hết animation.")]
    public bool hoverWhenAirAttack = true;
    [Tooltip("Tốc độ lao ngang nhẹ khi chém trên không (0 = đứng yên hẳn).")]
    public float airAttackLungeSpeed = 2f;

    int comboStep;
    float comboResetTimer;

    bool isAttacking;
    bool inputBuffered;
    bool isAirAttack;
    bool isBlocking;
    bool blockExhausted;

    public bool IsBlocking => isBlocking;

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
    // MANA / BLOCK  (TẤT CẢ LÀ SỐ MANA CỐ ĐỊNH, KHÔNG PHẢI %)
    // =========================================================

    [Header("Mana / Block")]
    public float maxMana = 100f;
    [Tooltip("Lượng mana mất mỗi giây khi giữ block.")]
    public float blockManaCostPerSecond = 10f;
    [Tooltip("Lượng mana tiêu tốn cho Combo 2.")]
    public float combo2ManaCost = 10f;
    [Tooltip("Lượng mana tiêu tốn cho Combo 3.")]
    public float combo3ManaCost = 10f;
    [Tooltip("Lượng mana hồi khi đánh thường.")]
    public float basicAttackManaGain = 10f;
    public bool requireHitToRestoreMana = true;
    [SerializeField] float currentMana;
    public Image manaFillImage;
    public TMP_Text manaText;

    [Header("Strong Ranged Attack")]
    [Tooltip("Lượng mana tiêu tốn cho chiêu xa mạnh.")]
    [UnityEngine.Serialization.FormerlySerializedAs("specialManaCostPercent")]
    public float specialManaCost = 30f;
    public int specialAttackDamage = 40;
    public float specialProjectileSpeed = 12f;
    public float specialProjectileRange = 10f;
    public float specialAttackWindup = 0.2f;
    public Transform specialAttackSpawnPoint;
    bool isSpecialAttacking;

    [Header("Special - Hover (lơ lửng khi chưởng trên không)")]
    [Tooltip("Bật: đang ở trên không mà chưởng thì đứng lơ lửng lúc tung chiêu.")]
    public bool hoverWhenCastInAir = true;
    bool isHovering;

    [Header("Special - Auto Target (chưởng tự tìm quái)")]
    [Tooltip("Bật: chưởng tự quay về phía và bám theo quái gần nhất.")]
    public bool autoTarget = true;
    [Tooltip("Tầm tìm quái. Nên nhỏ hơn hoặc bằng Special Projectile Range.")]
    public float targetRange = 10f;

    bool hasIsBlockingParam;
    bool hasSpecialAttackParam;
    int lastDisplayedMana = -1;
    int lastDisplayedMaxMana = -1;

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

        currentMana = maxMana;
        hasIsBlockingParam = HasAnimatorBoolParameter("IsBlocking");
        hasSpecialAttackParam = HasAnimatorTriggerParameter("SpecialAttack");

        taotieHealthSource = GetComponent<PlayerHealth>();
        foreach (var body in GetComponents<Collider2D>())
            if (!body.isTrigger) { taotieHurtbox = body; break; }


        if (hitBox != null)
            hitBoxLocalPos = hitBox.transform.localPosition;
        ResolveManaUIReferences();
        UpdateManaUI();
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

        // Nếu chỉnh maxMana lúc đang chạy thì currentMana không vượt quá maxMana
        currentMana = Mathf.Min(currentMana, maxMana);

        if (Time.time < kunPengFreezeUntil)
        {
            move = 0f;
            jump = false;
            dash = false;
        }
        if (Time.time >= kunPengSlowUntil) kunPengSlowMultiplier = 1f;

        GroundCheck();
        HandleBlock();
        ReadInput();
        HandleSpecialAttackInput();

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

        if (!jump && Keyboard.current != null)
        {
            jump = Keyboard.current.spaceKey.wasPressedThisFrame ||
                   Keyboard.current.wKey.wasPressedThisFrame ||
                   Keyboard.current.upArrowKey.wasPressedThisFrame;
        }

        // =====================================================
        // DASH
        // =====================================================

        dash =
            inputActions.Player.Dash.triggered;

        // =====================================================
        // ATTACK
        // =====================================================

        bool attackPressed = inputActions.Player.Attack.triggered;
        if (!attackPressed && Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame)
            attackPressed = true;
        if (!attackPressed && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            attackPressed = true;

        if (attackPressed)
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

    // Giữ phím L để đỡ; tiêu một lượng mana cố định mỗi giây.
    void HandleBlock()
    {
        if (Time.timeScale <= 0f)
            return;

        bool blockPressed = Keyboard.current != null && Keyboard.current.lKey.isPressed;

        if (!blockPressed)
            blockExhausted = false;

        isBlocking = blockPressed && !blockExhausted && currentMana > 0f;

        if (isBlocking)
        {
            currentMana -= blockManaCostPerSecond * Time.deltaTime;
            if (currentMana <= 0f)
            {
                currentMana = 0f;
                isBlocking = false;
                blockExhausted = true;
            }
        }

        currentMana = Mathf.Clamp(currentMana, 0f, maxMana);

        if (anim != null && hasIsBlockingParam)
            anim.SetBool("IsBlocking", isBlocking && !isAttacking && !isDashing);

        UpdateManaUI();
    }

    float GetComboManaCost(int step)
    {
        switch (step)
        {
            case 2:
                return combo2ManaCost;

            case 3:
                return combo3ManaCost;
        }

        return 0f;
    }

    bool TrySpendMana(float amount)
    {
        if (amount <= 0f)
            return true;

        if (currentMana < amount)
            return false;

        currentMana = Mathf.Clamp(currentMana - amount, 0f, maxMana);
        UpdateManaUI();
        return true;
    }

    void RestoreMana(float amount)
    {
        if (amount <= 0f)
            return;

        currentMana = Mathf.Clamp(currentMana + amount, 0f, maxMana);
        UpdateManaUI();
    }

    // =========================================================
    // SPECIAL ATTACK (CHƯỞNG)
    // =========================================================

    void HandleSpecialAttackInput()
    {
        if (Keyboard.current != null && Keyboard.current.uKey.wasPressedThisFrame)
            UseStrongRangedAttack();
    }
    // Lấy transform gốc của quái/boss từ collider, nhận đủ các loại như DealDamage().
    Transform GetEnemyRoot(Collider2D h)
    {
        var wolf = h.GetComponentInParent<FrostGame.Enemies.FrostWolfController>();
        if (wolf) return wolf.transform;

        var hound = h.GetComponentInParent<AbyssHoundHealth>();
        if (hound) return hound.transform;

        var guardian = h.GetComponentInParent<SerpentGuardianAI>();
        if (guardian) return guardian.transform;

        var serpent = h.GetComponentInParent<JadeSerpentHealth>();
        if (serpent) return serpent.transform;

        var enemy = h.GetComponentInParent<EnemyHealth>();
        if (enemy) return enemy.transform;

        var taotie = h.GetComponentInParent<TaotieHealth>();
        if (taotie) return taotie.transform;

        var dengshe = h.GetComponentInParent<DengsheAnimatorBridge>();
        if (dengshe) return dengshe.transform;

        var kunPeng = h.GetComponentInParent<KunPengHealth>();
        if (kunPeng) return kunPeng.transform;

        return null;
    }

    // Tìm quái gần nhất trong tầm targetRange.
    Transform FindNearestEnemy()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position, targetRange, enemyLayer);

        Transform nearest = null;
        float best = float.MaxValue;

        foreach (Collider2D h in hits)
        {
            Transform root = GetEnemyRoot(h);
            if (root == null) continue;

            float d = ((Vector2)h.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (d < best)
            {
                best = d;
                nearest = root;
            }
        }

        return nearest;
    }
    
    // Quay mặt nhân vật + lật hitbox theo hướng dir (-1 hoặc 1).
    void FaceDirection(float dir)
    {
        facing = dir;
        sr.flipX = facing < 0;

        if (hitBox != null)
        {
            Vector3 pos = hitBox.transform.localPosition;
            pos.x = Mathf.Abs(hitBoxLocalPos.x) * facing;
            hitBox.transform.localPosition = pos;
        }
    }

    // Có thể gọi trực tiếp từ Button UI trong Inspector.
    public void UseStrongRangedAttack()
    {
        if (Time.timeScale <= 0f || isDead || isAttacking || isDashing || isSpecialAttacking)
            return;

        if (!TrySpendMana(specialManaCost))
        {
            Debug.Log("Không đủ mana để dùng Hỏa Long Ba.");
            return;
        }

        // Tìm mục tiêu; không có thì bắn theo hướng đang nhìn / đang bấm
        Transform target = autoTarget ? FindNearestEnemy() : null;

        float shootDirection;
        if (target != null)
            shootDirection = Mathf.Sign(target.position.x - transform.position.x);
        else
            shootDirection = move != 0f ? Mathf.Sign(move) : facing;

        FaceDirection(shootDirection);

        isSpecialAttacking = true;
        isAttacking = true;

        // Chiêu có trigger riêng để không đụng parameter Combo/Attack thường.
        if (anim != null && hasSpecialAttackParam)
            anim.SetTrigger("SpecialAttack");
        if (anim != null && hasIsBlockingParam)
            anim.SetBool("IsBlocking", false);

        StartCoroutine(StrongestRangedAttackRoutine(shootDirection, target));
    }

    IEnumerator StrongestRangedAttackRoutine(float shootDirection, Transform target)
    {
        // Đang ở trên không -> đứng lơ lửng suốt lúc tung chiêu
        bool castInAir = !isGrounded;
        if (castInAir && hoverWhenCastInAir)
        {
            isHovering = true;
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
        }

        yield return new WaitForSeconds(specialAttackWindup);
        SpawnFireWave(shootDirection, target);

        // Giữ trạng thái đánh trong lúc animation tung chiêu kết thúc.
        yield return new WaitForSeconds(0.35f);

        // Hết lơ lửng -> trả lại trọng lực
        if (isHovering)
        {
            isHovering = false;
            if (!isDashing)
                rb.gravityScale = gravityScale;
        }

        isSpecialAttacking = false;
        isAttacking = false;
        comboStep = 0;
        comboResetTimer = 0f;
        if (anim != null && hasSpecialAttackParam)
            anim.ResetTrigger("SpecialAttack");

        if (inputBuffered)
        {
            inputBuffered = false;
            StartAttack();
        }
    }

    void SpawnFireWave(float shootDirection, Transform target)
    {
        Vector3 spawnPosition = specialAttackSpawnPoint != null
            ? specialAttackSpawnPoint.position
            : transform.position + new Vector3(shootDirection * 0.7f, 0.15f, 0f);

        RangedMagicProjectile.Spawn(
            spawnPosition, shootDirection,
            specialProjectileSpeed, specialProjectileRange, specialAttackDamage,
            sr, target);
    }

    void ResolveManaUIReferences()
    {
        if (manaFillImage == null)
        {
            foreach (Image img in GetComponentsInChildren<Image>(true))
            {
                if (img.gameObject.name == "Mana Bar Fill")
                {
                    manaFillImage = img;
                    break;
                }
            }
        }

        if (manaText == null)
        {
            foreach (TMP_Text tmp in GetComponentsInChildren<TMP_Text>(true))
            {
                if (tmp.gameObject.name == "Mana Text")
                {
                    manaText = tmp;
                    break;
                }
            }
        }
    }

    bool HasAnimatorBoolParameter(string paramName)
    {
        if (anim == null || anim.runtimeAnimatorController == null)
            return false;

        foreach (AnimatorControllerParameter param in anim.parameters)
        {
            if (param.type == AnimatorControllerParameterType.Bool && param.name == paramName)
                return true;
        }

        return false;
    }

    bool HasAnimatorTriggerParameter(string paramName)
    {
        if (anim == null || anim.runtimeAnimatorController == null)
            return false;

        foreach (AnimatorControllerParameter param in anim.parameters)
        {
            if (param.type == AnimatorControllerParameterType.Trigger && param.name == paramName)
                return true;
        }

        return false;
    }

    void UpdateManaUI()
    {
        float manaRatio = maxMana > 0f ? currentMana / maxMana : 0f;

        if (manaFillImage != null)
            manaFillImage.fillAmount = manaRatio;

        if (manaText != null)
        {
            int displayedMana = Mathf.CeilToInt(currentMana);
            int displayedMaxMana = Mathf.CeilToInt(maxMana);

            if (displayedMana != lastDisplayedMana || displayedMaxMana != lastDisplayedMaxMana)
            {
                manaText.text = $"{displayedMana}/{displayedMaxMana}";
                lastDisplayedMana = displayedMana;
                lastDisplayedMaxMana = displayedMaxMana;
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

        // Đang lơ lửng để chưởng -> đứng im hoàn toàn
        if (isHovering)
            return;

        // Combo / chưởng dưới đất khóa di chuyển.
        // Đánh trên không (chém hoặc chưởng) thì vẫn điều khiển được.
        if (isAttacking && isGrounded && !isAirAttack)
            return;

        rb.linearVelocity = new Vector2(
            move * moveSpeed * kunPengSlowMultiplier,
            rb.linearVelocity.y
        );

        if (move != 0)
            facing = Mathf.Sign(move);

        // Lật sprite + hitbox theo hướng nhân vật
        FaceDirection(facing);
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
        // Không cho nhảy khi đang đánh (tránh coroutine combo mặt đất chạy lúc đang bay),
        // khi bị KunPeng đóng băng hoặc đang bị đẩy lùi.
        if (jump && isGrounded && !isDashing && !isAttacking &&
            Time.time >= kunPengFreezeUntil && Time.time >= kunPengKnockbackUntil)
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
            int nextStep = comboStep + 1;

            if (nextStep > 3)
                nextStep = 1;

            float manaCost = GetComboManaCost(nextStep);
            if (!TrySpendMana(manaCost))
            {
                // Không đủ mana cho Combo 2/3 thì quay về đòn chém thường để hồi mana
                nextStep = 1;
            }

            comboStep = nextStep;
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

        //if (isAirAttack)
        //{
        //    Debug.Log("AIR ATTACK chạy");
        //    anim.SetTrigger("AirAttack");

        //    rb.linearVelocity = new Vector2(
        //        facing * 6f,
        //        2f
        //    );

        //    yield return new WaitForSeconds(0.28f);

        //    DealDamage();

        //    yield return new WaitForSeconds(0.18f);
        //}
        if (isAirAttack)
        {
            anim.SetTrigger("AirAttack");

            if (hoverWhenAirAttack)
            {
                // Lơ lửng: tắt trọng lực, chỉ lao ngang nhẹ
                isHovering = true;
                rb.gravityScale = 0f;
                rb.linearVelocity = new Vector2(facing * airAttackLungeSpeed, 0f);
            }
            else
            {
                rb.linearVelocity = new Vector2(facing * 6f, 2f);
            }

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

    //void EndAttack()
    //{
    //    isAttacking = false;
    //    isAirAttack = false;
    //}
    void EndAttack()
    {
        isAttacking = false;
        isAirAttack = false;

        // Hết đòn trên không -> hết lơ lửng, rơi xuống lại
        if (isHovering)
        {
            isHovering = false;
            if (!isDashing)
                rb.gravityScale = gravityScale;
        }

        if (anim != null)
            anim.ResetTrigger("AirAttack");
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
        bool isBasicSlash = (!isAirAttack && comboStep == 1) || (isAirAttack && airAttackRestoresMana);
        if (isBasicSlash && !requireHitToRestoreMana)
        {
            RestoreMana(basicAttackManaGain);
        }

        if (hitBox == null)
            return;

        Collider2D[] hits = Physics2D.OverlapBoxAll(
            hitBox.bounds.center,
            hitBox.bounds.size,
            0,
            enemyLayer
        );

        // Đánh dấu nhát chém có trúng bất kỳ quái/boss nào (dùng để hồi mana).
        bool hitEnemy = false;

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
                hitEnemy = true;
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
                hitEnemy = true;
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
                hitEnemy = true;
                guardians ??= new System.Collections.Generic.HashSet<SerpentGuardianAI>();
                if (guardians.Add(guardian))
                    guardian.ReceiveHit(new CombatHit(GetDamage(), transform.position,
                        isAirAttack || comboStep == 3 ? 4f : 0f));
                continue;
            }
            var serpent = hit.GetComponentInParent<JadeSerpentHealth>();
            if (serpent)
            {
                hitEnemy = true;
                serpents ??= new System.Collections.Generic.HashSet<JadeSerpentHealth>();
                if (serpents.Add(serpent))
                    serpent.TakeDamage(GetDamage(), transform.position, isAirAttack || comboStep == 3);
                continue;
            }

            // Dùng InParent để hoạt động cả khi collider nằm ở object con.
            // Không "continue" khi enemy == null vì các boss bên dưới (Taotie, Dengshe, KunPeng)
            // được xử lý ở nhánh else.
            EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
            int damage = GetDamage();
            if (enemy != null)
            {
                hitEnemy = true;
                enemy.TakeDamage(damage);
                if (!isAirAttack && comboStep == 2) enemy.ApplyFreeze(1.2f);
                if (!isAirAttack && comboStep == 3) enemy.ApplyShock(0.35f);
            }
            else
            {
                // Mỗi Taotie chỉ có collider thân nằm trên layer Enemy.
                if (hit.TryGetComponent<TaotieHealth>(out var taotie))
                {
                    hitEnemy = true;
                    int before = taotie.HP;
                    taotie.ReceivePlayerHit(damage, comboStep, isAirAttack, transform.position, hitBox);
                    RecordHit(taotie.transform, before, taotie.HP);
                    continue;
                }
                // Dengshe dùng Bridge mới để đồng bộ HP, phản ứng và AI với Animator.
                DengsheAnimatorBridge dengshe = hit.GetComponentInParent<DengsheAnimatorBridge>();
                if (dengshe != null)
                {
                    hitEnemy = true;
                    float before = dengshe.Hp;
                    dengshe.ReceivePlayerAttack(damage, comboStep, isAirAttack);
                    RecordHit(dengshe.transform, before, dengshe.Hp);
                    Debug.Log("Hit Dengshe: " + damage);
                    continue;
                }

                KunPengHealth kunPeng = hit.GetComponent<KunPengHealth>();
                if (kunPeng == null) continue;
                hitEnemy = true;
                int kunPengBefore = kunPeng.CurrentHealth;
                kunPeng.TakeDamage(damage, comboStep, isAirAttack);
                RecordHit(kunPeng.transform, kunPengBefore, kunPeng.CurrentHealth);
                if (!isAirAttack && comboStep == 2) kunPeng.ApplyFreeze(1.2f);
                if (!isAirAttack && comboStep == 3) kunPeng.ApplyShock(0.35f);
            }

            Debug.Log("Hit Enemy: " + damage);
        }

        if (isBasicSlash && requireHitToRestoreMana && hitEnemy)
        {
            RestoreMana(basicAttackManaGain);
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
        if (isAttacking || comboStep == 0)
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
        float r = Mathf.Max(groundRadius, 0.35f);
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, r, groundLayer);
        if (!isGrounded)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(groundCheck.position, r);
            foreach (var h in hits)
            {
                if (h != null && !h.isTrigger && h.gameObject != gameObject && !h.transform.IsChildOf(transform))
                {
                    if (h.CompareTag("Ground") || Mathf.Abs(rb.linearVelocity.y) < 0.05f)
                    {
                        isGrounded = true;
                        break;
                    }
                }
            }
        }
    }

    // =========================================================
    // GIZMOS
    // =========================================================

    void OnDrawGizmosSelected()
    {
        // Vòng tròn tầm tìm quái (màu vàng)
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, targetRange);

        if (hitBox == null)
            return;

        Gizmos.color = Color.red;

        Gizmos.DrawWireCube(
            hitBox.bounds.center,
            hitBox.bounds.size
        );
    }
}