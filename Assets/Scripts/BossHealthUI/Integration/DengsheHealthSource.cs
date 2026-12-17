using UnityEngine;
namespace SharedBossHUD
{
    public sealed class DengsheHealthSource : BossHealthRangeSource
    {
        [SerializeField] DengsheAnimatorBridge boss;
        [SerializeField] DengsheAI ai;
        void Reset() { boss = GetComponent<DengsheAnimatorBridge>(); ai = GetComponent<DengsheAI>(); }
        public override bool TryRead(out BossHealthSnapshot snapshot)
        {
            snapshot = default;
            if (!boss || !boss.isActiveAndEnabled || !ai || !ai.isActiveAndEnabled || boss.MaxHp <= 0) return false;
            bool near = ai.target && ai.target.gameObject.activeInHierarchy && ai.target.Alive
                && Vector2.Distance(boss.transform.position, ai.target.transform.position) <= ai.detectRange;
            snapshot = new BossHealthSnapshot(BossKind.Dengshe, boss.Hp, boss.MaxHp,
                Encounter(near, boss.Hp), boss.Dead);
            return true;
        }
    }
}
