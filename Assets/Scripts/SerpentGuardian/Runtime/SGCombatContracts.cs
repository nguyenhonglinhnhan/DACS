using UnityEngine;

namespace SG
{
    public enum ActionId { Idle=1, Move, Attack, SweepAttack, HeavyAttack, ComboAttack, Defense, Parry, CounterAttack, Dodge, Hurt, Knockback, Die, Spawn, Skill, SpecialAttack }
    public enum PlayerHabit { Melee, Ranged, Dodge, Block, Jump }
    public enum HitResult { Miss, Hit, Blocked, Parried, Evaded, Killed }
    public struct CombatHit
    {
        public float damage, knockback;
        public Vector2 origin;
        public bool unblockable, ranged;
        public CombatHit(float damage, Vector2 origin, float knockback=0, bool unblockable=false, bool ranged=false)
        { this.damage=damage; this.origin=origin; this.knockback=knockback; this.unblockable=unblockable; this.ranged=ranged; }
    }
    public interface ICombatReceiver { HitResult ReceiveHit(CombatHit hit); }
}
