using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Điều khiển Dengshe theo khoảng cách, Animator và ghi nhớ lối đánh của Player.
/// AI dùng luật thống kê đơn giản từ MonsterLearningDirector, không dùng ML-Agents.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(DengsheAnimatorBridge))]
public class DengsheAI : MonoBehaviour
{
    [Header("Mục tiêu và sân đấu")]
    public DengsheDamageable target;
    public Transform groundPoint;
    public float floorY = 0f;
    public float groundRootY = 1.5f;
    [Min(0f)] public float deathGroundClearance = .74f;
    [Min(.1f)] public float deathFallSpeed = 8f;
    public float flightHeight = 3.2f;
    public float minX = -12f, maxX = 12f, maxY = 8f;

    [Header("Phát hiện và di chuyển")]
    public float speed = 4f, redSpeedMultiplier = 1.25f;
    public float detectRange = 18f, preferredRange = 2.3f;

    [Header("Tầm đánh và hồi chiêu")]
    public float biteRange = 3f, tailRange = 5f, breathRange = 8f, wingRange = 12f;
    [Min(0f)] public float lungeStopDistance = 1.1f;
    public float recovery = .55f, redRecovery = .35f;
    public float wingCooldown = 4f, tailCooldown = 5f, breathCooldown = 7f;

    [Header("Phản ứng trước đòn Player")]
    [Range(0f, 1f)] public float defenseChance = .08f, dodgeChance = .08f;
    public float lungeSpeed = 4f, dodgeSpeed = 5f, knockbackSpeed = 4f;
    public int attacksToLearn = 4, memorySize = 8;
    public float counterCooldown = 1.4f;

    [Header("Phản ứng sau 4 hit thật")]
    [Min(1)] public int hitsToTriggerRecoveryFlight = 4;
    [Min(.1f)] public float emergencyDefenseDuration = 6f;
    [Min(.1f)] public float recoveryFlightDuration = 5f;
    [Range(0f, 1f)] public float healFractionOfMissingHealth = .1f;

    DengsheAnimatorBridge boss;
    Rigidbody2D body;
    readonly Queue<bool> recentAirAttacks = new Queue<bool>();
    float nextDecision, nextWing, nextTail, nextBreath, nextCounterTime;
    float emergencyDefenseUntil, recoveryFlightEndsAt, warningX;
    int lastAction, receivedHitCount;
    Vector2 recoveryHoverPoint;
    bool recoveryFlightPending, recoveryFlightActive, emergencyDefensePending;

    /// <summary>Bridge dùng giá trị này để giữ giảm sát thương suốt cửa sổ phòng thủ.</summary>
    public bool IsEmergencyDefending => Time.time < emergencyDefenseUntil;
    public bool IsRecoveryFlying => recoveryFlightActive;
    public Transform TargetTransform => target && target.Alive ? target.transform : null;

    bool HasTarget => target && target.Alive &&
        Vector2.Distance(body.position, target.transform.position) <= detectRange;

    void Awake()
    {
        boss = GetComponent<DengsheAnimatorBridge>();
        body = GetComponent<Rigidbody2D>();
    }

    void OnEnable() => MonsterLearningDirector.PlayerAttackObserved += ObservePlayerAttack;
    void OnDisable() => MonsterLearningDirector.PlayerAttackObserved -= ObservePlayerAttack;

    void Start()
    {
        // Tự tìm Player để scene không cần kéo target thủ công sau khi thay prefab.
        if (!target || !target.Alive) ResolveTarget();
        if (!groundPoint) groundPoint = transform.Find("GroundPoint");
    }

    void ResolveTarget()
    {
        PlayerHealth health = FindFirstObjectByType<PlayerHealth>();
        if (health)
        {
            target = GetOrAddDamageable(health.gameObject);
            return;
        }
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player) target = GetOrAddDamageable(player.gameObject);
    }

    static DengsheDamageable GetOrAddDamageable(GameObject player)
    {
        DengsheDamageable adapter = player.GetComponent<DengsheDamageable>();
        return adapter ? adapter : player.AddComponent<DengsheDamageable>();
    }

    void Update()
    {
        if (!boss || !boss.enabled) return;

        int action = boss.ActiveAction;
        if (lastAction != 0 && action == 0 && !IsEmergencyDefending && !emergencyDefensePending)
            nextDecision = Time.time + (boss.Enraged ? redRecovery : recovery);
        if (action == 9 && lastAction != 9)
            warningX = body.position.x + boss.Direction * 2f;
        lastAction = action;

        if (groundPoint)
        {
            float x = action == 9 ? warningX : body.position.x + boss.Direction * 1.2f;
            groundPoint.position = new Vector3(x, floorY, groundPoint.position.z);
        }

        if (boss.Dead)
        {
            recoveryFlightPending = recoveryFlightActive = emergencyDefensePending = false;
            return;
        }
        if (!target || !target.gameObject.activeInHierarchy) ResolveTarget();

        if (emergencyDefensePending)
        {
            // Bắt đầu đủ 6 giây thủ từ lúc hoạt ảnh Defense thực sự vào state.
            if (boss.Busy) return;
            if (boss.RequestAction(12))
            {
                emergencyDefensePending = false;
                emergencyDefenseUntil = Time.time + emergencyDefenseDuration;
                nextDecision = Time.time + .35f;
            }
            return;
        }
        if (recoveryFlightActive)
        {
            FinishRecoveryFlightIfReady();
            return;
        }
        if (recoveryFlightPending)
        {
            if (boss.Busy) return;
            if (!boss.Airborne)
            {
                if (Time.time >= nextDecision) boss.RequestAction(4);
                return;
            }
            StartRecoveryFlight();
            return;
        }
        if (IsEmergencyDefending)
        {
            // Lặp hoạt ảnh thủ trong khi hiệu ứng giảm sát thương giữ đủ 6 giây.
            if (!boss.Busy && Time.time >= nextDecision)
            {
                boss.RequestAction(12);
                nextDecision = Time.time + .35f;
            }
            return;
        }

        if (boss.Busy || Time.time < nextDecision) return;
        if (!HasTarget)
        {
            if (boss.Airborne) boss.RequestAction(5);
            return;
        }

        // Đang ở mặt đất thì vẫn chiến đấu tại mặt đất; chỉ nhánh hồi phục/né sau đủ hit mới gọi Takeoff.
        float dx = target.transform.position.x - body.position.x;
        float distance = Mathf.Abs(dx);
        float dy = Mathf.Abs(target.transform.position.y - body.position.y);
        if (distance > .5f && Mathf.Sign(dx) != boss.Direction)
        {
            boss.RequestAction(6);
            return;
        }

        var response=AdaptiveBrain.For(this).EvaluateDecision(target.transform,distance,
            boss.Hp/Mathf.Max(1f,boss.MaxHp),biteRange,true,distance<=biteRange,false);
        if(response==LearnedAction.Dodge && boss.RequestAction(13))return;
        if(response==LearnedAction.Counter && boss.RequestAction(7))return;
        if (distance <= biteRange && Random.value < defenseChance && boss.RequestAction(12)) return;
        if (distance <= biteRange && Random.value < dodgeChance && boss.RequestAction(13)) return;
        if (distance <= tailRange && Time.time >= nextTail && boss.RequestAction(9))
        { nextTail = Time.time + tailCooldown; return; }
        if (distance <= breathRange && dy <= 2f && Time.time >= nextBreath && boss.RequestAction(10))
        { nextBreath = Time.time + breathCooldown; return; }
        if (distance <= wingRange && dy <= 2.5f && Time.time >= nextWing && boss.RequestAction(8))
        { nextWing = Time.time + wingCooldown; return; }
        if (distance <= biteRange && dy <= 2f && boss.RequestAction(7)) return;
        nextDecision = Time.time + .15f;
    }

    void FixedUpdate()
    {
        if (!boss || !body) return;
        Vector2 position = body.position;
        Vector2 goal = position;
        float moveSpeed = speed * (boss.Enraged ? redSpeedMultiplier : 1f);
        int action = boss.ActiveAction;

        if (boss.Dead)
        {
            // Đưa đáy sprite của tư thế chết xuống sàn; groundRootY cao hơn để đặt điểm điều khiển/va chạm.
            float deathRootY = floorY + deathGroundClearance;
            goal.y = deathRootY;
            Move(goal, deathFallSpeed);
            if (Mathf.Abs(body.position.y - deathRootY) < .03f)
            {
                body.linearVelocity = Vector2.zero;
            }
            return;
        }

        if (recoveryFlightActive)
        {
            goal = recoveryHoverPoint;
        }
        else if (IsEmergencyDefending)
        {
            goal = position;
        }
        else if (action == 4)
        {
            goal.y = Mathf.Min(maxY, groundRootY + flightHeight);
        }
        else if (action == 5)
        {
            goal.y = groundRootY;
        }
        else if (action == 7)
        {
            // Lao tới trong hoạt ảnh cắn nhưng dừng trước Player, tránh lướt xuyên qua trước khung hình trúng đòn.
            float forwardDistance = TargetTransform
                ? (TargetTransform.position.x - position.x) * boss.Direction
                : float.PositiveInfinity;
            float remaining = forwardDistance - lungeStopDistance;
            if (remaining > 0f)
                goal.x += boss.Direction * Mathf.Min(lungeSpeed * Time.fixedDeltaTime, remaining);
        }
        else if (action == 13)
        {
            goal.x -= boss.Direction * dodgeSpeed * Time.fixedDeltaTime;
        }
        else if (action == 14)
        {
            goal.x -= boss.Direction * knockbackSpeed * Time.fixedDeltaTime;
        }
        else if (!boss.Busy && boss.Airborne && HasTarget)
        {
            float dx = target.transform.position.x - position.x;
            float distance = Mathf.Abs(dx);
            if (distance > preferredRange + .3f)
                goal.x = target.transform.position.x - boss.Direction * preferredRange;
            else if (distance < 1.5f)
                goal.x = position.x - boss.Direction * 2f;
            goal.y = Mathf.Clamp(target.transform.position.y + 1f, groundRootY + .3f, maxY);
        }
        else if (!boss.Busy && !boss.Airborne && HasTarget)
        {
            // Tiến đến tầm đánh theo phương ngang mà không tự kích hoạt hoạt ảnh Takeoff.
            float dx = target.transform.position.x - position.x;
            float distance = Mathf.Abs(dx);
            if (distance > preferredRange + .3f)
                goal.x = target.transform.position.x - boss.Direction * preferredRange;
            goal.y = groundRootY;
        }
        else if (!boss.Busy && !boss.Airborne)
        {
            goal.y = groundRootY;
        }

        goal.x = Mathf.Clamp(goal.x, minX, maxX);
        goal.y = Mathf.Clamp(goal.y, groundRootY, maxY);
        if (!boss.Busy && !recoveryFlightActive && !IsEmergencyDefending)
            boss.SetMoving((goal - position).sqrMagnitude > .04f);

        float actionSpeed = action == 7 ? lungeSpeed : action == 13 ? dodgeSpeed :
            action == 14 ? knockbackSpeed : moveSpeed;
        Move(goal, actionSpeed);
    }

    void Move(Vector2 goal, float unitsPerSecond)
    {
        body.MovePosition(Vector2.MoveTowards(body.position, goal, unitsPerSecond * Time.fixedDeltaTime));
    }

    void StartRecoveryFlight()
    {
        recoveryFlightPending = false;
        recoveryFlightActive = true;
        recoveryFlightEndsAt = Time.time + recoveryFlightDuration;
        recoveryHoverPoint = body.position;
        receivedHitCount = 0;
    }

    void FinishRecoveryFlightIfReady()
    {
        if (Time.time < recoveryFlightEndsAt || boss.Busy) return;
        // Chỉ hồi 10% lượng HP đang thiếu khi Dengshe còn dưới hoặc bằng 30% HP.
        if (boss.Hp <= boss.MaxHp * .3f)
            boss.HealMissingFraction(healFractionOfMissingHealth);
        recoveryFlightActive = false;
        if (boss.Airborne) boss.RequestAction(5);
    }

    /// <summary>Được Bridge gọi sau mỗi đòn Player thực sự làm Dengshe mất máu.</summary>
    public void RegisterPlayerHit()
    {
        if (boss.Dead || recoveryFlightActive || recoveryFlightPending || emergencyDefensePending || IsEmergencyDefending) return;
        receivedHitCount++;
        if (receivedHitCount < Mathf.Max(1, hitsToTriggerRecoveryFlight)) return;
        receivedHitCount = 0;

        if (Random.value < .5f)
        {
            emergencyDefensePending = true;
        }
        else
        {
            recoveryFlightPending = true;
            if (!boss.Busy && boss.Airborne) StartRecoveryFlight();
        }
    }

    /// <summary>Phân tích xu hướng đánh gần đây và chọn né hoặc thủ trước khi đòn trúng.</summary>
    void ObservePlayerAttack(Transform player, int comboStep, bool isAirAttack)
    {
        if (boss.Dead || !player || (target && target.transform != player) ||
            Mathf.Abs(player.position.x - body.position.x) > detectRange) return;

        if (!target) target = GetOrAddDamageable(player.gameObject);
        recentAirAttacks.Enqueue(isAirAttack);
        while (recentAirAttacks.Count > Mathf.Max(attacksToLearn, memorySize)) recentAirAttacks.Dequeue();
        if ((recentAirAttacks.Count < attacksToLearn && MonsterLearningDirector.Attacks < attacksToLearn) ||
            boss.Busy || Time.time < nextCounterTime) return;

        int aerialCount = 0;
        foreach (bool aerial in recentAirAttacks) if (aerial) aerialCount++;
        float aerialRatio = recentAirAttacks.Count == 0 ? 0f : aerialCount / (float)recentAirAttacks.Count;
        bool oftenAerial = aerialRatio >= .5f || MonsterLearningDirector.PrefersAerial;
        bool heavyCombo = !isAirAttack && comboStep >= 2 && MonsterLearningDirector.PrefersHeavyCombo;
        bool rapidAttacks = MonsterLearningDirector.IsAggressive;
        if (!oftenAerial && !heavyCombo && !rapidAttacks) return;

        nextCounterTime = Time.time + counterCooldown;
        float dx = player.position.x - body.position.x;
        if (Mathf.Abs(dx) > .05f && Mathf.Sign(dx) != boss.Direction)
        {
            boss.RequestAction(6);
            return;
        }
        string learnedResponse = MonsterLearningDirector.ChooseCounter(Random.value);
        bool dodge = oftenAerial || learnedResponse == "Dodge" || learnedResponse == "AntiAir";
        boss.RequestAction(dodge ? 13 : 12);
    }
}
