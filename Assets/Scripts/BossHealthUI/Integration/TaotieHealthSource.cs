using TaotieBoss;
using UnityEngine;

namespace SharedBossHUD
{
    // Đọc HP trực tiếp từ Taotie. Chỉ AI và TaotieHealth được thay đổi máu.
    [DisallowMultipleComponent]
    public sealed class TaotieHealthSource : BossHealthSource
    {
        [SerializeField] TaotieAI boss;

        void Reset() => boss = GetComponent<TaotieAI>();

        public override bool TryRead(out BossHealthSnapshot snapshot)
        {
            snapshot = default;
            if (!boss || !boss.isActiveAndEnabled) return false;

            var health = boss.Health;
            if (!health || health.MaxHP <= 0) return false;

            // Dùng trạng thái giao chiến thật. Khi cuồng nộ, giữ nguyên thanh tím.
            // Vẫn trả về HP = 0 để HUD chạy hết hiệu ứng biến mất sau khi chết.
            snapshot = new BossHealthSnapshot(BossKind.Taotie, health.HP, health.MaxHP,
                health.EncounterActive && boss.HasCombatTarget, health.Dead);
            return true;
        }
    }
}
