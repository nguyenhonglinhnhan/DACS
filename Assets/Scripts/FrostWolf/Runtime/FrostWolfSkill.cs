using UnityEngine;
namespace FrostGame.Enemies
{
    public sealed class FrostWolfSkill : MonoBehaviour
    {
        public float ReadyAt {get;private set;}
        public bool Ready=>Time.time>=ReadyAt;
        public Vector2 Landing {get;private set;}
        public bool Launched {get;private set;}
        bool leftGround,landed,hitRequested,hit;float launchTime,landTime,flightX;
        int warning;
        public void ResetCooldown(){ReadyAt=0;warning=0;Launched=leftGround=landed=hitRequested=hit=false;}
        public bool Plan(FrostWolfController wolf,Vector2 target,out Vector2 landing)
        {
            landing=Vector2.zero;var d=wolf.Data;var m=wolf.Movement;float distance=Mathf.Abs(target.x-m.Body.position.x);
            return Ready&&m.Grounded&&distance>=d.skillMin&&distance<=d.skillMax&&m.FindLanding(target,out landing)&&m.ClearLine(landing+Vector2.up*.6f);
        }
        public void Begin(FrostWolfController wolf,Vector2 landing)
        {
            Landing=landing;Launched=leftGround=landed=hitRequested=hit=false;ReadyAt=Time.time+wolf.Data.skillCooldown;
            warning=wolf.VFX.Play(FrostFX.Warning,landing);wolf.Movement.Stop();
        }
        public void Launch(FrostWolfController wolf)
        {
            if(Launched||wolf.State!=WolfState.Skill)return;
            var d=wolf.Data;var m=wolf.Movement;if(!m.Grounded){Cancel(wolf);landed=true;hit=true;landTime=Time.time;return;}
            Launched=true;launchTime=Time.time;float t=Mathf.Max(.2f,d.skillFlight);float g=Mathf.Abs(Physics2D.gravity.y*m.Body.gravityScale);
            var delta=Landing-m.Body.position;flightX=delta.x/t;float vy=delta.y/t+.5f*g*t;
            m.Launch(new Vector2(flightX,Mathf.Max(.5f,vy)));
        }
        public void RequestHit(FrostWolfController wolf){if(wolf.State==WolfState.Skill)hitRequested=true;}
        public void FixedTick(FrostWolfController wolf)
        {
            var m=wolf.Movement;if(!Launched||landed){m.Stop();return;}
            if(!m.Grounded)leftGround=true;
            if(leftGround&&m.Grounded&&m.Body.linearVelocity.y<=.1f){landed=true;landTime=Time.time;m.Stop();return;}
            if(Time.time-launchTime>Mathf.Max(.2f,wolf.Data.skillFlight))m.Stop();else m.Move(flightX,false);
        }
        public bool Tick(FrostWolfController wolf,float elapsed)
        {
            var d=wolf.Data;
            if(!Launched&&!landed&&elapsed>=d.skillWindup)Launch(wolf);
            if(elapsed>=d.skillWindup+d.skillFlight)hitRequested=true;
            if(landed&&hitRequested&&!hit)
            {
                hit=true;landTime=Time.time;wolf.VFX.Stop(warning);warning=0;
                if(Vector2.Distance(wolf.Movement.Body.position,Landing)<=d.landingTolerance)
                {wolf.VFX.Play(FrostFX.Skill,Landing);wolf.Combat.Pounce(wolf,Landing);}
            }
            if(landed&&hit)return Time.time-landTime>=d.skillRecovery;
            if(Launched&&Time.time-launchTime>=d.landingTimeout){Cancel(wolf);return true;}
            return false;
        }
        public void Cancel(FrostWolfController wolf){wolf.VFX.Stop(warning);warning=0;wolf.Movement.Stop();}
    }
}
