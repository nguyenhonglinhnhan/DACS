using UnityEngine;
namespace FrostGame.Enemies
{
    [CreateAssetMenu(menuName="Frost Game/Enemies/Frost Wolf Data",fileName="FrostWolfData")]
    public sealed class FrostWolfData : ScriptableObject
    {
        [Header("Vitals")] public float maxHealth=180,armor=8;
        [Range(-1,1)] public float iceResistance=.5f,fireResistance=-.25f;
        [Range(0,1)] public float knockbackResistance=.15f,stunResistance=.10f;
        public int experience=35,goldMin=15,goldMax=25;
        [Range(0,1)] public float criticalRate=.10f; public float criticalMultiplier=1.5f;
        [Header("Movement")] public float walkSpeed=2,runSpeed=6.5f,detectionRange=10,chaseRange=15,patrolRange=6,verticalDetection=3;
        public float alertSeconds=.6f,spawnSeconds=.75f,patrolPause=.6f,decisionInterval=.15f,lostSightSeconds=2;
        [Header("Attack")] public float attackPhysical=15,attackIce=5,attackRange=1.8f,attackCooldown=1.5f,attackSlow=.10f,attackSlowSeconds=2;
        public float attackWindup=1f/3f,attackDuration=8f/12f,attackHeight=1.4f;
        [Header("Skill")] public float skillPhysical=22,skillIce=8,skillMin=3,skillMax=6,skillCooldown=6,skillSlow=.20f,skillSlowSeconds=3,skillKnockback=4;
        public float skillWindup=.65f,skillFlight=.55f,skillRecovery=4f/12f,skillRadius=1.25f,skillHitHeight=1.6f,landingTolerance=.8f,landingTimeout=1.3f;
        [Header("Defense and reactions")] public float defenseReduction=.4f,defenseDuration=.5f,defenseCooldown=5,dodgeDuration=.5f,dodgeCooldown=4,dodgeDistance=2,dodgeInvulnerability=.15f;
        public float hurtDuration=4f/12f,knockbackDuration=.5f,knockbackDistance=1.5f,defaultStun=1.5f,dieDuration=1,corpseSeconds=4;
        [Header("Pack and learning")] public float packRadius=5,packSpeedBonus=.1f,packGap=.25f;
        [Range(0,.5f)] public float adaptationStrength=.25f;
        public bool adaptiveAI=true;
    }
}
