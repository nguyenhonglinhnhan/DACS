using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Animator))]
public class DengsheAnimatorBridge : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] RuntimeAnimatorController redController;
    [SerializeField] Transform facing;
    [SerializeField] DengsheFxBank fx;
    [SerializeField] DengsheCombat combat;
    [SerializeField, Min(1)] float maxHp = 1000;
    [SerializeField, Range(.01f, 1)] float enrageRatio = .3f;
    [SerializeField, Min(.1f)] float stunSeconds = 1.2f;
    [SerializeField, Range(0, 1)] float defenseDamageFactor = .25f;
    [SerializeField] UnityEvent<int> onHit = new UnityEvent<int>();
    [SerializeField] UnityEvent<float> onHpChanged = new UnityEvent<float>();
    [SerializeField] UnityEvent onDeath = new UnityEvent();
    public float Hp { get; private set; }
    public float MaxHp => maxHp;
    public bool Busy { get; private set; }
    public bool Enraged { get; private set; }
    public bool Dead { get; private set; }
    public bool Airborne { get; private set; }
    public int ActiveAction { get; private set; }
    public int Direction => facing && facing.localScale.x < 0 ? 1 : -1;
    bool pendingRed, entered;
    float stunUntil, requestAt;
    void Awake()
    {
        if (!animator) animator = GetComponent<Animator>();
        Hp = Mathf.Max(1, maxHp);
        if (!animator.runtimeAnimatorController || !redController || !facing || !fx || !combat)
        { Debug.LogError("Dengshe: missing Animator/Red/Facing/Fx/Combat", this); enabled = false; return; }
        animator.SetInteger("Request", 0);
        foreach (var n in new[]{"Airborne","Moving","Stunned","Dead","Enraged"}) animator.SetBool(n, false);
    }
    public void SetMoving(bool value)
    { if (enabled && !Dead && !Busy) animator.SetBool("Moving", Airborne && value); }
    public bool RequestAction(int id)
    {
        if (!Application.isPlaying || !enabled || Dead || Busy || pendingRed || id < 4 || id > 16) return false;
        if ((id == 4 && Airborne) || (id == 5 && !Airborne)) return false;
        if (id == 16 && (Enraged || Hp > maxHp * enrageRatio)) return false;
        if (!Enraged && Hp <= maxHp * enrageRatio && id != 16) return false;
        Busy = true; ActiveAction = id; entered = false; requestAt = Time.time;
        animator.SetBool("Moving", false);
        if (id == 4 || id == 5) { Airborne = id == 4; animator.SetBool("Airborne", Airborne); }
        if (id == 15) animator.SetBool("Stunned", true);
        animator.SetInteger("Request", id);
        return true;
    }
    public void OnActionEnter(int id)
    {
        if (Dead || ActiveAction != id) return;
        entered = true; animator.SetInteger("Request", 0);
        if (id == 15) stunUntil = Time.time + stunSeconds;
    }
    public void OnActionExit(int id)
    {
        if (Dead || ActiveAction != id) return;
        if (id == 6) { var s = facing.localScale; s.x = -s.x; facing.localScale = s; }
        if (id == 16) pendingRed = true;
        animator.SetBool("Stunned", false);
        fx.ClearHeld(); Busy = false; ActiveAction = 0; entered = false;
    }
    void Update()
    {
        if (Dead) return;
        if (ActiveAction == 15 && entered && Time.time >= stunUntil) animator.SetBool("Stunned", false);
        if (Busy && !entered && Time.time - requestAt > 1.5f)
        {
            Debug.LogError("Dengshe: action did not enter. Check Request transition and StateMachineBehaviour: " + ActiveAction, this);
            animator.SetInteger("Request", 0); animator.SetBool("Stunned", false);
            Busy = false; ActiveAction = 0; fx.ClearHeld();
        }
        if (!Busy && !pendingRed && !Enraged && Hp <= maxHp * enrageRatio) RequestAction(16);
    }
    void LateUpdate()
    {
        if (!pendingRed || Dead) return;
        pendingRed = false; Enraged = true;
        animator.runtimeAnimatorController = redController;
        animator.SetBool("Enraged", true);
    }
    public void ApplyDamage(float amount) { ReceiveDamage(amount, 0); }
    // reaction: 0/11 = Hurt; 14 = Knockback; 15 = Stun. Busy actions are not interrupted except Death.
    public bool ReceiveDamage(float amount, int reaction = 11)
    {
        if (!Application.isPlaying || !enabled || Dead || amount <= 0 || ActiveAction == 13 || ActiveAction == 16 || pendingRed) return false;
        DengsheAI behavior = GetComponent<DengsheAI>();
        if (ActiveAction == 12 || (behavior && behavior.IsEmergencyDefending)) amount *= defenseDamageFactor;
        Hp = Mathf.Max(0, Hp - amount);
        onHpChanged.Invoke(Hp / maxHp);
        if (Hp <= 0)
        {
            Dead = true; Busy = false; pendingRed = false; ActiveAction = 0; entered = false;
            animator.SetInteger("Request", 0); animator.SetBool("Dead", true);
            animator.SetBool("Moving", false); animator.SetBool("Stunned", false);
            fx.ClearAll(); onDeath.Invoke(); return true;
        }
        if (!Busy)
        {
            if (!Enraged && Hp <= maxHp * enrageRatio) RequestAction(16);
            else RequestAction(reaction == 14 || reaction == 15 ? reaction : 11);
        }
        return true;
    }
    public void AE_Fx(int id) { if (!Dead && entered && ActiveAction >= 7 && ActiveAction <= 10) fx.Spawn(id, Enraged, ActiveAction == 7 && id == 23); }
    public void AE_Hit(int id)
    { if (!Dead && entered && ActiveAction == id && (id == 7 || id == 9 || id == 10)) { combat.Strike(id, Enraged); onHit.Invoke(id); } }
    public void AE_TailHit()
    { if (!Dead && entered && ActiveAction == 9) { fx.ClearWarning(); fx.Spawn(20, Enraged); fx.Spawn(23, Enraged); AE_Hit(9); } }
    public void AE_StopBreath() { if (fx) fx.ClearBreath(); }
    /// <summary>Áp dụng một đòn Player và báo AI đếm hit để chọn thủ hoặc bay né.</summary>
    public bool ReceivePlayerAttack(float amount, int comboStep, bool isAirAttack)
    {
        int reaction = isAirAttack || comboStep >= 3 ? 14 : comboStep >= 2 ? 15 : 11;
        bool received = ReceiveDamage(amount, reaction);
        if (received) GetComponent<DengsheAI>()?.RegisterPlayerHit();
        return received;
    }

    /// <summary>Hồi một phần lượng máu thiếu; AI chỉ gọi khi HP không quá 30%.</summary>
    public void HealMissingFraction(float fraction)
    {
        if (Dead || fraction <= 0) return;
        float missing = Mathf.Max(0, maxHp - Hp);
        Hp = Mathf.Min(maxHp, Hp + missing * Mathf.Clamp01(fraction));
        onHpChanged.Invoke(Hp / maxHp);
    }

    [ContextMenu("Test/Takeoff")] void TestTakeoff() { RequestAction(4); }
    [ContextMenu("Test/Turn")] void TestTurn() { RequestAction(6); }
    [ContextMenu("Test/Attack")] void TestAttack() { RequestAction(7); }
    [ContextMenu("Test/WingSlash")] void TestWing() { RequestAction(8); }
    [ContextMenu("Test/TailWhip")] void TestTail() { RequestAction(9); }
    [ContextMenu("Test/EnergyBreath")] void TestBreath() { RequestAction(10); }
    [ContextMenu("Test/Defense")] void TestDefense() { RequestAction(12); }
    [ContextMenu("Test/Dodge")] void TestDodge() { RequestAction(13); }
    [ContextMenu("Test/Knockback")] void TestKnockback() { RequestAction(14); }
    [ContextMenu("Test/Stun")] void TestStun() { RequestAction(15); }
    [ContextMenu("Test/Damage 100")] void TestDamage() { ApplyDamage(100); }
    [ContextMenu("Test/Enrage threshold")] void TestEnrage() { ApplyDamage(Mathf.Max(0, Hp - maxHp * enrageRatio)); }
    [ContextMenu("Test/Kill")] void TestKill() { ApplyDamage(maxHp * 10); }
}
