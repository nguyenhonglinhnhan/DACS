using UnityEngine;
namespace TaotieBoss {
    public class TaotieSkills : MonoBehaviour {
        [SerializeField] TaotieHitbox devourZone,swallowZone;
        [SerializeField] LayerMask shockWallMask;
        TaotieConfig config;TaotieHealth health;TaotieMovement movement;TaotieCombat combat;TaotieVFX vfx;
        ITaotieTarget target;
        bool pulling,dashing,absorbing;int ticks;float pullStarted,dashStarted,absorbReplay;
        public bool DashBlocked {get;private set;}
        public bool PullStarted=>pulling;
        public float PullTime=>health.Red?config.pullTimeRed:config.pullTimeBase;
        public bool PullDone=>pulling && Time.time-pullStarted>=PullTime && ticks>=3;
        TaotieShockwave wave;
        public bool Ready=>devourZone && devourZone.Ready && swallowZone && swallowZone.Ready && shockWallMask.value!=0;
        public void Initialize(TaotieConfig c,TaotieHealth h,TaotieMovement m,TaotieCombat co,TaotieVFX fx){
            config=c;health=h;movement=m;combat=co;vfx=fx;
        }
        public void SetTarget(ITaotieTarget t){target=t;}
        public void StartDevour(){
            health.WeakOpen=true;vfx.StartFx(TaotieEffect.VortexStart);ticks=0;pulling=false;
            swallowZone.ResetCast();
        }
        public void StartPull(){
            if(pulling)return;
            pulling=true;pullStarted=Time.time;ticks=0;
            vfx.StopFx(TaotieEffect.VortexStart);vfx.StartFx(TaotieEffect.VortexHold);
        }
        bool InPull(){
            if(target==null||!target.IsAlive||!target.Hurtbox||!devourZone.Contains(target))return false;
            var delta=(Vector2)target.Hurtbox.bounds.ClosestPoint(vfx.Chest.position)-(Vector2)vfx.Chest.position;
            // AI đo khoảng cách từ mép thân. Điểm hút nằm lùi vào trong thân.
            float range=config.Get(TaotieAction.Devour).Range(health.Red)
                + movement.Body.bounds.extents.x - Mathf.Abs(vfx.Chest.position.x-movement.Body.bounds.center.x);
            return delta.x*movement.Facing>=-.25f && Mathf.Abs(delta.x)<=range;
        }
        public void StopPull(bool playEnd){
            bool was=pulling;pulling=false;
            vfx.StopFx(TaotieEffect.VortexStart);vfx.StopFx(TaotieEffect.VortexHold);
            if(was&&playEnd)vfx.One(TaotieEffect.VortexEnd,.25f,true);
        }
        public void Swallow(){
            if(swallowZone.TryHit(target,config.Damage(1.2f,health.Red),new Vector2(movement.Facing*3,1)))combat.RegisterHit(target);
        }
        public void LaunchShockwave(){
            if(wave)wave.Cancel();
            float waveTime=health.Red?config.shockRangeRed/config.shockSpeedRed:config.shockRangeBase/config.shockSpeedBase;
            vfx.One(TaotieEffect.GroundShockwave,waveTime,false,.75f/waveTime);
            var go=new GameObject("Taotie_Shockwave_Runtime");
            wave=go.AddComponent<TaotieShockwave>();
            wave.Launch(vfx.Ground.position,target,combat,config.Damage(1.8f,health.Red),
                health.Red?config.shockRangeRed:config.shockRangeBase,health.Red?config.shockSpeedRed:config.shockSpeedBase,
                health.Red?config.shockHeightRed:config.shockHeightBase,shockWallMask);
        }
        public void StartDash(){
            if(dashing)return;
            DashBlocked=false;dashing=true;dashStarted=Time.time;vfx.StartFx(TaotieEffect.ChargeDash);
            movement.Drive(movement.Facing*config.DashVelocity(health.Red));
        }
        public void StopDash(){dashing=false;movement.Stop();vfx.StopFx(TaotieEffect.ChargeDash);}
        public void StartAbsorb(){
            if(absorbing)return;
            absorbing=true;health.WeakOpen=true;vfx.StartFx(TaotieEffect.AbsorbEnergy);absorbReplay=Time.time+1;
        }
        public void StopAbsorb(){absorbing=false;health.WeakOpen=false;vfx.StopFx(TaotieEffect.AbsorbEnergy);}
        public void HealVisual()=>vfx.One(TaotieEffect.Healing,8f/12f,true);
        public void ClearAction(bool cancelWave){
            StopPull(false);StopDash();StopAbsorb();health.WeakOpen=false;DashBlocked=false;
            if(cancelWave && wave)wave.Cancel();
        }
        void FixedUpdate(){
            if(config==null)return;
            if(pulling){
                float elapsed=Time.time-pullStarted;
                if(elapsed<PullTime && InPull()){
                    Vector2 delta=(Vector2)vfx.Chest.position-(Vector2)target.Hurtbox.bounds.center;
                    float speed=health.Red?config.pullRed:config.pullBase;
                    target.ApplyTaotiePull(Vector2.ClampMagnitude(delta/Mathf.Max(Time.fixedDeltaTime,.001f),speed),Time.fixedDeltaTime);
                }
                while(ticks<3 && elapsed+.0001f>=PullTime*(ticks+1)/3){
                    ticks++;
                    if(InPull()&&target.ReceiveTaotieHit(config.Damage(.35f,health.Red),Vector2.zero))combat.RegisterHit(target);
                }
            }
            if(dashing){
                float speed=config.DashVelocity(health.Red);
                if(movement.BlockedWall || movement.WallAhead(movement.Facing,speed*Time.fixedDeltaTime)){
                    DashBlocked=true;StopDash();return;
                }
                if(movement.BlockedEdge || !movement.FloorAhead(movement.Facing,speed*Time.fixedDeltaTime) ||
                    Time.time-dashStarted>=config.dashDuration){StopDash();return;}
                combat.Hit(TaotieAction.Dash,target);
            }
        }
        void Update(){
            if(absorbing && Time.time>=absorbReplay){vfx.StartFx(TaotieEffect.AbsorbEnergy);absorbReplay=Time.time+1;}
        }
    }
}
