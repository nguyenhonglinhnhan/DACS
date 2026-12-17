using UnityEngine;
[CreateAssetMenu(menuName="Abyss Hound/Stats")]
public sealed class AbyssHoundStats : ScriptableObject {
    [Min(1)] public float maxHP=200;
    [Min(0)] public float walkSpeed=1.8f, runSpeed=5.5f, dashSpeed=14, dodgeSpeed=7, pounceSpeed=7, pounceLift=5;
    [Min(0)] public float detectRange=8, loseRange=12, patrolRange=5, verticalRange=1.6f;
    [Min(0)] public float biteDamage=20, clawDamage=28, pounceDamage=35, dashDamage=45;
    [Min(.1f)] public float biteCooldown=1.2f, clawCooldown=2, pounceCooldown=4, dashCooldown=7, howlCooldown=12, dodgeCooldown=4;
    [Min(0)] public float biteRange=1.5f, clawRange=2, pounceRange=4.5f, dashRange=7;
    [Range(0,1)] public float enrageThreshold=.3f;
    [Min(1)] public float enrageDamage=1.3f, enrageSpeed=1.25f, enrageAttackSpeed=1.2f;
    [Range(.1f,1)] public float enrageCooldown=.8f;
    [Min(0)] public float stunDuration=1.5f, patrolPause=1, attackGap=.25f;
    [Min(0)] public int experience=35, gold=15;
}
