using System.Collections.Generic;
using UnityEngine;

//public enum PlayerAction { Melee, Ranged, Dodge, Block, Heal, Jump }
public enum PlayerAction { Melee, Ranged, Dodge, Block, Heal, Jump, Retreat }
// =========================================================
// DỮ LIỆU LƯU RA JSON (dễ đọc: có tên hành động + phần trăm + tóm tắt)
// =========================================================
[System.Serializable]
public class PlayerActionEntry
{
    public string action;   // tên enum, dùng để đọc lại (Melee, Dodge...)
    public string label;    // tên tiếng Việt, chỉ để người đọc
    public float weight;    // trọng số sau decay (dùng để đọc lại)
    public float percent;   // % trên tổng, chỉ để người đọc
}

[System.Serializable]
public class PlayerSequenceEntry
{
    public string from;       // hành động trước
    public string to;         // hành động ngay sau đó
    public string label;      // mô tả tiếng Việt, chỉ để người đọc
    public float weight;
    public float percent;     // % trong tổng các lần sau "from"
}

[System.Serializable]
public class PlayerModelSaveData
{
    public int version = 2;
    public string[] summary;                 // tóm tắt tiếng Việt (bỏ qua khi đọc lại)
    public PlayerActionEntry[] actions;      // tần suất từng hành động
    public PlayerSequenceEntry[] sequences;  // "sau A thì hay làm B"
    public float dodgeLeft, dodgeRight, avgDistance;
}

/// <summary>
/// "Bộ nhớ" của boss về lối đánh người chơi.
/// Gồm: tần suất hành động, chuỗi hành động (bigram), hướng né, khoảng cách hay đứng.
/// Dữ liệu cũ giảm trọng số dần (decay) để boss thích nghi khi người chơi đổi lối đánh.
/// </summary>
public class PlayerModel
{
    const float Decay = 0.95f;      // mỗi lần ghi nhận, dữ liệu cũ còn 95%
    const int MinSamples = 3;       // ít hơn số này thì chưa dự đoán theo chuỗi
    const int SaveVersion = 2;
    public float SampleCount => Sum(freq);

    static readonly PlayerAction[] AllActions =
        (PlayerAction[])System.Enum.GetValues(typeof(PlayerAction));

    readonly Dictionary<PlayerAction, float> freq = new();
    readonly Dictionary<PlayerAction, Dictionary<PlayerAction, float>> transitions = new();

    PlayerAction? last;
    float lastTime;                 // thời điểm hành động gần nhất
    float dodgeLeft, dodgeRight;
    float avgDistance = 3f;

    public void Record(PlayerAction action, float distanceToBoss, int dodgeDir = 0)
    {
        // 1) giảm trọng số dữ liệu cũ
        ApplyDecay(freq);
        foreach (var row in transitions.Values) ApplyDecay(row);
        dodgeLeft *= Decay; dodgeRight *= Decay;

        // 2) ghi tần suất
        Add(freq, action);

        // 3) ghi chuỗi: hành động trước -> hành động này
        if (last.HasValue)
        {
            if (!transitions.TryGetValue(last.Value, out var row))
                transitions[last.Value] = row = new Dictionary<PlayerAction, float>();
            Add(row, action);
        }
        last = action;
        lastTime = Time.time;

        // 4) hướng né và khoảng cách
        if (action == PlayerAction.Dodge)
        {
            if (dodgeDir < 0) dodgeLeft += 1; else if (dodgeDir > 0) dodgeRight += 1;
        }
        avgDistance = Mathf.Lerp(avgDistance, distanceToBoss, 0.2f);
    }

    /// <summary>Dự đoán hành động tiếp theo và xác suất (0..1).</summary>
    public (PlayerAction action, float prob) PredictNext()
    {
        // Ưu tiên dự đoán theo chuỗi nếu đủ dữ liệu
        if (last.HasValue && transitions.TryGetValue(last.Value, out var row) && Sum(row) >= MinSamples)
            return Best(row);
        return Best(freq);
    }

    /// <summary>
    /// Dự đoán theo CHUỖI, chỉ khi hành động gần nhất còn "nóng" (trong maxAge giây) và đủ dữ liệu.
    /// Trả về false nghĩa là chưa có dấu hiệu người chơi sắp ra đòn.
    /// </summary>
    public bool TryPredictSequence(float maxAge, out PlayerAction action, out float prob)
    {
        action = PlayerAction.Melee; prob = 0f;
        if (!last.HasValue || Time.time - lastTime > maxAge) return false;
        if (!transitions.TryGetValue(last.Value, out var row) || Sum(row) < MinSamples) return false;
        (action, prob) = Best(row);
        return true;
    }

    /// <summary>Xác suất người chơi làm hành động này (theo tần suất chung).</summary>
    public float Prob(PlayerAction a)
    {
        float total = Sum(freq);
        return total <= 0 ? 0 : (freq.TryGetValue(a, out var v) ? v / total : 0);
    }

    /// <summary>-1 = hay né trái, +1 = hay né phải, 0 = chưa rõ.</summary>
    public float DodgeBias()
    {
        float t = dodgeLeft + dodgeRight;
        return t < 2 ? 0 : (dodgeRight - dodgeLeft) / t;
    }

    public float AverageDistance => avgDistance;
    public bool HasEnoughData => Sum(freq) >= 5;

    // =============== LƯU / ĐỌC ===============

    /// <summary>Chuyển bộ nhớ hiện tại thành dữ liệu JSON dễ đọc.</summary>
    public PlayerModelSaveData ToSaveData()
    {
        var d = new PlayerModelSaveData { version = SaveVersion };
        var summary = new List<string>();

        // ---- 1) Tần suất từng hành động ----
        float total = Sum(freq);
        var actions = new List<PlayerActionEntry>();
        foreach (var a in AllActions)
        {
            if (!freq.TryGetValue(a, out var w) || w < 0.01f) continue;
            actions.Add(new PlayerActionEntry
            {
                action = a.ToString(),
                label = Label(a),
                weight = R(w),
                percent = total > 0 ? Mathf.Round(w / total * 1000f) / 10f : 0
            });
        }
        actions.Sort((x, y) => y.weight.CompareTo(x.weight)); // nhiều nhất lên đầu
        d.actions = actions.ToArray();

        if (actions.Count > 0)
        {
            var parts = new List<string>();
            foreach (var e in actions) parts.Add($"{e.label} {Mathf.RoundToInt(e.percent)}%");
            summary.Add("Hành động hay dùng: " + string.Join(", ", parts));
        }

        // ---- 2) Chuỗi hành động: sau A thì hay làm B ----
        var sequences = new List<PlayerSequenceEntry>();
        foreach (var from in AllActions)
        {
            if (!transitions.TryGetValue(from, out var row)) continue;
            float rowTotal = Sum(row);
            if (rowTotal < 0.01f) continue;

            var rowEntries = new List<PlayerSequenceEntry>();
            foreach (var to in AllActions)
            {
                if (!row.TryGetValue(to, out var v) || v < 0.01f) continue;
                float pct = Mathf.Round(v / rowTotal * 1000f) / 10f;
                rowEntries.Add(new PlayerSequenceEntry
                {
                    from = from.ToString(),
                    to = to.ToString(),
                    label = $"Sau khi {Label(from)} -> {Label(to)}",
                    weight = R(v),
                    percent = pct
                });
            }
            rowEntries.Sort((x, y) => y.percent.CompareTo(x.percent));
            sequences.AddRange(rowEntries);

            var parts = new List<string>();
            foreach (var e in rowEntries)
                parts.Add($"{Label(System.Enum.Parse<PlayerAction>(e.to))} {Mathf.RoundToInt(e.percent)}%");
            summary.Add($"Sau khi {Label(from)}, thường: " + string.Join(", ", parts));
        }
        d.sequences = sequences.ToArray();

        // ---- 3) Hướng né & khoảng cách ----
        float bias = DodgeBias();
        if (dodgeLeft + dodgeRight >= 2)
            summary.Add(bias < -0.3f ? "Hay lướt sang bên TRÁI"
                      : bias > 0.3f ? "Hay lướt sang bên PHẢI"
                      : "Lướt đều cả hai bên");
        summary.Add($"Khoảng cách trung bình tới boss: {avgDistance:F1}");
        d.summary = summary.ToArray();

        d.dodgeLeft = R(dodgeLeft);
        d.dodgeRight = R(dodgeRight);
        d.avgDistance = R(avgDistance);
        return d;
    }

    /// <summary>Nạp bộ nhớ từ dữ liệu đã lưu. Trả về false nếu dữ liệu không hợp lệ.</summary>
    public bool LoadFrom(PlayerModelSaveData d)
    {
        if (d == null || d.version != SaveVersion || d.actions == null || d.sequences == null)
            return false;

        Clear();

        foreach (var e in d.actions)
        {
            if (e == null || e.weight <= 0) continue;
            if (System.Enum.TryParse<PlayerAction>(e.action, out var a))
                freq[a] = e.weight;
        }

        foreach (var s in d.sequences)
        {
            if (s == null || s.weight <= 0) continue;
            if (!System.Enum.TryParse<PlayerAction>(s.from, out var from)) continue;
            if (!System.Enum.TryParse<PlayerAction>(s.to, out var to)) continue;

            if (!transitions.TryGetValue(from, out var row))
                transitions[from] = row = new Dictionary<PlayerAction, float>();
            row[to] = s.weight;
        }

        dodgeLeft = d.dodgeLeft;
        dodgeRight = d.dodgeRight;
        avgDistance = d.avgDistance;
        return true;
    }

    /// <summary>Xóa toàn bộ bộ nhớ (boss quên hết).</summary>
    public void Clear()
    {
        freq.Clear();
        transitions.Clear();
        last = null;
        dodgeLeft = dodgeRight = 0;
        avgDistance = 3f;
    }

    // ---------- helper ----------
    static string Label(PlayerAction a)
    {
        switch (a)
        {
            case PlayerAction.Melee: return "Chém";
            case PlayerAction.Ranged: return "Bắn xa";
            case PlayerAction.Dodge: return "Lướt";
            case PlayerAction.Block: return "Đỡ";
            case PlayerAction.Heal: return "Hồi máu";
            case PlayerAction.Jump: return "Nhảy";
        }
        return a.ToString();
    }

    static float R(float v) { return Mathf.Round(v * 1000f) / 1000f; }

    static void ApplyDecay(Dictionary<PlayerAction, float> d)
    {
        var keys = new List<PlayerAction>(d.Keys);
        foreach (var k in keys)
        {
            d[k] *= Decay;
            if (d[k] < 0.001f) d[k] = 0f;   // số quá nhỏ thì coi như 0
        }
    }
    static void Add(Dictionary<PlayerAction, float> d, PlayerAction a)
    {
        d[a] = (d.TryGetValue(a, out var v) ? v : 0) + 1f;
    }
    static float Sum(Dictionary<PlayerAction, float> d)
    {
        float s = 0; foreach (var v in d.Values) s += v; return s;
    }
    static (PlayerAction, float) Best(Dictionary<PlayerAction, float> d)
    {
        float total = Sum(d);
        PlayerAction best = PlayerAction.Melee; float bestV = -1;
        foreach (var kv in d) if (kv.Value > bestV) { best = kv.Key; bestV = kv.Value; }
        return (best, total <= 0 ? 0 : bestV / total);
    }
}