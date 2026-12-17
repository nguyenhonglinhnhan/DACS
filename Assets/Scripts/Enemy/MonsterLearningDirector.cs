using System.Collections.Generic;
using System;
using UnityEngine;

/// <summary>
/// Bộ nhớ hành vi dùng chung cho AI quái. Thống kê được lưu bằng PlayerPrefs,
/// vì vậy vẫn còn khi đổi Scene hoặc đóng rồi mở lại game trên cùng máy.
/// Đây là học theo thống kê luật đơn giản, không phải mô hình machine learning.
/// </summary>
public sealed class MonsterLearningDirector : MonoBehaviour
{
    private const string Prefix = "DACS.MonsterLearning.";
    private static MonsterLearningDirector instance;

    /// <summary>Phát sinh mỗi khi Player bắt đầu một đòn; AI quái đăng ký nhận sự kiện này.</summary>
    public static event Action<Transform, int, bool> PlayerAttackObserved;

    private readonly Queue<float> recentAttackTimes = new Queue<float>();
    [Header("Hồ sơ hành vi Player (runtime)")]
    [SerializeField] private int attacks;
    [SerializeField] private int aerialAttacks;
    [SerializeField] private int heavyComboAttacks;
    [SerializeField] private float aerialRatio;
    [SerializeField] private float heavyComboRatio;
    [SerializeField] private float recentAttacksPerSecond;
    [SerializeField] private string learnedStyle = "Chưa đủ dữ liệu";
    private int unsavedEvents;

    public static int Attacks => EnsureInstance().attacks;
    public static float AerialRatio => Ratio(EnsureInstance().aerialAttacks, Attacks);
    public static float HeavyComboRatio => Ratio(EnsureInstance().heavyComboAttacks, Attacks);
    public static float AttacksPerSecond => EnsureInstance().GetRecentRate();
    public static bool PrefersAerial => Attacks >= 4 && AerialRatio >= 0.45f;
    public static bool PrefersHeavyCombo => Attacks >= 4 && HeavyComboRatio >= 0.4f;
    public static bool IsAggressive => AttacksPerSecond >= 0.8f || (Attacks >= 6 && HeavyComboRatio >= 0.5f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateBeforeFirstScene()
    {
        EnsureInstance();
    }

    private static MonsterLearningDirector EnsureInstance()
    {
        if (instance) return instance;

        // Khôi phục reference nếu domain reload đã xóa biến static nhưng object sống sót.
        instance = FindFirstObjectByType<MonsterLearningDirector>();
        if (instance) return instance;

        var host = new GameObject("MonsterLearningDirector");
        instance = host.AddComponent<MonsterLearningDirector>();
        return instance;
    }

    private void Awake()
    {
        if (instance && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        attacks = PlayerPrefs.GetInt(Prefix + "Attacks", 0);
        aerialAttacks = PlayerPrefs.GetInt(Prefix + "Aerial", 0);
        heavyComboAttacks = PlayerPrefs.GetInt(Prefix + "Heavy", 0);
    }

    /// <summary>Được gọi một lần khi Player bắt đầu mỗi đòn tấn công.</summary>
    public static void RecordPlayerAttack(Transform player, int comboStep, bool isAirAttack)
    {
        if (!player) return;
        var memory = EnsureInstance();
        memory.attacks++;
        if (isAirAttack) memory.aerialAttacks++;
        if (!isAirAttack && comboStep >= 2) memory.heavyComboAttacks++;

        memory.recentAttackTimes.Enqueue(Time.time);
        memory.PruneRecentTimes();
        memory.RefreshInspectorProfile();

        // Tất cả quái đang hoạt động nhận cùng một quan sát thay vì Player phải
        // tìm riêng từng loại AI trong mỗi Scene.
        PlayerAttackObserved?.Invoke(player, comboStep, isAirAttack);

        // Ghi định kỳ để tránh ghi đĩa PlayerPrefs ở mỗi frame/đòn.
        if (++memory.unsavedEvents >= 5) memory.SaveProfile();
    }

    /// <summary>
    /// Quái hỏi nên ưu tiên phản ứng nào. Trả về tên hành vi để từng AI ánh xạ
    /// sang animation/khả năng phù hợp với bộ kỹ năng riêng của nó.
    /// </summary>
    public static string ChooseCounter(float randomValue)
    {
        if (PrefersAerial) return randomValue < 0.7f ? "AntiAir" : "Dodge";
        if (PrefersHeavyCombo) return randomValue < 0.7f ? "Defense" : "Dodge";
        if (IsAggressive) return randomValue < 0.5f ? "Defense" : "Dodge";
        return "Balanced";
    }

    /// <summary>Cho phép nút reset dữ liệu game xóa hồ sơ học nếu sau này cần.</summary>
    public static void ResetProfile()
    {
        PlayerPrefs.DeleteKey(Prefix + "Attacks");
        PlayerPrefs.DeleteKey(Prefix + "Aerial");
        PlayerPrefs.DeleteKey(Prefix + "Heavy");
        PlayerPrefs.Save();
        if (!instance) return;
        instance.attacks = instance.aerialAttacks = instance.heavyComboAttacks = 0;
        instance.recentAttackTimes.Clear();
        instance.unsavedEvents = 0;
        instance.RefreshInspectorProfile();
    }

    private float GetRecentRate()
    {
        PruneRecentTimes();
        return recentAttackTimes.Count / 3f;
    }

    private void PruneRecentTimes()
    {
        while (recentAttackTimes.Count > 0 && Time.time - recentAttackTimes.Peek() > 3f)
            recentAttackTimes.Dequeue();
    }

    private void SaveProfile()
    {
        PlayerPrefs.SetInt(Prefix + "Attacks", attacks);
        PlayerPrefs.SetInt(Prefix + "Aerial", aerialAttacks);
        PlayerPrefs.SetInt(Prefix + "Heavy", heavyComboAttacks);
        PlayerPrefs.Save();
        unsavedEvents = 0;
    }

    private void RefreshInspectorProfile()
    {
        aerialRatio = Ratio(aerialAttacks, attacks);
        heavyComboRatio = Ratio(heavyComboAttacks, attacks);
        recentAttacksPerSecond = GetRecentRate();
        if (attacks < 4) learnedStyle = "Đang học";
        else if (aerialRatio >= 0.45f) learnedStyle = "Ưa đánh trên không";
        else if (heavyComboRatio >= 0.4f) learnedStyle = "Ưa combo nặng";
        else if (recentAttacksPerSecond >= 0.8f) learnedStyle = "Đánh nhanh";
        else learnedStyle = "Lối đánh hỗn hợp";
    }

    private static float Ratio(int part, int total) => total <= 0 ? 0f : part / (float)total;

    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveProfile();
    }

    private void OnApplicationQuit() => SaveProfile();
}
