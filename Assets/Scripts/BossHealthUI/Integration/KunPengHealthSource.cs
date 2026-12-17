using UnityEngine;

namespace SharedBossHUD
{
    // Thanh máu chỉ quan sát KunPeng. HP và trạng thái chết do gameplay quản lý.
    [DisallowMultipleComponent]
    public sealed class KunPengHealthSource : BossHealthRangeSource
    {
        [SerializeField] KunPengHealth health;
        [SerializeField] KunPengAI ai;

        void Reset()
        {
            health = GetComponent<KunPengHealth>();
            ai = GetComponent<KunPengAI>();
        }

        public override bool TryRead(out BossHealthSnapshot snapshot)
        {
            snapshot = default;
            if (!health || !health.isActiveAndEnabled || !ai || !ai.isActiveAndEnabled ||
                health.MaxHealth <= 0) return false;

            // Dùng HP của instance trong scene. Nếu bị đánh trước khi phát hiện
            // Player, thanh máu cũng mở và vẫn hiện khi tạm mất dấu Player.
            int current = health.CurrentHealth;
            int maximum = health.MaxHealth;
            snapshot = new BossHealthSnapshot(BossKind.KunPeng, current, maximum,
                Encounter(ai.IsAlerted, current), health.IsDead || ai.IsDead);
            return true;
        }
    }
}
