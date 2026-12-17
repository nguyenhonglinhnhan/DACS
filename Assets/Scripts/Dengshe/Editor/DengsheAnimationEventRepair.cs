using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Sửa các clip đã được tạo trước khi Builder lưu Animation Events.
/// Các sự kiện này nối thời điểm khung hình với hitbox và VFX của Dengshe.
/// </summary>
public static class DengsheAnimationEventRepair
{
    [MenuItem("Tools/Dengshe/3. Repair animation events")]
    public static void RepairExistingClips()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Thoát Play Mode trước khi sửa Animation Events của Dengshe.");
            return;
        }

        string[] attackNames = { "Attack", "WingSlash", "TailWhip", "EnergyBreath" };
        string[] variants = { "N_", "R_" };
        int repaired = 0;

        foreach (string variant in variants)
        foreach (string attackName in attackNames)
        {
            string path = "Assets/Dengshe/Generated/" + variant + attackName + ".anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!clip)
            {
                Debug.LogError("Không tìm thấy clip Dengshe: " + path);
                continue;
            }

            var events = new List<AnimationEvent>();
            switch (attackName)
            {
                case "Attack":
                    Add(events, clip, 3, "AE_Fx", 18);     // VFX cắn mở đầu.
                    Add(events, clip, 4, "AE_Hit", 7);     // Khung hình cắn trúng.
                    Add(events, clip, 4, "AE_Fx", 23);     // VFX va chạm.
                    break;
                case "WingSlash":
                    // Ba lưỡi cánh bay ra liên tiếp theo từng nhịp của hoạt ảnh.
                    Add(events, clip, 3, "AE_Fx", 19);
                    Add(events, clip, 4, "AE_Fx", 19);
                    Add(events, clip, 5, "AE_Fx", 19);
                    break;
                case "TailWhip":
                    Add(events, clip, 1, "AE_Fx", 24);    // Cảnh báo vùng quét đuôi.
                    Add(events, clip, 5, "AE_TailHit");    // Đuôi chạm mục tiêu.
                    break;
                case "EnergyBreath":
                    Add(events, clip, 1, "AE_Fx", 22);    // Tích tụ năng lượng.
                    Add(events, clip, 4, "AE_Fx", 21);    // Bắt đầu luồng lửa.
                    Add(events, clip, 4, "AE_Hit", 10);
                    Add(events, clip, 6, "AE_Hit", 10);
                    Add(events, clip, 8, "AE_Hit", 10);
                    Add(events, clip, 10, "AE_StopBreath");
                    break;
            }

            // Ghi cả danh sách sự kiện vào asset .anim; clip đỏ cần được sửa riêng.
            AnimationUtility.SetAnimationEvents(clip, events.ToArray());
            EditorUtility.SetDirty(clip);
            repaired++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Dengshe: đã sửa Animation Events cho " + repaired + " clip tấn công (bản thường và Enrage).");
    }

    static void Add(List<AnimationEvent> events, AnimationClip clip, int frame, string function, int argument = 0)
    {
        events.Add(new AnimationEvent
        {
            time = frame / clip.frameRate,
            functionName = function,
            intParameter = argument
        });
    }
}