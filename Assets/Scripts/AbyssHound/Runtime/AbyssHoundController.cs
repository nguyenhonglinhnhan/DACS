using System.Collections.Generic;
using UnityEngine;
[DisallowMultipleComponent]
[RequireComponent(typeof(AbyssHoundHealth), typeof(AbyssHoundMovement), typeof(AbyssHoundAnimation))]
[RequireComponent(typeof(AbyssHoundDetection), typeof(AbyssHoundCombat), typeof(AbyssHoundAI))]
[RequireComponent(typeof(AbyssHoundAdaptiveAI), typeof(AbyssHoundAnimationEvents))]
public sealed class AbyssHoundController : MonoBehaviour
{
    public AbyssHoundStats stats;
    public EnemyHealthBar healthBar;
    public bool Engaged => hasAlert && IsAlive;
    public AbyssHoundVFX vfx;
    public AbyssHoundAudio audioPlayer;
    public AbyssHoundLoot loot;
    public bool despawnOnDeath = true;
    public float deathFadeSeconds = .8f, loseTargetDelay = 2;
    public HoundState State => fsm.Current;
    public bool IsAlive => health && health.IsAlive;
    public bool Enraged { get; private set; }
    readonly AbyssHoundStateMachine fsm = new AbyssHoundStateMachine();
    readonly Dictionary<HoundState, float> cooldowns = new Dictionary<HoundState, float>();
    AbyssHoundHealth health;
    AbyssHoundMovement move;
    AbyssHoundDetection detection;
    AbyssHoundCombat combat;
    AbyssHoundAI ai;
    AbyssHoundAdaptiveAI adaptive;
    AbyssHoundAnimation animationPlayer;
    SpriteRenderer sr;
    Transform target;
    Vector3 home;
    float lastSeen, patrolWait, nextAttack, nextDecision;
    float stateSpeed = 1f, stunTime, knockX;
    int patrolDir = 1;
    bool started, hasAlert, enrageUsed, dashActive, pouncing, deathVfxPlayed;
    Color originalColor;
    float DamageFactor => Enraged ? stats.enrageDamage : 1f;
    float SpeedFactor => Enraged ? stats.enrageSpeed : 1f;
    static bool Attack(HoundState s) => s == HoundState.BiteAttack || s == HoundState.ClawAttack || s == HoundState.PounceAttack || s == HoundState.BloodRush;

    // Cache the local components; no shared enemy state.
    void Awake()
    {
        health = GetComponent<AbyssHoundHealth>();
        move = GetComponent<AbyssHoundMovement>();
        detection = GetComponent<AbyssHoundDetection>();
        combat = GetComponent<AbyssHoundCombat>();
        ai = GetComponent<AbyssHoundAI>();
        adaptive = GetComponent<AbyssHoundAdaptiveAI>();
        animationPlayer = GetComponent<AbyssHoundAnimation>();
        sr = GetComponent<SpriteRenderer>();
        originalColor = sr.color;
        if (!vfx) vfx = GetComponent<AbyssHoundVFX>();
        if (!audioPlayer) audioPlayer = GetComponent<AbyssHoundAudio>();
        if (!loot) loot = GetComponent<AbyssHoundLoot>();
    }

    // Subscribe once, validate configuration and initialize this enemy.
    void Start()
    {
        if (!stats)
        {
            Debug.LogError("Assign AbyssHoundStats", this);
            enabled = false;
            return;
        }
        health.Changed += OnHealth;
        health.Hit += OnHit;
        health.Died += OnDeath;
        started = true;
        ResetForSpawn();
    }

    // Reactivate from a pool after the first Start.
    void OnEnable()
    {
        if (started) ResetForSpawn();
    }

    // Stop movement, remove immunity and clean up looping effects.
    void OnDisable()
    {
        if (health) health.Invulnerable = false;
        if (move && started) move.Stop();
        if (vfx)
        {
            vfx.StopAura();
            vfx.StopTrail();
        }
    }

    // Unsubscribe to avoid stale event handlers.
    void OnDestroy()
    {
        if (health)
        {
            health.Changed -= OnHealth;
            health.Hit -= OnHit;
            health.Died -= OnDeath;
        }
    }

    // Reset all per-life state; caller positions the object before respawning.
    public void ResetForSpawn()
    {
        if (!stats) return;
        home = transform.position;
        target = null;
        hasAlert = false;
        Enraged = enrageUsed = deathVfxPlayed = false;
        cooldowns.Clear();
        patrolDir = 1;
        patrolWait = nextAttack = nextDecision = lastSeen = 0;
        stunTime = stats.stunDuration;
        sr.color = originalColor;
        move.ResetMotion();
        if (loot) loot.ResetLoot();
        if (vfx)
        {
            vfx.StopAura();
            vfx.StopTrail();
        }
        health.ResetHealth(stats.maxHP);
        if (healthBar) healthBar.ResetHealth(health.Current, health.Maximum);
        Enter(HoundState.Spawn);
    }

    // Forward the health event to the shared UI.
    void OnHealth(float current, float max)
    {
        if (healthBar) healthBar.SetHealth(current, max);
    }

    // Choose reaction to an accepted non-lethal hit.
    void OnHit(HoundHit hit)
    {
        if (!isActiveAndEnabled || !started || !IsAlive) return;
        var t = detection.Find(stats.loseRange, stats.verticalRange);
        if (t) RememberTarget(t);
        if (State == HoundState.Spawn) return;
        if (hit.Stun > 0)
        {
            stunTime = hit.Stun;
            Enter(HoundState.Stun);
        }
        else if (hit.Knockback > 0)
        {
            float dx = transform.position.x - hit.Origin.x;
            knockX = (Mathf.Abs(dx) < .01f ? -move.Facing : Mathf.Sign(dx)) * hit.Knockback;
            Enter(HoundState.Knockback);
        }
        else Enter(HoundState.Hurt);
    }

    // Switch to death on a lethal hit.
    void OnDeath(HoundHit hit)
    {
        if (started && isActiveAndEnabled) Enter(HoundState.Die);
    }

    // Remember only a target found by this enemy.
    void RememberTarget(Transform t)
    {
        if (!IsAlive || !t) return;
        target = t;
        hasAlert = true;
        lastSeen = Time.time;
        if (healthBar) healthBar.SetVisible(true);
    }

    // Read base cooldown from the stats asset.
    float Cooldown(HoundState s)
    {
        switch (s)
        {
            case HoundState.BiteAttack:
                return stats.biteCooldown;
            case HoundState.ClawAttack:
                return stats.clawCooldown;
            case HoundState.PounceAttack:
                return stats.pounceCooldown;
            case HoundState.BloodRush:
                return stats.dashCooldown;
            case HoundState.Howl:
                return stats.howlCooldown;
            case HoundState.Dodge:
                return stats.dodgeCooldown;
            default:
                return 0;
        }
    }

    // Check the global attack gate, individual cooldown and dodge safety.
    bool Ready(HoundState s) => Time.time >= nextAttack && (!cooldowns.TryGetValue(s, out float until) || Time.time >= until) && (s != HoundState.Dodge || move.Safe(-move.Facing));

    // Central transition: clean up the previous action and start the next.
    void Enter(HoundState s)
    {
        dashActive = pouncing = false;
        health.Invulnerable = false;
        if (vfx) vfx.StopTrail();
        move.Stop();
        fsm.Enter(s);
        stateSpeed = Enraged && Attack(s) ? stats.enrageAttackSpeed : 1;
        animationPlayer.Play(s, stateSpeed);
        if (Attack(s))
        {
            combat.BeginAttack();
        }
        float cd = Cooldown(s);
        if (cd > 0)
        {
            cooldowns[s] = Time.time + cd * (Enraged ? stats.enrageCooldown : 1);
            nextAttack = Time.time + stats.attackGap;
        }
        if (s == HoundState.Spawn)
        {
            health.Invulnerable = true;
            PlayVfx(HoundVfx.SpawnEffect, Vector3.zero, true);
            if (audioPlayer) audioPlayer.Play(audioPlayer.spawn);
        }
        if (s == HoundState.Knockback)
        {
            move.Launch(knockX, 2.2f);
            if (audioPlayer) audioPlayer.Play(audioPlayer.hurt);
        }
        if (s == HoundState.Hurt && audioPlayer) audioPlayer.Play(audioPlayer.hurt);
        if (s == HoundState.Die)
        {
            if (vfx) vfx.StopAura();
            
            if (audioPlayer) audioPlayer.Play(audioPlayer.death);
        }
    }

    // Avoid restarting the same looping animation every physics tick.
    void Free(HoundState s)
    {
        if (State != s) Enter(s);
    }

    // Advance the FSM in physics time and route the current state.
    void FixedUpdate()
    {
        if (!started) return;
        fsm.Tick(Time.fixedDeltaTime * stateSpeed);
        if (State == HoundState.Die)
        {
            TickDeath();
            return;
        }
        if (!IsAlive)
        {
            Enter(HoundState.Die);
            return;
        }
        if (!fsm.IsFree)
        {
            TickAction();
            return;
        }
        if (!enrageUsed && health.Ratio <= stats.enrageThreshold && move.Grounded)
        {
            Enter(HoundState.Enrage);
            return;
        }
        var seen = detection.Find(hasAlert ? stats.loseRange : stats.detectRange, stats.verticalRange);
        if (seen)
        {
            bool fresh = !hasAlert;
            RememberTarget(seen);
            if (fresh)
            {
                move.Face(target.position.x - transform.position.x);
                Enter(HoundState.Alert);
                return;
            }
        }
        else if (hasAlert && (!target || Time.time - lastSeen > loseTargetDelay || Vector2.Distance(target.position, transform.position) > stats.loseRange))
        {
            target = null;
            hasAlert = false;
            if (healthBar) healthBar.SetVisible(false);
            
        }
        if (hasAlert && target)
        {
            Chase(seen != null);
            return;
        }
        Patrol();
    }

    // Choose a solo action or approach the target.
    void Chase(bool visible)
    {
        float dx = target.position.x - transform.position.x;
        move.Face(dx);
        float d = Mathf.Abs(dx);
        if (visible && Time.time >= nextDecision)
        {
            nextDecision = Time.time + .18f;
            var response = AdaptiveBrain.For(this).EvaluateDecision(target,d,health.Ratio,stats.biteRange,
                Ready(HoundState.Dodge) && move.Grounded,Ready(HoundState.BiteAttack) && d<=stats.biteRange,false);
            if(response==LearnedAction.Dodge){Enter(HoundState.Dodge);return;}
            if(response==LearnedAction.Counter){Enter(HoundState.BiteAttack);return;}
            var choice = ai.Choose(d, move.Grounded, move.Safe(move.Facing), stats, adaptive, Ready);
            if (choice != HoundState.Run)
            {
                Enter(choice);
                return;
            }
        }
        if (d <= stats.biteRange * .85f || !move.Safe(move.Facing))
        {
            Free(HoundState.Idle);
            move.Stop();
        }
        else
        {
            Free(HoundState.Run);
            move.Move(move.Facing * stats.runSpeed * SpeedFactor);
        }
    }

    // Walk around the spawn position, pausing before reversing.
    void Patrol()
    {
        if (Time.time < patrolWait)
        {
            Free(HoundState.Idle);
            move.Stop();
            return;
        }
        float offset = transform.position.x - home.x;
        if ((offset >= stats.patrolRange && patrolDir > 0) || (offset <= -stats.patrolRange && patrolDir < 0) || !move.Safe(patrolDir))
        {
            patrolDir *= -1;
            patrolWait = Time.time + stats.patrolPause;
            Free(HoundState.Idle);
            move.Stop();
            return;
        }
        move.Face(patrolDir);
        Free(HoundState.Walk);
        move.Move(patrolDir * stats.walkSpeed);
    }

    // Detect a one-based frame boundary in the current physics tick.
    bool At(int frame) => fsm.Reached(AbyssHoundAnimation.FrameTime(State, frame));

    // Check whether a frame boundary has already passed.
    bool AtOrAfter(int frame) => fsm.Elapsed >= AbyssHoundAnimation.FrameTime(State, frame);

    // Play a visual effect if the optional VFX module exists.
    void PlayVfx(HoundVfx kind, Vector3 offset, bool follow = false)
    {
        if (vfx) vfx.Play(kind, move.Facing, offset, follow);
    }

    // Delegate damage and per-attack hit deduplication to Combat.
    void Strike(float reach, float damage, float force = 0)
    {
        combat.Strike(move.Facing, reach, damage * DamageFactor, force);
    }

    // Run animation-timed actions, without damage from Animation Events.
    void TickAction()
    {
        switch (State)
        {
            case HoundState.BiteAttack:
                if (At(5))
                {
                    Strike(stats.biteRange, stats.biteDamage);
                    PlayVfx(HoundVfx.BiteEffect, new Vector3(move.Facing * .9f, .75f));
                    if (audioPlayer) audioPlayer.Play(audioPlayer.attack);
                }
                break;
            case HoundState.ClawAttack:
                if (At(5))
                {
                    Strike(stats.clawRange, stats.clawDamage, 1);
                    PlayVfx(HoundVfx.ClawSlash, new Vector3(move.Facing * 1.1f, .7f));
                    if (audioPlayer) audioPlayer.Play(audioPlayer.attack);
                }
                break;
            case HoundState.PounceAttack:
                if (At(3))
                {
                    pouncing = true;
                    move.Launch(move.Facing * stats.pounceSpeed * SpeedFactor, stats.pounceLift);
                }
                if (pouncing && At(6))
                {
                    Strike(stats.clawRange, stats.pounceDamage, 2);
                    PlayVfx(HoundVfx.ClawSlash, new Vector3(move.Facing * 1.1f, .7f));
                    if (audioPlayer) audioPlayer.Play(audioPlayer.attack);
                }
                if (pouncing && AtOrAfter(6) && move.Grounded)
                {
                    move.Stop();
                    pouncing = false;
                }
                break;
            case HoundState.BloodRush:
                if (At(5))
                {
                    dashActive = true;
                    PlayVfx(HoundVfx.BloodRushTrail, new Vector3(0, .6f), true);
                    if (audioPlayer) audioPlayer.Play(audioPlayer.attack);
                }
                if (dashActive)
                {
                    if (AtOrAfter(9) || !move.Safe(move.Facing))
                    {
                        dashActive = false;
                        move.Stop();
                        if (vfx) vfx.StopTrail();
                    }
                    else
                    {
                        move.Move(move.Facing * stats.dashSpeed * SpeedFactor);
                        Strike(stats.biteRange, stats.dashDamage, 2);
                    }
                }
                break;
            case HoundState.Howl:
                if (At(4) && audioPlayer) audioPlayer.Play(audioPlayer.howl);
                if (At(5))
                {
                    PlayVfx(HoundVfx.HowlWave, new Vector3(0, .7f));
                }
                break;
            case HoundState.Dodge:
                if (At(3))
                {
                    health.Invulnerable = true;
                    move.Launch(-move.Facing * stats.dodgeSpeed, 2.2f);
                }
                if (At(6))
                {
                    health.Invulnerable = false;
                    move.Stop();
                }
                break;
            case HoundState.Enrage:
                if (At(7) && audioPlayer) audioPlayer.Play(audioPlayer.enrage);
                if (At(8))
                {
                    enrageUsed = Enraged = true;
                    PlayVfx(HoundVfx.EnrageAura, Vector3.zero, true);
                }
                break;
            case HoundState.Knockback:
                if (At(5)) move.Stop();
                break;
            case HoundState.Stun:
                if (fsm.Elapsed >= Mathf.Max(.1f, stunTime)) Enter(HoundState.Idle);
                return;
        }
        if (fsm.Elapsed >= AbyssHoundAnimation.Duration(State))
        {
            if (State == HoundState.PounceAttack && !move.Grounded && fsm.Elapsed < 1.5f) return;
            Enter(HoundState.Idle);
        }
    }

    // Play death VFX and award loot once, then fade and optionally deactivate.
    void TickDeath()
    {
        float duration = AbyssHoundAnimation.Duration(HoundState.Die);
        if (!deathVfxPlayed && AtOrAfter(8))
        {
            deathVfxPlayed = true;
            PlayVfx(HoundVfx.DeathEffect, Vector3.zero);
            if (loot) loot.Drop(stats.experience, stats.gold);
        }
        if (fsm.Elapsed >= duration)
        {
            float t = Mathf.Clamp01((fsm.Elapsed - duration) / Mathf.Max(.01f, deathFadeSeconds));
            Color c = originalColor;
            c.a *= 1 - t;
            sr.color = c;
            if (t >= 1 && despawnOnDeath) gameObject.SetActive(false);
        }
    }
}
