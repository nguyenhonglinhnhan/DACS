using System;
using System.Collections.Generic;
using UnityEngine;
namespace TaotieBoss {
    [RequireComponent(typeof(TaotieHealth),typeof(TaotieMovement),typeof(TaotieCombat))]
    [RequireComponent(typeof(TaotieSkills),typeof(TaotiePoise),typeof(TaotieEnrage))]
    [RequireComponent(typeof(TaotieAdaptiveAI),typeof(TaotieVFX))]
    public class TaotieAI : MonoBehaviour {
        [SerializeField] TaotieConfig config;
        [SerializeField] MonoBehaviour playerAdapter;
        [SerializeField] TaotieAnimationEvents animationEvents;
        [SerializeField] bool autoActivate=false;
        [SerializeField, Min(0)] float wakeDistance = 0f;
        float nextPlayerSearch;
        PlayerController observedPlayer;

        // Prefab độc lập không thể lưu tham chiếu tới Player ở trong scene.
        void BindPlayer(MonoBehaviour adapter) {
            if (observedPlayer) observedPlayer.CombatAction -= ObservePlayer;
            playerAdapter = adapter;
            target = adapter as ITaotieTarget;
            observedPlayer = adapter as PlayerController;
            if (observedPlayer && isActiveAndEnabled) observedPlayer.CombatAction += ObservePlayer;
            skills.SetTarget(target);
        }
        void FindPlayer() {
            nextPlayerSearch = Time.time + .5f;
            var player = FindFirstObjectByType<PlayerController>();
            if (player) BindPlayer(player);
        }
        [SerializeField] float jumpHorizontalSpeed=2.5f, knockbackSpeed=3f;
        [SerializeField] float reactionCooldown=.8f, warningFloorOffset=0;
        TaotieHealth health;TaotieMovement movement;TaotieCombat combat;TaotieSkills skills;
        TaotieEnrage enrage;TaotiePoise poise;TaotieAdaptiveAI adaptive;TaotieVFX vfx;
        Animator anim;ITaotieTarget target;Vector3 home;
        public TaotieState State {get;private set;}=TaotieState.Dormant;
        public TaotieHealth Health=>health;
        public TaotiePoise Poise=>poise;
        public bool Active {get;private set;}
        // Active còn bật khi Taotie quay về. HUD chỉ cần hiện lúc vẫn đối đầu Player.
        public bool HasCombatTarget => Active && TargetAlive &&
            Mathf.Abs(transform.position.x - home.x) <= config.leash &&
            Distance <= (hasAggro || State == TaotieState.Spawn ? config.leash : config.detection);
        public event Action Defeated, Activated;
        public int ActionToken {get;private set;}
        bool initialized, subscribed, readyEvent, healEvent, jumpIssued,leftGround,deathSignaled;
        bool healBaseUsed,healRedUsed, hasAggro;
        int healDamage;
        float entered,duration,nextDecision,recoveryUntil,lastReaction,warningUntil,stunLength;
        float dodgeEnd, nextRoar, jumpGoalX, plannedJumpVx;
        TaotieAction? action, pendingOutcome;
        readonly HashSet<string> seen=new HashSet<string>();
        bool Red=>health.Red;
        bool TargetAlive=>playerAdapter && target!=null && target.IsAlive && target.TargetTransform && target.Hurtbox;
        float Elapsed=>Time.time-entered;
        float Rest=>Red?config.restRed:config.restBase;
        bool IsAttack=>action.HasValue && (int)action.Value<=12;
        float Distance {
            get {
                if(!TargetAlive)return float.PositiveInfinity;
                var a=movement.Body.bounds;var b=target.Hurtbox.bounds;
                return Mathf.Max(0,Mathf.Abs(a.center.x-b.center.x)-a.extents.x-b.extents.x);
            }
        }
        float Height=>TargetAlive?Mathf.Abs(target.Hurtbox.bounds.min.y-movement.Body.bounds.min.y):999;
        int TargetDirection=>TargetAlive && target.Hurtbox.bounds.center.x>movement.Body.bounds.center.x?1:-1;
        void Awake(){
            health=GetComponent<TaotieHealth>();movement=GetComponent<TaotieMovement>();combat=GetComponent<TaotieCombat>();
            skills=GetComponent<TaotieSkills>();enrage=GetComponent<TaotieEnrage>();poise=GetComponent<TaotiePoise>();
            adaptive=GetComponent<TaotieAdaptiveAI>();vfx=GetComponent<TaotieVFX>();
            target=playerAdapter as ITaotieTarget;
            if(!config||(playerAdapter && target==null)||!animationEvents||!enrage.Valid||!movement.Ready||!combat.Ready||!skills.Ready||!vfx.Ready){
                Debug.LogError("Taotie: missing config, Player adapter, Animator, sensors, hitboxes or VFX sockets/pool.",this);enabled=false;return;
            }
            foreach(TaotieAction a in Enum.GetValues(typeof(TaotieAction)))if(config.Get(a)==null){
                Debug.LogError("Taotie missing action data "+a,this);enabled=false;return;
            }
            home=transform.position;anim=enrage.Animator;
            movement.Initialize();health.Initialize(config,movement);poise.Initialize(config,health);
            vfx.Initialize(health,movement);combat.Initialize(config,health,movement,vfx);
            skills.Initialize(config,health,movement,combat,vfx);skills.SetTarget(target);
            initialized=true;
        }
        void OnEnable(){
            if(!initialized)return;
            Subscribe();
            BindPlayer(playerAdapter);
        }
        void Start(){
            if(!initialized)return;
            if(!playerAdapter)FindPlayer();
            ResetEncounter();
        }
        void Subscribe(){
            if(subscribed)return;subscribed=true;
            health.EnrageRequested+=BeginEnrage;health.Died+=BeginDeath;health.Damaged+=OnDamage;
            animationEvents.Fired+=OnAnimationEvent;
        }
        void OnDisable(){
            if(!initialized)return;
            if(subscribed){
                health.EnrageRequested-=BeginEnrage;health.Died-=BeginDeath;health.Damaged-=OnDamage;
                animationEvents.Fired-=OnAnimationEvent;subscribed=false;
            }
            if (observedPlayer) observedPlayer.CombatAction -= ObservePlayer;
            CancelAction(false);vfx.ClearAll();Active=false;health.EncounterActive=false;State=TaotieState.Dormant;
        }
        public void ResetEncounter(){
            if(!initialized)return;
            CancelAction(false);vfx.ClearAll();health.ResetHealth();poise.ResetPoise();combat.ResetCombat();adaptive.ResetObservations();
            transform.position=home;movement.ResetMotor();enrage.SetBase();
            healBaseUsed=healRedUsed=deathSignaled=hasAggro=false;lastReaction=-999;nextRoar=Time.time+18f;nextDecision=0;
            if(TargetAlive) movement.SetFacing(TargetDirection);
            Active=false;State=TaotieState.Dormant;SetMotion(TaotieState.Idle,1,true);anim.speed=1;
            ActionToken++;
        }
        public void Activate(){
            if(!initialized||Active||health.Dead)return;
            if(TargetAlive) movement.SetFacing(TargetDirection);
            Active=true;health.EncounterActive=true;anim.speed=1;nextRoar=Time.time+18f;Enter(TaotieState.Spawn,1,1,true);Activated?.Invoke();
        }
        public void ObservePlayer(TaotiePlayerAction a){
            if(Active && !health.Dead && Distance <= config.detection)adaptive.Observe(a);
        }
        // Can be assigned by a respawn manager without recompiling.
        public void SetPlayer(MonoBehaviour adapter){
            var t=adapter as ITaotieTarget;if(t==null){Debug.LogError("Player adapter must implement ITaotieTarget.",this);return;}
            if(Active&&!health.Dead&&!health.Transitioning && State!=TaotieState.Spawn){CancelAction(true);Recover(Rest);}
            BindPlayer(adapter);
        }
        void SetMotion(TaotieState s,float speed,bool restart=false){
            anim.SetFloat("ActionSpeed",speed);anim.SetInteger("Motion",(int)s);
            if(restart){
                int hash=TaotieMotion.Hash(s);
                if(anim.HasState(0,hash))anim.Play(hash,0,0);
                else Debug.LogError("Missing Animator state: "+TaotieMotion.Path(s),this);
            }
        }
        void Enter(TaotieState s,float seconds,float speed=1,bool restart=false){
            State=s;entered=Time.time;duration=seconds;readyEvent=healEvent=false;seen.Clear();ActionToken++;
            SetMotion(s,speed,restart);
        }
        bool ClipComplete(){
            var info=anim.GetCurrentAnimatorStateInfo(0);
            return readyEvent && Elapsed>=duration && info.fullPathHash==TaotieMotion.Hash(State) && info.normalizedTime>=.999f;
        }
        bool TimedOut=>Elapsed>duration+.65f;
        void Recover(float seconds){
            movement.Stop();State=TaotieState.Recovery;entered=Time.time;recoveryUntil=Time.time+(seconds>0?seconds:Rest);
            ActionToken++;SetMotion(TaotieState.Idle,1);
        }
        void FinishAction(bool success=true){
            float rest=Rest;
            if(action.HasValue){
                var a=action.Value;rest=config.Get(a).Recovery(Red);
                combat.Cooldown(a);pendingOutcome=a;
                if(!success)combat.ClearCombo();
            }
            action=null;skills.ClearAction(!success);vfx.StopContinuous();health.Defending=health.Invincible=health.WeakOpen=false;
            Recover(rest);
        }
        void FlushOutcome(){if(pendingOutcome.HasValue){adaptive.Record(pendingOutcome.Value,combat.HitThisAction);pendingOutcome=null;}}
        void CancelAction(bool cooldown){
            FlushOutcome();
            if(action.HasValue && cooldown){combat.Cooldown(action.Value);adaptive.Record(action.Value,combat.HitThisAction);}
            action=null;combat.ClearCombo();skills.ClearAction(true);vfx.ClearAll();
            health.Defending=health.Invincible=health.WeakOpen=health.Stunned=false;
            movement.Stop();ActionToken++;seen.Clear();
        }
        void BeginEnrage(){
            if(!initialized||health.Dead)return;
            adaptive.ClearPressure();Active=true;anim.speed=1;CancelAction(true);Enter(TaotieState.Enrage,1.2f,1,true);
        }
        void CommitEnrage(){
            if(!health.CommitEnrage())return;
            poise.ResetPoise();enrage.ApplyRed();Recover(Rest);
        }
        void BeginDeath(){
            if(!initialized)return;
            CancelAction(true);anim.SetBool("IsDead",true);
            Enter(TaotieState.Death,16f/12f,1,true);
        }
        void Win(){
            if(deathSignaled)return;
            deathSignaled=true;movement.Stop();Active=false;health.EncounterActive=false;Defeated?.Invoke();
        }
        void StartStun(bool wall){
            adaptive.ClearPressure();CancelAction(true);health.Stunned=true;
            stunLength=wall?(Red?config.wallStunRed:config.wallStunBase):(Red?config.stunRed:config.stunBase);
            Enter(TaotieState.Stun,stunLength,1/stunLength,true);
        }
        // Sau một chuỗi đòn trúng, xét phản ứng trước khi tiếp tục combo hay chấm điểm đòn mới.
        bool TryPressureReaction() {
            if (!adaptive.UnderPressure || !TargetAlive || TargetDirection != movement.Facing) return false;
            bool guard = Eligible(TaotieAction.Defense);
            bool evade = Eligible(TaotieAction.Dodge); // Đã kiểm tra tường và mép sàn phía sau.
            if (!guard && !evade) return false;

            // Ưu tiên đổi cách phản ứng nếu cả hai chiêu đều sẵn sàng.
            bool dodge = evade && (!guard || combat.LastAction == TaotieAction.Defense ||
                (combat.LastAction != TaotieAction.Dodge && UnityEngine.Random.value < .4f));
            if (action.HasValue) CancelAction(true);
            else FlushOutcome();
            adaptive.ClearPressure();
            lastReaction = Time.time;
            StartAction(dodge ? TaotieAction.Dodge : TaotieAction.Defense, false);
            return true;
        }

        void OnDamage(int hp,float p,bool heavy){
            if(!Active||State==TaotieState.Enrage||State==TaotieState.Death||State==TaotieState.Spawn)return;
            if(poise.Add(p)){StartStun(false);return;}
            if (health.Defending || health.Stunned || State == TaotieState.Dodge) return;
            if (hp > 0) adaptive.RecordDamage();
            if(action==TaotieAction.Heal && State==TaotieState.Skill4){
                healDamage+=hp;
                if(healDamage>=config.healInterruptDamage){CancelAction(true);Enter(TaotieState.Hurt,.5f,1,true);}
                return;
            }
            // Đòn đã tung vẫn kết thúc bình thường. Decide sẽ xét chuỗi trúng sau khi hồi thế.
            if (IsAttack && State != TaotieState.Warning) return;
            if (TryPressureReaction() || Time.time - lastReaction < reactionCooldown) return;
            lastReaction=Time.time;CancelAction(true);
            if(heavy){Enter(TaotieState.Knockback,.5f,1,true);movement.Drive(-movement.Facing*knockbackSpeed);}
            else Enter(TaotieState.Hurt,.5f,1,true);
        }
        float EffectiveRange(TaotieSkillData data) {
            // Tầm cấu hình là giới hạn trên. Không chọn Dash xa hơn quãng đường thực sự lao được.
            float range = data.Range(Red);
            return data.action == TaotieAction.Dash ? Mathf.Min(range, config.DashTravel(Red)) : range;
        }

        bool Eligible(TaotieAction a){
            if(!TargetAlive||!movement.Grounded||!combat.Available(a))return false;
            var s=config.Get(a);
            if(Distance<s.minRange||Distance>EffectiveRange(s)||Height>s.maxHeight)return false;
            if(a==TaotieAction.Heal)return !(Red?healRedUsed:healBaseUsed)&&health.Ratio<(Red?config.healGateRed:config.healGateBase);
            if(a==TaotieAction.Dash)return movement.SafeDash(movement.Facing,config.DashTravel(Red));
            if(a==TaotieAction.Dodge)return movement.Safe(-movement.Facing,config.dodgeDistance);
            if(a==TaotieAction.Shockwave)return Height<= (Red?config.shockHeightRed:config.shockHeightBase);
            return true;
        }
        float Score(TaotieAction a){
            float b;
            switch(a){
                case TaotieAction.Bite:b=75;break;
                case TaotieAction.Claw:b=80;break;
                case TaotieAction.Devour:b=75;break;
                case TaotieAction.Shockwave:b=65;break;
                case TaotieAction.Dash:b=82;break;
                case TaotieAction.Heal:b=95;break;
                // Có thể chủ động đỡ combo quen thuộc, kể cả khi chưa tích đủ số đòn trúng.
                case TaotieAction.Defense:b=55;break;
                default:b=25;break;
            }
            // Range fit, phase context, bounded adaptive weight, repeat penalty.
            var d=config.Get(a);
            float range = EffectiveRange(d);
            float fit=10*(1-Mathf.Clamp01(Mathf.Abs(Distance-(d.minRange+range)*.5f)/Mathf.Max(1,range)));
            return b+fit+adaptive.Adjustment(a)+(Red && a==TaotieAction.Dash?5:0)
                -(combat.LastAction==a?25:0)+UnityEngine.Random.Range(-5f,5f);
        }
        void StartAction(TaotieAction a,bool plan){
            movement.Stop();action=a;combat.Begin(a);healDamage=0;
            if(plan)combat.PlanCombo(a);
            if(a==TaotieAction.Defense||a==TaotieAction.Dodge)combat.ClearCombo();
            float w=config.Get(a).Warning(Red);
            if(w>0){
                State=TaotieState.Warning;entered=Time.time;warningUntil=Time.time+w;ActionToken++;
                SetMotion(TaotieState.Idle,1);
                Vector3 pos=vfx.Ground.position+Vector3.up*warningFloorOffset;
                if(a!=TaotieAction.Shockwave)pos.x+=movement.Facing*Mathf.Min(Distance,EffectiveRange(config.Get(a)))*.5f;
                vfx.Warning(pos,0); // explicitly released; never auto-expire a tracked lease
            }else BeginCast();
        }
        void BeginCast(){
            if(!action.HasValue)return;
            vfx.StopFx(TaotieEffect.Warning);
            float speed=Red?1.15f:1;
            switch(action.Value){
                case TaotieAction.Bite:Enter(TaotieState.Attack1,8f/12/speed,speed,true);break;
                case TaotieAction.Claw:Enter(TaotieState.Attack2,8f/12/speed,speed,true);break;
                case TaotieAction.Devour:Enter(TaotieState.DevourStart,4f/12/speed,speed,true);skills.StartDevour();break;
                case TaotieAction.Shockwave:Enter(TaotieState.Skill2,10f/12/speed,speed,true);break;
                case TaotieAction.Dash:Enter(TaotieState.Skill3,10f/12,1,true);break;
                case TaotieAction.Heal:
                    float healTime=Red?config.healTimeRed:config.healTimeBase;
                    Enter(TaotieState.Skill4,healTime,1/healTime,true);skills.StartAbsorb();break;
                case TaotieAction.Defense:Enter(TaotieState.Defense,1.2f,.5f,true);health.Defending=true;break;
                case TaotieAction.Dodge:Enter(TaotieState.Dodge,.45f,10f/9,true);
                    movement.Drive(-movement.Facing*config.dodgeDistance/.45f);dodgeEnd=Time.time+.45f;break;
            }
        }
        void Decide(){
            if(Time.time<nextDecision)return;nextDecision=Time.time+config.decisionInterval;
            if(!TargetAlive){combat.ClearCombo();movement.Stop();SetMotion(TaotieState.Idle,1);State=TaotieState.Idle;return;}
            float fromHome=Mathf.Abs(transform.position.x-home.x);
            if(Distance<=config.detection)hasAggro=true;
            if(Distance>config.leash||fromHome>config.leash)hasAggro=false;
            if(!hasAggro){
                combat.ClearCombo();
                if(fromHome>.3f && movement.Grounded){
                    int dir=home.x>transform.position.x?1:-1;
                    if(dir!=movement.Facing){movement.Stop();Enter(TaotieState.Turn,.5f,1,true);return;}
                    movement.Drive(dir*config.walkSpeed);State=TaotieState.Return;SetMotion(TaotieState.Walk,1);
                }else {movement.Stop();State=TaotieState.Idle;SetMotion(TaotieState.Idle,1);}
                return;
            }
            if(!movement.Grounded){movement.Stop();State=TaotieState.Idle;SetMotion(TaotieState.Idle,1);return;}
            if(TargetDirection!=movement.Facing && Mathf.Abs(target.Hurtbox.bounds.center.x-movement.Body.bounds.center.x)>.05f){
                combat.ClearCombo();movement.Stop();Enter(TaotieState.Turn,.5f,1,true);return;
            }
            if (TryPressureReaction()) return;
            if(Time.time>=nextRoar && Distance>3 && Distance<8 && UnityEngine.Random.value<.08f){
                nextRoar=Time.time+18;movement.Stop();combat.ClearCombo();Enter(TaotieState.Roar,.8f,1,true);return;
            }
            var response=AdaptiveBrain.For(this).EvaluateDecision(target.TargetTransform,Distance,health.Ratio,
                config.Get(TaotieAction.Bite).Range(Red),Eligible(TaotieAction.Dodge),
                Eligible(TaotieAction.Bite),false);
            if(response==LearnedAction.Dodge){StartAction(TaotieAction.Dodge,false);return;}
            if(response==LearnedAction.Counter){StartAction(TaotieAction.Bite,false);return;}
            if(combat.TryNext(out var queued)){
                if(queued!=combat.LastAttack && Eligible(queued)){StartAction(queued,false);return;}combat.ClearCombo();
            }
            TaotieAction? best=null, repeat=null;float high=0;
            foreach(var data in config.actions){
                if(!Eligible(data.action))continue;
                // Chỉ lặp lại khi hết lựa chọn hợp lệ, tránh đứng chờ trong lúc các chiêu khác hồi.
                if (data.action == combat.LastAttack) { repeat = data.action; continue; }
                if(data.action==TaotieAction.Dodge && UnityEngine.Random.value>.15f)continue;
                float score=Score(data.action);if(score>high){high=score;best=data.action;}
            }
            best ??= repeat;
            if(best.HasValue){StartAction(best.Value,true);return;}
            if(Height>1.5f && Distance<4 && target.Hurtbox.bounds.min.y>movement.Body.bounds.min.y &&
               movement.PlanJump(movement.Facing,Red?config.redJumpSpeed:config.jumpSpeed,new Vector2(target.Hurtbox.bounds.center.x,target.Hurtbox.bounds.min.y),jumpHorizontalSpeed,out plannedJumpVx)){
                movement.Stop();jumpIssued=leftGround=false;jumpGoalX=target.Hurtbox.bounds.center.x;Enter(TaotieState.Jump,8f/12,1,true);return;
            }
            if(Distance>1.5f){
                bool run=Distance>4;float v=(run?config.runSpeed:config.walkSpeed)*(Red?config.redMoveMultiplier:1);
                movement.Drive(movement.Facing*v);State=run?TaotieState.Run:TaotieState.Walk;SetMotion(State,1);
            }else{movement.Stop();State=TaotieState.Idle;SetMotion(State,1);}
        }
        void Update(){
            if(!initialized)return;
            if(!playerAdapter && !health.Dead && Time.time>=nextPlayerSearch)FindPlayer();
            if(!Active){
                // Trong TestScene chỉ thức tỉnh khi Player tới gần, tránh nhiều boss cùng lao vào.
                if(autoActivate && State==TaotieState.Dormant && TargetAlive &&
                   Distance <= (wakeDistance>0 ? wakeDistance : config.detection)) Activate();
                return;
            }
            anim.SetBool("Grounded",movement.Grounded);anim.SetFloat("MoveSpeed",movement.Speed);
            if(TargetAlive)adaptive.SamplePosition(Distance,TargetDirection!=movement.Facing);
            if(!TargetAlive && State!=TaotieState.Spawn && State!=TaotieState.Enrage && State!=TaotieState.Death){
                if(action.HasValue){CancelAction(true);Recover(Rest);}
                combat.ClearCombo();
            }
            switch(State){
                case TaotieState.Spawn:if(ClipComplete()||TimedOut){if(!ClipComplete())WarnMissing();Recover(.15f);}return;
                case TaotieState.Enrage:if(ClipComplete()||TimedOut){if(!ClipComplete())WarnMissing();CommitEnrage();}return;
                case TaotieState.Death:if(ClipComplete()||TimedOut){if(!ClipComplete())WarnMissing();Win();}return;
                case TaotieState.Warning:
                    if(!TargetAlive){FinishAction(false);return;}
                    if(Time.time>=warningUntil){
                        // Direction is telegraphed from warning start. Do not snap-turn at release.
                        if(TargetDirection!=movement.Facing && action!=TaotieAction.Shockwave){FinishAction(false);return;}
                        // Player có thể chạy khỏi tầm trong lúc báo đòn.
                        if (action == TaotieAction.Dash && !Eligible(TaotieAction.Dash)) { FinishAction(false); return; }
                        BeginCast();
                    }return;
                case TaotieState.Recovery:
                    if(Time.time>=recoveryUntil){FlushOutcome();State=TaotieState.Idle;Decide();}return;
                case TaotieState.Idle:case TaotieState.Walk:case TaotieState.Run:case TaotieState.Return:
                    Decide();return;
                case TaotieState.Jump:
                    if(jumpIssued&&!movement.Grounded){leftGround=true;if((jumpGoalX-transform.position.x)*movement.Facing<=.3f)movement.Stop();}
                    if(leftGround&&movement.Grounded&&Elapsed>.2f){movement.Stop();Enter(TaotieState.Landing,.5f,1,true);}
                    else if((!jumpIssued&&TimedOut)||Elapsed>5){WarnMissing();Recover(Rest);}return;
                case TaotieState.Turn:
                    if(ClipComplete()){movement.SetFacing(-movement.Facing);Recover(.15f);}
                    else if(TimedOut){WarnMissing();Recover(Rest);}return;
                case TaotieState.DevourStart:
                    if(ClipComplete()&&skills.PullStarted){Enter(TaotieState.DevourHold,skills.PullTime,Red?1.15f:1,true);}
                    else if(TimedOut){WarnMissing();FinishAction(false);}return;
                case TaotieState.DevourHold:
                    if(skills.PullDone){skills.StopPull(true);Enter(TaotieState.DevourEnd,3f/12/(Red?1.15f:1),Red?1.15f:1,true);}
                    else if(TimedOut){WarnMissing();FinishAction(false);}return;
                case TaotieState.Skill3:
                    if(skills.DashBlocked){StartStun(true);return;}break;
                case TaotieState.Dodge:
                    health.Invincible=Elapsed>=.15f&&Elapsed<.30f;
                    if(Time.time>=dodgeEnd)movement.Stop();break;
            }
            if(ClipComplete()){
                if(State==TaotieState.Skill4 && healEvent){
                    int amount=Mathf.RoundToInt(health.MaxHP*(Red?config.healRed:config.healBase));
                    if(health.Heal(amount)>0){if(Red)healRedUsed=true;else healBaseUsed=true;skills.HealVisual();}
                }
                if(State==TaotieState.Stun){health.Stunned=false;poise.Recover();}
                bool ok=RequiredEventSeen();
                if(!ok)WarnMissing();
                FinishAction(ok);
            }else if(TimedOut){
                WarnMissing();
                if(State==TaotieState.Stun){health.Stunned=false;poise.Recover();}
                FinishAction(false);
            }
        }
        bool RequiredEventSeen(){
            switch(State){
                case TaotieState.Attack1:return seen.Contains("AE_BiteHit");
                case TaotieState.Attack2:return seen.Contains("AE_ClawHit");
                case TaotieState.Skill2:return seen.Contains("AE_PlayShockwave");
                case TaotieState.Skill3:return seen.Contains("AE_StartDash");
                case TaotieState.DevourEnd:return seen.Contains("AE_DevourHit");
                case TaotieState.Skill4:return healEvent;
                default:return true;
            }
        }
        void WarnMissing()=>Debug.LogWarning("Taotie animation event/state timeout: "+State+" token="+ActionToken,this);
        void OnAnimationEvent(string e,int hash){
            if(!Active || (int)State<=0 || hash!=TaotieMotion.Hash(State))return;
            int token=ActionToken;
            // State hash rejects outgoing clips; set rejects repeated keys for current action.
            if(!seen.Add(e))return;
            switch(e){
                case "AE_BiteHit":if(State==TaotieState.Attack1){vfx.One(TaotieEffect.Bite,.5f,true);combat.Hit(TaotieAction.Bite,target);}break;
                case "AE_ClawHit":if(State==TaotieState.Attack2){vfx.One(TaotieEffect.ClawSlash,.5f,true);combat.Hit(TaotieAction.Claw,target);}break;
                case "AE_StartPull":if(State==TaotieState.DevourStart)skills.StartPull();break;
                case "AE_StopPull":if(State==TaotieState.DevourEnd)skills.StopPull(false);break;
                case "AE_DevourHit":if(State==TaotieState.DevourEnd)skills.Swallow();break;
                case "AE_PlayShockwave":if(State==TaotieState.Skill2)skills.LaunchShockwave();break;
                case "AE_StartDash":if(State==TaotieState.Skill3)skills.StartDash();break;
                case "AE_StopDash":if(State==TaotieState.Skill3)skills.StopDash();break;
                case "AE_StartAbsorbVFX":if(State==TaotieState.Skill4)skills.StartAbsorb();break;
                case "AE_Heal":if(State==TaotieState.Skill4)healEvent=true;break;
                case "AE_EnableDefense":if(State==TaotieState.Defense)health.Defending=true;break;
                // Defense closes at actual action end. Dodge i-frames use real-time window.
                case "AE_DisableDefense":case "AE_EnableInvincibility":case "AE_DisableInvincibility":break;
                case "AE_Jump":if(State==TaotieState.Jump&&!jumpIssued&&movement.Grounded){
                    jumpIssued=true;movement.Drive(plannedJumpVx,true);movement.Jump(Red?config.redJumpSpeed:config.jumpSpeed);}break;
                case "AE_FinishTurn":if(State==TaotieState.Turn)readyEvent=true;break;
                case "AE_FinishLanding":if(State==TaotieState.Landing)readyEvent=true;break;
                case "AE_ApplyEnrage":if(State==TaotieState.Enrage)readyEvent=true;break;
                case "AE_FinishDeath":if(State==TaotieState.Death)readyEvent=true;break;
                case "AE_FinishSpawn":if(State==TaotieState.Spawn)readyEvent=true;break;
                case "AE_FinishAction":
                    if(State!=TaotieState.Spawn&&State!=TaotieState.Death&&State!=TaotieState.Enrage&&State!=TaotieState.Turn&&State!=TaotieState.Jump&&State!=TaotieState.Landing)readyEvent=true;break;
            }
            if(token!=ActionToken)return; // no continuation after a synchronous interruption
        }
    }
}
