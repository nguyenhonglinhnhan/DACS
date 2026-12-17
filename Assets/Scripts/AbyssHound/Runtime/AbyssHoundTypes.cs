using UnityEngine;
public enum HoundState { Idle, Walk, Run, BiteAttack, ClawAttack, PounceAttack, BloodRush, Howl, Dodge, Hurt, Knockback, Die, Spawn, Enrage, Alert, Stun }
public enum HoundVfx { BiteEffect, ClawSlash, BloodRushTrail, HowlWave, EnrageAura, SpawnEffect, DeathEffect }
//public enum PlayerAction { Melee, Ranged, Dodge, Jump, Retreat }
public struct HoundHit {
    public float Damage, Knockback, Stun;
    public Vector2 Origin;
    public HoundHit(float damage, Vector2 origin, float knockback=0, float stun=0) { Damage=damage; Origin=origin; Knockback=knockback; Stun=stun; }
}
public interface IHoundDamageable { bool IsAlive {get;} bool TakeHit(HoundHit hit); }
