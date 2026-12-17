using UnityEngine;

/// <summary>Các quyết định mà "bộ não" có thể đưa ra. Cơ thể (AI của từng boss) tự quyết định cách thực hiện.</summary>
public enum LearnedAction { Default, Dodge, Counter, Retreat }

public enum BrainDifficulty { Custom, Easy, Normal, Hard }

/// <summary>
/// BỘ NÃO DÙNG CHUNG cho mọi boss/quái: dự đoán người chơi -> chấm điểm -> chọn hành động.
/// Quy tắc: người chơi đang hở (hồi chiêu) -> Phản đòn; người chơi sắp chém -> Né.
/// </summary>
public class AdaptiveBrain : MonoBehaviour
{
    [Header("Bật/Tắt")]
    [VietLabel("Bật AI thích nghi", "Tắt thì boss chạy AI mặc định, không học theo người chơi (useAdaptiveAI)")]
    public bool useAdaptiveAI = true;
    [VietLabel("Hiện thông tin debug (showDebug)")]
    public bool showDebug = true;

    [Header("Độ khó (chọn Custom để chỉnh tay)")]
    [VietLabel("Độ khó")]
    public BrainDifficulty difficulty = BrainDifficulty.Custom;
    [VietLabel("Chu kỳ suy nghĩ (giây)", "Suy nghĩ định kỳ. Ngoài ra boss còn suy nghĩ ngay khi người chơi vừa có hành động mới")]
    public float thinkInterval = 0.5f;
    [VietLabel("Độ trễ phản ứng (min - max)", "Khoảng chờ ngẫu nhiên trước khi hành động. Nên để nhỏ (0.05 - 0.2) nếu muốn boss né kịp")]
    public Vector2 reactionDelay = new Vector2(0.08f, 0.18f);
    [VietLabel("Tỉ lệ cố ý đoán sai", 0f, 1f, "Càng cao boss càng hay bỏ qua cơ hội né/phản đòn")]
    public float mistakeChance = 0.15f;
    [VietLabel("Ngưỡng tin dự đoán", 0f, 1f, "Xác suất tối thiểu để boss tin vào dự đoán")]
    public float adaptThreshold = 0.4f;
    [VietLabel("Hồi chiêu né (giây)", "Tránh né liên tục")]
    public float dodgeCooldown = 1.5f;
    [VietLabel("Tầm ra quyết định", "Chỉ tính toán khi người chơi trong tầm này")]
    public float decisionRange = 4f;

    [Header("Khả năng của boss này")]
    [VietLabel("Cho phép né")]
    public bool allowDodge = true;
    [VietLabel("Cho phép lùi")]
    public bool allowRetreat = true;
    [VietLabel("Cho phép phản đòn")]
    public bool allowCounter = true;

    [Header("Tính cách (điểm của từng hành động)")]
    [VietLabel("Điểm mặc định (hung hăng)", "Càng cao, boss càng cứ lao vào đánh")]
    public float defaultScore = 20f;
    [VietLabel("Trọng số né", "Càng cao, càng hay né khi đoán người chơi sắp chém")]
    public float dodgeWeight = 90f;
    [VietLabel("Trọng số phản đòn", "Càng cao, càng hay phản đòn lúc người chơi hở")]
    public float counterWeight = 80f;
    [VietLabel("Trọng số lùi", "Càng cao, càng hay lùi khi người chơi đỡ đòn")]
    public float retreatWeight = 40f;
    [VietLabel("Trọng số ép sát", "Càng cao, càng ép sát khi đoán người chơi bắn xa/hồi máu")]
    public float pressureWeight = 60f;

    [Header("Độ tinh ý khi né")]
    [VietLabel("Tầm đe dọa", "Chỉ né khi người chơi gần tới mức đánh trúng được (xem vòng tím)")]
    public float threatRange = 3f;
    [VietLabel("Cửa sổ dự đoán chuỗi (giây)", "Dự đoán theo chuỗi chỉ đáng tin trong khoảng này sau hành động của người chơi")]
    public float sequenceWindow = 1.5f;

    PlayerActionTracker tracker;
    bool warnedNoTracker;
    float sharedRetreatReady, sharedCounterReady;

    /// <summary>One brain per enemy; prefab settings can override the defaults.</summary>
    public static AdaptiveBrain For(Component owner)
    {
        var brain = owner.GetComponent<AdaptiveBrain>();
        if (!brain)
        {
            brain = owner.gameObject.AddComponent<AdaptiveBrain>();
            brain.showDebug = false;
        }
        return brain;
    }

    /// <summary>Call at a safe decision point. The caller validates and executes the action.</summary>
    public LearnedAction EvaluateDecision(Transform target, float distance, float hpRatio,
        float attackRange, bool canDodge, bool canCounter, bool canRetreat)
    {
        if (!isActiveAndEnabled || !useAdaptiveAI || !target || distance > decisionRange)
            return LearnedAction.Default;
        SetTarget(target);
        if (!tracker) return LearnedAction.Default;
        var result = Decide(distance, hpRatio, attackRange,
            canDodge, canCounter && Time.time >= sharedCounterReady,
            canRetreat && Time.time >= sharedRetreatReady);
        if (result == LearnedAction.Dodge)
            dodgeCooldownTimer = Mathf.Max(0f, dodgeCooldown);
        if (result == LearnedAction.Retreat) sharedRetreatReady = Time.time + Mathf.Max(1f, dodgeCooldown);
        if (result == LearnedAction.Counter) sharedCounterReady = Time.time + Mathf.Max(.5f, dodgeCooldown * .5f);
        return result;
    }
    float thinkTimer;
    float dodgeCooldownTimer;
    float lastSeenActionTime;
    bool hasPending;
    LearnedAction pendingAction;
    float reactTimer;
    float playerVelX, lastPlayerX;
    bool wasInZone;
    /// <summary>True khi đã chọn xong và đang chờ độ trễ phản ứng.</summary>
    public bool IsPending => hasPending;
    string logPath;
    /// <summary>Hành động đang chờ (Default nếu không có).</summary>
    public LearnedAction PendingAction => hasPending ? pendingAction : LearnedAction.Default;

    void OnValidate() { ApplyPreset(); }
    void Start()
    {
        if (!showDebug) return;
        string stamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
        logPath = System.IO.Path.Combine(Application.persistentDataPath, $"brain_log_{name}_{stamp}.csv");
        if (!System.IO.File.Exists(logPath))
            System.IO.File.AppendAllText(logPath,
                "time,samples,hasData,meleePct,rangedPct,blockPct,healPct,lastAction," +
                "predicted,prob,bySequence,sDefault,sDodge,sCounter,sRetreat,action,reason\n");
    }
    void LogDecision(LearnedAction best, PlayerAction predicted, float prob, bool bySeq,
                  float sDef, float sDodge, float sCounter, float sRetreat, string reason)
    {
        if (!showDebug) return;
        if (string.IsNullOrEmpty(logPath))
        {
            logPath = System.IO.Path.Combine(Application.persistentDataPath, $"brain_log_{GetInstanceID()}.csv");
            System.IO.File.AppendAllText(logPath, "time,decision\n");
        }
        var m = tracker.Model;
        string line =
            $"{Time.time:F2},{m.SampleCount:F1},{m.HasEnoughData}," +
            $"{m.Prob(PlayerAction.Melee):P0},{m.Prob(PlayerAction.Ranged):P0}," +
            $"{m.Prob(PlayerAction.Block):P0},{m.Prob(PlayerAction.Heal):P0}," +
            $"{tracker.LastAction},{predicted},{prob:P0},{bySeq}," +
            $"{sDef:F0},{sDodge:F0},{sCounter:F0},{sRetreat:F0},{best},\"{reason}\"\n";
        System.IO.File.AppendAllText(logPath, line);
        Debug.Log($"[Brain] {reason} -> {best}");
    }
    void ApplyPreset()
    {
        switch (difficulty)
        {
            case BrainDifficulty.Easy:
                thinkInterval = 1.0f; reactionDelay = new Vector2(0.3f, 0.5f);
                mistakeChance = 0.35f; adaptThreshold = 0.6f; dodgeCooldown = 3f; break;
            case BrainDifficulty.Normal:
                thinkInterval = 0.6f; reactionDelay = new Vector2(0.15f, 0.3f);
                mistakeChance = 0.2f; adaptThreshold = 0.5f; dodgeCooldown = 2f; break;
            case BrainDifficulty.Hard:
                thinkInterval = 0.3f; reactionDelay = new Vector2(0.05f, 0.12f);
                mistakeChance = 0.05f; adaptThreshold = 0.35f; dodgeCooldown = 1f; break;
        }
    }

    void Update()
    {
        if (dodgeCooldownTimer > 0f) dodgeCooldownTimer -= Time.deltaTime;
        if (tracker != null)
        {
            float x = tracker.transform.position.x;
            playerVelX = (x - lastPlayerX) / Mathf.Max(Time.deltaTime, 0.0001f);
            lastPlayerX = x;
        }
    }
    bool PlayerApproaching()
    {
        if (tracker == null || Mathf.Abs(playerVelX) < 0.5f) return false;
        float toBoss = transform.position.x - tracker.transform.position.x;
        return Mathf.Sign(playerVelX) == Mathf.Sign(toBoss);
    }
    /// <summary>Gọi mỗi frame khi boss đang thấy người chơi. Bộ não tự tìm PlayerActionTracker.</summary>
    public void SetTarget(Transform target)
    {
        if (target == null) return;

        var found = target.GetComponentInParent<PlayerActionTracker>();
        if (!found) found = target.GetComponentInChildren<PlayerActionTracker>();
        if (tracker != found)
        {
            tracker = found;
            hasPending = false;
            lastSeenActionTime = 0f;
            playerVelX = 0f;
            if (tracker) lastPlayerX = tracker.transform.position.x;
        }
        if (tracker == null)
        {
            if (tracker == null)
            {
                if (showDebug && !warnedNoTracker)
                {
                    Debug.LogWarning($"[Brain] {name}: Player chưa gắn PlayerActionTracker, AI học sẽ không hoạt động.");
                    warnedNoTracker = true;
                }
                return;
            }
        }
        //if (tracker.boss == null) tracker.boss = transform;
        if (tracker.boss == null ||
    Vector2.Distance(tracker.transform.position, transform.position) <
    Vector2.Distance(tracker.transform.position, tracker.boss.position))
            tracker.boss = transform;
    }

    /// <summary>Hủy quyết định đang chờ (khi boss bị đánh trúng, bị khống chế, bắt đầu đánh...).</summary>
    public void CancelPending() { hasPending = false; }

    /// <summary>
    /// Gọi mỗi frame khi boss đang đuổi theo người chơi.
    /// Trả về Default nếu chưa có gì đặc biệt; trả về Dodge/Counter/Retreat đúng lúc hết độ trễ phản ứng.
    /// </summary>
    public LearnedAction Think(float dist, float hpRatio, float attackRange)
    {
        if (!useAdaptiveAI || tracker == null) return LearnedAction.Default;

        // Đang chờ "phản ứng" (độ trễ như người thật)
        if (hasPending)
        {
            reactTimer -= Time.deltaTime;
            if (reactTimer > 0f) return LearnedAction.Default;

            hasPending = false;

            // Sau độ trễ, tình hình có thể đã đổi -> kiểm tra lại rồi mới làm
            if (!StillValid(pendingAction, dist, attackRange))
            {
                if (showDebug) Debug.Log($"[Brain] {name} | Hủy {pendingAction} vì tình hình đã đổi");
                return LearnedAction.Default;
            }

            if (pendingAction == LearnedAction.Dodge) dodgeCooldownTimer = dodgeCooldown;
            return pendingAction;
        }
        bool inZone = dist <= threatRange;
        bool justEntered = inZone && !wasInZone;     // người chơi vừa bước vào vòng tím
        wasInZone = inZone;

        if (dist > decisionRange) return LearnedAction.Default;

        thinkTimer -= Time.deltaTime;
        bool newPlayerAction = tracker.LastActionTime > lastSeenActionTime;
        if (thinkTimer > 0f && !newPlayerAction && !justEntered) return LearnedAction.Default;

        thinkTimer = thinkInterval;
        lastSeenActionTime = tracker.LastActionTime;

        LearnedAction decided = Decide(dist, hpRatio, attackRange);
        if (decided == LearnedAction.Default) return LearnedAction.Default;

        pendingAction = decided;
        reactTimer = decided == LearnedAction.Counter
        ? 0.03f
        : Random.Range(reactionDelay.x, reactionDelay.y);
        hasPending = true;
        return LearnedAction.Default;
    }

    bool StillValid(LearnedAction action, float dist, float attackRange)
    {
        switch (action)
        {
            case LearnedAction.Dodge:
                // Người chơi đã bỏ đi xa, hoặc đã chém xong (đang hở) thì né là vô nghĩa
                return dist <= threatRange * 1.3f && !tracker.IsRecovering;
            case LearnedAction.Counter:
                return dist <= attackRange * 1.5f;
            default:
                return true;
        }
    }

    /// <summary>Chấm điểm các hành động dựa trên tình huống, chọn điểm cao nhất.</summary>
    LearnedAction Decide(float dist, float hpRatio, float attackRange,
        bool canDodge = true, bool canCounter = true, bool canRetreat = true)
    {
        // Thỉnh thoảng cố ý bỏ lỡ cơ hội cho giống người thật
        if (Random.value < mistakeChance) return LearnedAction.Default;
        var model = tracker.Model;
        float meleeProb = 0f;
        bool recovering = tracker.IsRecovering;            // người chơi đang hở
        bool close = dist <= threatRange;                  // người chơi với tới được boss
        bool dodgeReady = allowDodge && canDodge && dodgeCooldownTimer <= 0f;

        // --- Dự đoán (chỉ khi đã có đủ dữ liệu học) ---
        PlayerAction predicted = default;
        float prob = 0f;
        bool imminent = false;
        if (model.HasEnoughData)
        {
            imminent = model.TryPredictSequence(sequenceWindow, out predicted, out prob);
            if (!imminent) (predicted, prob) = model.PredictNext();
        }
        bool trust = prob >= adaptThreshold;

        float sDefault = defaultScore;
        float sDodge = 0f, sCounter = 0f, sRetreat = 0f;

        if (recovering)
        {
            // Người chơi đang hở -> phản đòn (không cần dữ liệu học, chỉ cần đủ gần)
            if (allowCounter && canCounter && dist <= attackRange * 1.5f)
                sCounter = counterWeight;
        }
        else
        {
            // Người chơi chưa hở. Né khi: họ đã vào tầm và hay chém (dựa trên tần suất học được),
            // hoặc theo chuỗi nếu vừa có hành động.
            meleeProb = model.Prob(PlayerAction.Melee);

            // Người chơi có đang hoạt động không? (vừa làm gì đó trong khoảng sequenceWindow giây)
            bool playerActive = Time.time - tracker.LastActionTime <= sequenceWindow;

            bool approaching = PlayerApproaching();
            bool meleeLikely = (trust && imminent && predicted == PlayerAction.Melee)
                               || (model.HasEnoughData
                       && (playerActive || approaching)
                       && meleeProb >= adaptThreshold);

            if (dodgeReady && close && meleeLikely)
                sDodge = dodgeWeight * Mathf.Lerp(0.7f, 1f, Mathf.Max(prob, meleeProb));

            // Hay đỡ đòn -> lùi lại chờ
            if (allowRetreat && canRetreat && trust && predicted == PlayerAction.Block)
                sRetreat = retreatWeight * prob;
        }

        // Hay bắn xa -> ép sát. Hay hồi máu -> dồn dập tấn công.
        if (trust && predicted == PlayerAction.Ranged) sDefault += pressureWeight * prob;
        if (trust && predicted == PlayerAction.Heal) sDefault += pressureWeight * 0.8f;

        // Máu thấp -> thận trọng hơn
        if (hpRatio < 0.3f)
        {
            if (allowRetreat && canRetreat && !recovering && close) sRetreat += 20f;
            if (sDodge > 0f) sDodge += 15f;
        }

        // Chút ngẫu nhiên để khó đoán (chỉ cộng cho hành động đang khả dụng)
        sDefault += Random.Range(0f, 10f);
        if (sDodge > 0f) sDodge += Random.Range(0f, 10f);
        if (sCounter > 0f) sCounter += Random.Range(0f, 10f);
        if (sRetreat > 0f) sRetreat += Random.Range(0f, 10f);

        LearnedAction best = LearnedAction.Default; float bestScore = sDefault;
        if (sDodge > bestScore) { best = LearnedAction.Dodge; bestScore = sDodge; }
        if (sCounter > bestScore) { best = LearnedAction.Counter; bestScore = sCounter; }
        if (sRetreat > bestScore) { best = LearnedAction.Retreat; bestScore = sRetreat; }

        //if (showDebug)
        //    Debug.Log($"[Brain] {name} | {predicted} ({prob:P0}) seq={imminent} trust={trust} close={close} hở={recovering} " +
        //              $"| Mặc định={sDefault:F0} Né={sDodge:F0} Phản đòn={sCounter:F0} Lùi={sRetreat:F0} -> {best}");
        string reason = best switch
        {
            LearnedAction.Counter => "LUẬT CỨNG: người chơi đang hở (không dùng dữ liệu học)",
            LearnedAction.Dodge when imminent && trust && predicted == PlayerAction.Melee
                => $"HỌC (chuỗi): sau {tracker.LastAction} thường là Chém {prob:P0}",
            LearnedAction.Dodge
                => $"HỌC (tần suất): người chơi hay Chém {meleeProb:P0} >= ngưỡng {adaptThreshold:P0}",
            LearnedAction.Retreat
                => $"HỌC: người chơi hay Đỡ ({prob:P0})",
            _ when sDefault > 20f + 10f
                => $"HỌC: đoán {predicted} ({prob:P0}) nên ép sát",
            _ when close && !recovering && meleeProb < adaptThreshold
                => $"KHÔNG NÉ dù vào vòng: người chơi ít chém ({meleeProb:P0} < ngưỡng {adaptThreshold:P0})",
            _ => "Mặc định"
        };
        LogDecision(best, predicted, prob, imminent, sDefault, sDodge, sCounter, sRetreat, reason);
        return best;
    }

    /// <summary>Người chơi vừa chém trong vòng 'within' giây không?</summary>
    public bool PlayerJustAttacked(float within)
    {
        return tracker != null
            && tracker.LastActionTime > 0f
            && tracker.LastAction == PlayerAction.Melee
            && Time.time - tracker.LastActionTime <= within;
    }

    [ContextMenu("DEBUG: kiểm tra AI học")]
    void DebugInfo()
    {
        Debug.Log($"[Brain] {name} | useAdaptiveAI={useAdaptiveAI} | tracker={(tracker != null)} | pending={hasPending}");
        if (tracker == null) return;
        var (a, p) = tracker.Model.PredictNext();
        Debug.Log($"[Brain] {name} | HasEnoughData={tracker.Model.HasEnoughData} | dự đoán={a} ({p:P0}) | dodgeCooldown còn {dodgeCooldownTimer:F1}s");
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, decisionRange);

        Gizmos.color = Color.magenta; // vùng nguy hiểm: người chơi vào đây mới đáng né
        Gizmos.DrawWireSphere(transform.position, threatRange);
    }
}