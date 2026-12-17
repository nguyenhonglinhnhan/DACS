using UnityEngine;

namespace JadeSerpentGame
{
    // Thông số gốc của gói. Dùng chung một cấu hình cho prefab và AI.
    [CreateAssetMenu(menuName="Jade Serpent/Combat Config")]
    public sealed class JadeSerpentConfig : ScriptableObject
    {
        [Header("Health")]
        [Min(1)] public float maxHP=250;
        [Range(0,1)] public float damageReduction=.05f, poisonResistance=1;
        [Min(0)] public float hurtReactionCooldown=.35f;
        [Header("Movement")]
        public float patrolSpeed=1.2f, moveSpeed=2.4f, dashSpeed=8, dashDistance=2, dashTime=.25f;
        public float detectRange=7, loseRange=10, leashRange=12, patrolRange=3, loseTargetDelay=2;
        public float globalRecovery=.45f, decisionInterval=.2f, knockbackDistance=1.2f;
        [Header("Bite")]
        public float baseDamage=20, biteRange=1.8f, biteCooldown=1.8f, biteRecovery=.45f;
        [Header("Projectile / dash")]
        public float projectileDamage=15, poisonMinRange=2, poisonRange=6.5f, projectileSpeed=7,
            projectileLifetime=1.2f, projectileRadius=.18f, poisonCooldown=5, poisonRecovery=.6f;
        public float dashMinRange=2.2f, dashMaxRange=4.5f, dashCooldown=3.5f, dashRecovery=.25f;
        [Header("Poison")]
        public float poisonDamage=4, poisonDuration=3, poisonInterval=1;
        public Vector2 mistSize=new Vector2(2.4f,.9f);
        public float mistDamage=3, mistDuration=3, mistInterval=1;
        [Header("Rewards")]
        public int experience=25, minGold=5, maxGold=10;
        public float corpseHold=1.5f;
        private void OnValidate()
        {
            maxHP=Mathf.Max(1,maxHP); poisonInterval=Mathf.Max(.05f,poisonInterval);
            mistInterval=Mathf.Max(.05f,mistInterval); decisionInterval=Mathf.Max(.05f,decisionInterval);
            dashTime=Mathf.Max(.01f,dashTime); projectileLifetime=Mathf.Max(.01f,projectileLifetime);
            detectRange=Mathf.Max(0,detectRange); loseRange=Mathf.Max(detectRange,loseRange);
            leashRange=Mathf.Max(loseRange,leashRange);
        }
    }
}
