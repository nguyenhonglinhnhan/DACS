using UnityEngine;
namespace SharedBossHUD
{
    // Cầu nối tùy chọn cho Boss khác và kiểm thử không cần AI/Animator.
    // Giá trị phải lấy từ gameplay nếu dùng thật; đây KHÔNG phải Health gameplay.
    public class BossHealthRelay : BossHealthSource
    {
        [SerializeField] BossKind kind;
        [SerializeField, Min(1)] float maximum = 1000;
        [SerializeField, Min(0)] float current = 1000;
        [SerializeField] bool inEncounter, dead;
        public override bool TryRead(out BossHealthSnapshot snapshot)
        {
            snapshot = new BossHealthSnapshot(kind, current, maximum, inEncounter, dead);
            return snapshot.Valid;
        }
        public void SetKind(BossKind value) { kind = value; }
        public void SetHealth(float hp, float max)
        {
            if (max <= 0 || float.IsNaN(max) || float.IsInfinity(max)
                || float.IsNaN(hp) || float.IsInfinity(hp)) return;
            maximum = max; current = Mathf.Clamp(hp, 0, max); dead = current <= 0;
        }
        public void SetRatio(float ratio) { SetHealth(ratio * maximum, maximum); }
        [ContextMenu("Demo/Begin Encounter")]
        public void BeginEncounter() { if (!dead && current > 0) inEncounter = true; }
        [ContextMenu("Demo/End Encounter")]
        public void EndEncounter() { inEncounter = false; }
        [ContextMenu("Demo/Reset HP and hide")]
        public void ResetDemo() { SetHealth(maximum, maximum); inEncounter = false; }
        [ContextMenu("Demo/Damage 25 percent")]
        public void DemoDamage() { if (inEncounter && !dead) SetHealth(current - maximum * .25f, maximum); }
        [ContextMenu("Demo/Heal 20 percent")]
        public void DemoHeal() { if (inEncounter && !dead) SetHealth(current + maximum * .2f, maximum); }
        [ContextMenu("Demo/Kill")]
        public void MarkDead() { SetHealth(0, maximum); }
    }
}
