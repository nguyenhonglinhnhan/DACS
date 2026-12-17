using UnityEngine;
namespace FrostGame.Enemies
{
    // Shared by any later enemy. Each species supplies its own action mapping and legal actions.
    public static class AdaptiveEnemyPolicy
    {
        public static float PounceChance(PlayerBehaviorProfile p,float strength)=>Mathf.Clamp(.65f+Mathf.Clamp(strength,0,.5f)*(p.JumpBias+p.RangedBias+p.RetreatBias-p.DodgeBias),.35f,.9f);
        public static float GuardChance(PlayerBehaviorProfile p,float strength)=>Mathf.Clamp(.10f+Mathf.Clamp(strength,0,.5f)*p.MeleeBias,.10f,.35f);
        public static float DodgeChance(PlayerBehaviorProfile p,float strength)=>Mathf.Clamp(.10f+Mathf.Clamp(strength,0,.5f)*p.DodgeBias,.10f,.35f);
    }
}
