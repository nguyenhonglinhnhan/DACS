using UnityEngine;
namespace FrostGame.Enemies
{
    public sealed class FrostWolfAttack : MonoBehaviour
    {
        bool hit,visual; public float ReadyAt {get;private set;}
        public bool Ready=>Time.time>=ReadyAt;
        public void ResetCooldown(){ReadyAt=0;hit=visual=false;}
        public void Begin(FrostWolfController wolf){hit=visual=false;ReadyAt=Time.time+wolf.Data.attackCooldown;}
        public void Visual(FrostWolfController wolf){if(visual||wolf.State!=WolfState.Attack)return;visual=true;wolf.VFX.Play(FrostFX.Attack,wolf.Combat.BitePosition(wolf),null,0,wolf.Movement.Facing);}
        public void Hit(FrostWolfController wolf){if(hit||wolf.State!=WolfState.Attack)return;hit=true;wolf.Combat.Bite(wolf);}
        public bool Tick(FrostWolfController wolf,float elapsed)
        {
            var d=wolf.Data;
            if(elapsed>=Mathf.Max(0,d.attackWindup-.25f))Visual(wolf);
            if(elapsed>=d.attackWindup)Hit(wolf);
            return elapsed>=Mathf.Max(d.attackDuration,d.attackWindup+.1f);
        }
    }
}
