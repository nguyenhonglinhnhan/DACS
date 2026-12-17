using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;
public class PlayerController : MonoBehaviour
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

    
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();

        // Khởi tạo Input System
        inputActions = new PlayerInputActions();

        rb.gravityScale = gravityScale;

        currentHealth = maxHealth;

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

        dashTimer = dashDuration;
        dashCooldownTimer = dashCooldown;

        rb.gravityScale = 0;

        float dir =
            move != 0
            ? Mathf.Sign(move)
            : facing;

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

        // Lưu hồ sơ vào bộ nhớ AI chung trước khi báo cho quái trong Scene hiện tại.
        // Các quái ở Scene sau cũng sẽ dùng được thống kê này.
        MonsterLearningDirector.RecordPlayerAttack(transform, comboStep, isAirAttack);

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

        foreach (Collider2D hit in hits)
        {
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
                DengsheHealth dengshe = hit.GetComponent<DengsheHealth>();
                if (dengshe != null)
                {
                    dengshe.TakeDamage(damage, comboStep, isAirAttack, transform.position);
                    if (!isAirAttack && comboStep == 2) dengshe.ApplyFreeze(1.2f);
                    if (!isAirAttack && comboStep == 3) dengshe.ApplyShock(0.35f);
                    Debug.Log("Hit Dengshe: " + damage);
                    continue;
                }

                ThaoThietHealth thaoThiet = hit.GetComponent<ThaoThietHealth>();
                if (thaoThiet != null)
                {
                    thaoThiet.TakeDamage(damage, comboStep, isAirAttack);
                    if (!isAirAttack && comboStep == 2) thaoThiet.ApplyFreeze(1.2f);
                    if (!isAirAttack && comboStep == 3) thaoThiet.ApplyShock(0.35f);
                    continue;
                }

                KunPengHealth kunPeng = hit.GetComponent<KunPengHealth>();
                if (kunPeng == null) continue;
                kunPeng.TakeDamage(damage, comboStep, isAirAttack);
                if (!isAirAttack && comboStep == 2) kunPeng.ApplyFreeze(1.2f);
                if (!isAirAttack && comboStep == 3) kunPeng.ApplyShock(0.35f);
            }

            Debug.Log("Hit Enemy: " + damage);
        }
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
    public class KeyPickup : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (other.GetComponent<PlayerController>() == null) return;

        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (gm != null)
            gm.GameWin();

        Destroy(gameObject);
    }
}

}
