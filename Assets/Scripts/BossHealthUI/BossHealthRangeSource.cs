using UnityEngine;

namespace SharedBossHUD
{
    // Cho phép mất dấu ngắn khi Player nhảy hoặc lướt qua mép vùng phát hiện.
    public abstract class BossHealthRangeSource : BossHealthSource
    {
        [SerializeField] bool autoStart = true;
        [SerializeField, Min(0)] float disengageDelay = .65f;
        bool manual, blocked;
        float previousHp = -1f, visibleUntil = -1f;

        protected bool Encounter(bool near, float hp)
        {
            // Chỉ đòn mới gia hạn giao chiến. HP còn thiếu không giữ HUD mãi.
            bool damaged = hp < previousHp;
            previousHp = hp;
            if (blocked) return false;
            if (manual) return true;
            if (!autoStart) return false;
            if (near || damaged)
            {
                visibleUntil = Time.time + disengageDelay;
                return true;
            }
            return Time.time < visibleUntil;
        }

        public void BeginEncounter() { blocked = false; manual = true; }
        public void EndEncounter() { blocked = true; manual = false; }
        public void ResetEncounter()
        {
            manual = blocked = false;
            previousHp = visibleUntil = -1f;
        }
    }
}
