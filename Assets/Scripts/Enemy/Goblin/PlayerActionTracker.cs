using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Gắn vào Player. Script điều khiển Player gọi Record(...) mỗi khi người chơi làm gì đó.
/// Ví dụ trong PlayerController:
///     tracker.Record(PlayerAction.Melee, recoveryTime: 0.4f);
///     tracker.Record(PlayerAction.Dodge, dodgeDir: -1);   // né trái
///
/// Dữ liệu được lưu ra file JSON để boss nhớ người chơi qua các lần chơi sau.
/// </summary>
public class PlayerActionTracker : MonoBehaviour
{
    [Header("Tham chiếu")]
    public Transform boss;                    // kéo Boss vào đây

    [Header("Lưu dữ liệu")]
    public bool useSaveFile = true;           // tắt đi nếu muốn boss học lại từ đầu mỗi lần
    public string profileName = "default";    // đổi tên nếu có nhiều người chơi
    public float autoSaveInterval = 30f;      // tự lưu mỗi 30 giây (0 = không tự lưu)

    [Header("Debug")]
    public bool showDebug = true;

    public PlayerModel Model { get; } = new PlayerModel();

    float recoveryFrom;     // lúc đòn đánh xong (hết khung gây sát thương)
    float recoveryUntil;// lúc người chơi hết bị khóa

    public bool IsSwinging => Time.time < recoveryFrom;
    /// <summary>Người chơi đang hồi chiêu = sơ hở để boss phản đòn.</summary>
    public bool IsRecovering => Time.time >= recoveryFrom && Time.time < recoveryUntil;

    float autoSaveTimer;
    bool dirty;                               // có dữ liệu mới chưa lưu

    public float LastActionTime { get; private set; }
    public PlayerAction LastAction { get; private set; }

    

    /// <summary>Đường dẫn file lưu, ví dụ .../player_model_default.json</summary>
    public string SavePath =>
        Path.Combine(Application.persistentDataPath, $"player_model_{profileName}.json");

    // =============== VÒNG ĐỜI ===============
    void Awake()
    {
        if (useSaveFile) Load();
    }

    void Update()
    {
        if (!useSaveFile || autoSaveInterval <= 0 || !dirty) return;
        autoSaveTimer += Time.unscaledDeltaTime;
        if (autoSaveTimer >= autoSaveInterval) Save();
    }

    // Lưu khi load scene khác / hủy Player
    void OnDestroy() { if (useSaveFile && dirty) Save(); }

    // Lưu khi tắt game
    void OnApplicationQuit() { if (useSaveFile && dirty) Save(); }

    // Lưu khi app bị tạm dừng (mobile / chuyển cửa sổ)
    void OnApplicationPause(bool paused) { if (paused && useSaveFile && dirty) Save(); }

    // =============== GHI NHẬN HÀNH ĐỘNG ===============
    public void Record(PlayerAction action, float recoveryTime = 0f, int dodgeDir = 0,float activeTime = 0.1f)
    {
        if (showDebug) Debug.Log($"[Tracker] Ghi nhận: {action}");
        float dist = boss ? Vector2.Distance(transform.position, boss.position) : 3f;
        Model.Record(action, dist, dodgeDir);
        LastAction = action;
        LastActionTime = Time.time;
        // if (recoveryTime > 0) recoveryUntil = Time.time + recoveryTime;
        if (recoveryTime > 0)
        {
            recoveryFrom = Time.time + activeTime;
            recoveryUntil = Time.time + recoveryTime;
        }
        dirty = true;
    }

    // =============== LƯU / ĐỌC JSON ===============
    public void Save()
    {
        try
        {
            string json = JsonUtility.ToJson(Model.ToSaveData(), true);
            File.WriteAllText(SavePath, json);
            dirty = false;
            autoSaveTimer = 0;
            Debug.Log($"[Tracker] Đã lưu: {SavePath}");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Tracker] Lưu thất bại: {e.Message}");
        }
    }

    public void Load()
    {
        try
        {
            if (!File.Exists(SavePath)) return;   // lần chơi đầu tiên, chưa có file

            string json = File.ReadAllText(SavePath);
            var data = JsonUtility.FromJson<PlayerModelSaveData>(json);

            if (Model.LoadFrom(data))
                Debug.Log($"[Tracker] Đã đọc dữ liệu cũ: {SavePath}");
            else
                Debug.LogWarning("[Tracker] File lưu không hợp lệ, boss sẽ học lại từ đầu.");
        }
        catch (Exception e)
        {
            // File hỏng cũng không làm crash game
            Debug.LogWarning($"[Tracker] Đọc thất bại: {e.Message}");
            Model.Clear();
        }
    }

    /// <summary>Xóa bộ nhớ và file lưu (boss quên người chơi). Có thể gắn vào nút trong menu.</summary>
    [ContextMenu("Reset dữ liệu đã học")]
    public void ResetSavedData()
    {
        Model.Clear();
        dirty = false;
        try { if (File.Exists(SavePath)) File.Delete(SavePath); }
        catch (Exception e) { Debug.LogWarning($"[Tracker] Xóa file thất bại: {e.Message}"); }
        Debug.Log("[Tracker] Đã reset dữ liệu.");
    }

    /// <summary>Bấm chuột phải vào component trong Inspector để mở thư mục chứa file lưu.</summary>
    [ContextMenu("Mở thư mục lưu")]
    void OpenSaveFolder() { Application.OpenURL(Application.persistentDataPath); }
    //[ContextMenu("TEST: ghi 10 hành động rồi lưu")]
    //void TestSave()
    //{
    //    for (int i = 0; i < 10; i++) Record(PlayerAction.Melee, 0.3f);
    //    Save();
    //}
    void OnGUI()
    {
        if (!showDebug) return;
        var (a, p) = Model.PredictNext();
        GUI.Label(new Rect(10, 10, 400, 25), $"Đủ dữ liệu: {Model.HasEnoughData}");
        GUI.Label(new Rect(10, 30, 400, 25), $"Dự đoán tiếp theo: {a} ({p:P0})");
        GUI.Label(new Rect(10, 50, 400, 25), $"Đang hồi chiêu: {IsRecovering}");
        GUI.Label(new Rect(10, 70, 400, 25), $"Thiên hướng né (-1 trái, +1 phải): {Model.DodgeBias():F2}");
    }
}