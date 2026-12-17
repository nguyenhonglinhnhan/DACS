using UnityEngine;
namespace SharedBossHUD
{
    public enum BossKind { Dengshe, Taotie, KunPeng }

    // Bản chụp dữ liệu chỉ đọc: UI không được tự trừ HP gameplay.
    public readonly struct BossHealthSnapshot
    {
        public readonly BossKind Kind;
        public readonly float Current, Maximum;
        public readonly bool InEncounter, Dead;
        public BossHealthSnapshot(BossKind kind, float current, float maximum, bool inEncounter, bool dead)
        {
            Kind = kind; Current = current; Maximum = maximum;
            InEncounter = inEncounter; Dead = dead;
        }
        public bool Valid => Maximum > 0 && !float.IsNaN(Maximum) && !float.IsInfinity(Maximum)
            && !float.IsNaN(Current) && !float.IsInfinity(Current);
        public float Ratio => Valid ? Mathf.Clamp01(Current / Maximum) : 0f;
        public bool IsDead => Dead || Current <= 0;
    }

    public abstract class BossHealthSource : MonoBehaviour
    {
        // Trả false khi Boss chưa Awake/Initialize hoặc tham chiếu bị thiếu.
        public abstract bool TryRead(out BossHealthSnapshot snapshot);
    }
}
