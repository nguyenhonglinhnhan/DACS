using UnityEngine;
namespace TaotieBoss {
    [CreateAssetMenu(menuName="Taotie/Boss Config",fileName="TaotieConfig")]
    public class TaotieConfig : ScriptableObject {
        [Header("Health / Phase")]
        [Min(1)] public int maxHP=12000, baseDamage=100;
        [Range(.01f,.99f)] public float enrageThreshold=.4f;
        [Range(0,.95f)] public float armorBase=.1f, armorRed=.15f;
        public float enrageDamage=1.25f, weakBonus=1.3f, defenseReduction=.65f;
        public float healBase=.05f, healRed=.08f, healGateBase=.65f, healGateRed=.25f;
        public int healInterruptDamage=300;
        [Header("Movement")]
        public float walkSpeed=2.5f, runSpeed=5f, redMoveMultiplier=1.2f, jumpSpeed=8f, redJumpSpeed=9f;
        public float detection=15f, leash=22f, dashSpeed=12f, dashDuration=.5f, dodgeDistance=2.5f;
        public float decisionInterval=.15f, restBase=.8f, restRed=.55f;
        // Dùng cùng tốc độ cho AI chọn đòn và cho chuyển động trong FixedUpdate.
        public float DashVelocity(bool red) => dashSpeed * (red ? redMoveMultiplier : 1f);
        public float DashTravel(bool red) => DashVelocity(red) * dashDuration;

        [Header("Poise and skill timing")]
        public float poiseBase=300, poiseRed=450, poiseDecay=40, poiseDelay=3, poiseImmunity=3;
        public float stunBase=2, stunRed=1.4f, wallStunBase=1.8f, wallStunRed=1.2f;
        public float pullBase=4, pullRed=5.2f, pullTimeBase=1.2f, pullTimeRed=1.4f;
        public float shockRangeBase=8, shockRangeRed=9, shockSpeedBase=8, shockSpeedRed=10;
        public float shockHeightBase=.9f, shockHeightRed=1.1f;
        public float healTimeBase=2.5f, healTimeRed=2;
        public float comboCooldown=30;
        [Range(0,1)] public float comboChance=.45f;
        public TaotieSkillData[] actions = {
            new TaotieSkillData(TaotieAction.Bite,0,2.2f,1,1.4f,.35f,.35f,.45f,.45f),
            new TaotieSkillData(TaotieAction.Claw,0,3.2f,1.3f,2.2f,.45f,.45f,.6f,.6f),
            new TaotieSkillData(TaotieAction.Devour,1.5f,6,0,10,.9f,.8f,.8f,.55f),
            new TaotieSkillData(TaotieAction.Shockwave,0,5,1.8f,12,1,.85f,1.1f,.85f),
            new TaotieSkillData(TaotieAction.Dash,4,9,2,14,.85f,.7f,1.2f,1),
            new TaotieSkillData(TaotieAction.Heal,4,15,0,24,0,0,.8f,.55f),
            new TaotieSkillData(TaotieAction.Defense,0,3,0,8,0,0,.8f,.55f),
            new TaotieSkillData(TaotieAction.Dodge,0,3,0,6,0,0,.8f,.55f)
        };
        public TaotieSkillData Get(TaotieAction a) {
            foreach(var d in actions) if(d!=null && d.action==a) return d;
            return null;
        }
        public int Damage(float multiplier,bool red) =>
            Mathf.FloorToInt(baseDamage*multiplier*(red?enrageDamage:1f)+.5001f);
        public int Threshold => Mathf.Clamp(Mathf.RoundToInt(maxHP*enrageThreshold),1,Mathf.Max(1,maxHP-1));
    }
}
