using UnityEngine;
namespace SG
{
    [CreateAssetMenu(menuName="Serpent Guardian/Combat Settings")]
    public sealed class SGSettings : ScriptableObject
    {
        [Min(1)]public float maxHealth=600;
        [Min(0)]public float patrolSpeed=1.4f, chaseSpeed=2.5f, retreatSpeed=4.5f;
        [Min(.1f)]public float aggroRange=9, loseRange=12, attackRange=2.6f, skillRange=5.5f, verticalTolerance=1.6f, patrolRadius=3;
        [Min(.05f)]public float thinkInterval=.22f;
        [Range(0,1)]public float blockDamageMultiplier=.25f, exploration=.15f, specialHealthThreshold=.55f;
        [Min(0)]public float attackDamage=28, sweepDamage=24, heavyDamage=45, comboDamage=19, counterDamage=33, skillDamage=38, specialDamage=42;
        [Min(0)]public float heavyCooldown=5, comboCooldown=7, skillCooldown=8, specialCooldown=14, guardCooldown=2.2f, dodgeCooldown=3;
        [Min(0)]public float recovery=.28f, knockbackThreshold=3, counterWindow=1.25f;
    }
}
