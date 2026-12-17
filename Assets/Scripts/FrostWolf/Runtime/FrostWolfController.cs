using UnityEngine;
using UnityEngine.Events;
namespace FrostGame.Enemies
{
    public enum WolfState { Spawn,Idle,Patrol,Alert,Chase,Return,Attack,Skill,Hurt,Defense,Dodge,Knockback,Stun,Dead }
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FrostWolfMovement),typeof(FrostWolfCombat),typeof(FrostWolfAI))]
    [RequireComponent(typeof(FrostWolfAttack),typeof(FrostWolfSkill),typeof(FrostWolfPackAI))]
    [RequireComponent(typeof(FrostWolfVFX),typeof(FrostWolfAnimation))]
    public sealed class FrostWolfController : MonoBehaviour,IDamageable
    {
        public FrostWolfData data;
        public EnemyHealthBar healthBar;
        public Collider2D[] hurtboxes;
        public UnityEvent<float,float> onHealthChanged=new UnityEvent<float,float>();
        public UnityEvent<int,int> onReward=new UnityEvent<int,int>();
        public UnityEvent onDeath=new UnityEvent();
        public FrostWolfData Data=>data;
        public FrostWolfMovement Movement{get;private set;} public FrostWolfCombat Combat{get;private set;}
        public FrostWolfAI AI{get;private set;} public FrostWolfAttack Attack{get;private set;}
        public FrostWolfSkill Skill{get;private set;} public FrostWolfPackAI Pack{get;private set;}
        public FrostWolfVFX VFX{get;private set;} public FrostWolfAnimation Animation{get;private set;}
        readonly EnemyVitals hp=new EnemyVitals();readonly SlowStatus slow=new SlowStatus();
        public bool IsAlive=>hp.Alive&&State!=WolfState.Dead&&isActiveAndEnabled;
        public Transform DamageTransform=>transform;
        public float CurrentHealth=>hp.Current;
        public WolfState State{get;private set;}
        public Vector2 Home{get;private set;}
        float entered,desiredX,defenseReady,dodgeReady,stunTime,knockX,dodgeStartX;bool dodgeLaunched;int mist,defenseFx;bool deathFx,rewarded,initialized;
        public bool CanDefend=>Time.time>=defenseReady;public bool CanDodge=>Time.time>=dodgeReady&&Movement.Grounded;
        float Elapsed=>Time.time-entered;
        const float SpriteContentWidth=3.3f,SpriteContentTop=2.24f;
        void Awake()
        {
            Movement=GetComponent<FrostWolfMovement>();Combat=GetComponent<FrostWolfCombat>();AI=GetComponent<FrostWolfAI>();Attack=GetComponent<FrostWolfAttack>();Skill=GetComponent<FrostWolfSkill>();Pack=GetComponent<FrostWolfPackAI>();VFX=GetComponent<FrostWolfVFX>();Animation=GetComponent<FrostWolfAnimation>();
            if(!data){Debug.LogError("FrostWolfData is required",this);enabled=false;}
        }
        void Start(){initialized=true;ResetWolf();}
        void OnEnable(){if(initialized&&data)ResetWolf();}
        void OnDisable(){if(Pack)Pack.Release(0);if(Skill&&VFX&&Movement&&Movement.Body)Skill.Cancel(this);}
        public void ResetWolf()
        {
            if(!data)return;Pack.Release(0);VFX.Stop(mist);VFX.Stop(defenseFx);Skill.Cancel(this);Home=transform.position;hp.Reset(data.maxHealth);slow.Clear();deathFx=rewarded=false;defenseReady=dodgeReady=0;mist=defenseFx=0;desiredX=0;
            if(hurtboxes!=null)foreach(var c in hurtboxes)if(c)c.enabled=true;
            Movement.Body.linearVelocity=Vector2.zero;Movement.Face(1);AI.ResetAI();Attack.ResetCooldown();Skill.ResetCooldown();Animation.ResetAnimation();
            State=WolfState.Idle;Enter(WolfState.Spawn);onHealthChanged?.Invoke(hp.Current,hp.Max);if(healthBar)healthBar.ResetHealth(hp.Current,hp.Max);
        }
        static bool Locomotion(WolfState state)=>state==WolfState.Idle||state==WolfState.Patrol||state==WolfState.Chase||state==WolfState.Return;
        public void SetLocomotion(WolfState state,float speed){if(!IsAlive||!Locomotion(State)||!Locomotion(state))return;if(State!=state)Enter(state);desiredX=speed;}
        public void BeginSkill(Vector2 landing){Enter(WolfState.Skill);Skill.Begin(this,landing);}
        public void Enter(WolfState next)
        {
            if(State==WolfState.Dead&&next!=WolfState.Dead)return;
            if(State==WolfState.Attack||State==WolfState.Skill)Pack.Release(data.packGap);
            if(State==WolfState.Skill)Skill.Cancel(this);
            VFX.Stop(defenseFx);defenseFx=0;
            bool ambient=next==WolfState.Idle||next==WolfState.Patrol||next==WolfState.Alert;
            if(!ambient){VFX.Stop(mist);mist=0;}
            State=next;entered=Time.time;desiredX=0;Movement.Stop();
            string clip=next==WolfState.Patrol||next==WolfState.Return?"Walk":next==WolfState.Chase?"Run":next==WolfState.Dead?"Die":next.ToString();
            Animation.Play(clip,true);
            switch(next)
            {
                case WolfState.Idle:case WolfState.Patrol:case WolfState.Alert:
                    if(mist==0)mist=VFX.Play(FrostFX.FrostMist,transform.position,transform);break;
                case WolfState.Attack:Attack.Begin(this);break;
                case WolfState.Defense:defenseReady=Time.time+data.defenseCooldown;defenseFx=VFX.Play(FrostFX.Defense,transform.position+new Vector3(Movement.Facing*.65f,.6f),null,data.defenseDuration,Movement.Facing);break;
                case WolfState.Dodge:dodgeReady=Time.time+data.dodgeCooldown;dodgeStartX=Movement.Body.position.x;dodgeLaunched=false;break;
                case WolfState.Dead:
                    if(hurtboxes!=null)foreach(var c in hurtboxes)if(c)c.enabled=false;
                    if(!rewarded){rewarded=true;onReward?.Invoke(data.experience,Random.Range(data.goldMin,data.goldMax+1));onDeath?.Invoke();}
                    PlayerBehaviorTracker.Save();break;
            }
        }
        void Update()
        {
            if(!initialized||!data)return;
            if(healthBar)healthBar.SetVisible(State!=WolfState.Dead && AI.Target!=null);
            float t=Elapsed;
            if(Locomotion(State)){AI.Tick(this);return;}
            switch(State)
            {
                case WolfState.Spawn:if(t>=data.spawnSeconds)Enter(WolfState.Idle);break;
                case WolfState.Alert:if(t>=data.alertSeconds)Enter(WolfState.Idle);break;
                case WolfState.Attack:if(Attack.Tick(this,t))Enter(WolfState.Idle);break;
                case WolfState.Skill:if(Skill.Tick(this,t))Enter(WolfState.Idle);break;
                case WolfState.Hurt:if(t>=data.hurtDuration)Enter(WolfState.Idle);break;
                case WolfState.Defense:if(t>=data.defenseDuration)Enter(WolfState.Idle);break;
                case WolfState.Dodge:if(t>=data.dodgeDuration)Enter(WolfState.Idle);break;
                case WolfState.Knockback:if(t>=data.knockbackDuration)Enter(WolfState.Idle);break;
                case WolfState.Stun:if(t>=stunTime)Enter(WolfState.Idle);break;
                case WolfState.Dead:if(t>=data.dieDuration)DeathVFXEvent();if(t>=data.dieDuration+Mathf.Max(3,data.corpseSeconds))Destroy(gameObject);break;
            }
        }
        void LateUpdate()
        {
            if(!healthBar||Movement==null||!Movement.visual)return;
            var visual=Movement.visual;
            float rootScaleX=Mathf.Max(.0001f,Mathf.Abs(transform.lossyScale.x));
            float rootScaleY=Mathf.Max(.0001f,Mathf.Abs(transform.lossyScale.y));
            float visualScaleX=Mathf.Abs(visual.lossyScale.x);
            float visualScaleY=Mathf.Abs(visual.lossyScale.y);
            float canvasScaleX=SpriteContentWidth*visualScaleX/(1024f*rootScaleX);
            float canvasScaleY=SpriteContentWidth*visualScaleX/(1024f*rootScaleY);
            healthBar.transform.localScale=new Vector3(canvasScaleX,canvasScaleY,canvasScaleX);
            float barHeight=256f*canvasScaleY*rootScaleY;
            Vector3 position=healthBar.transform.position;
            position.x=visual.position.x;
            position.y=visual.position.y+SpriteContentTop*visualScaleY+.12f+barHeight*.5f;
            position.z=transform.position.z;
            healthBar.transform.position=position;
        }
        void FixedUpdate()
        {
            if(!initialized||!data)return;
            if(Locomotion(State)){Movement.Move(desiredX*slow.Multiplier);return;}
            switch(State)
            {
                case WolfState.Skill:Skill.FixedTick(this);break;
                case WolfState.Dodge:
                    if(!dodgeLaunched&&Elapsed>=.08f){dodgeLaunched=true;if(Movement.Grounded&&Movement.CanWalk(-Movement.Facing)){float hop=.30f;float g=Mathf.Abs(Physics2D.gravity.y*Movement.Body.gravityScale);Movement.Launch(new Vector2(0,g*hop*.5f));}}
                    if(dodgeLaunched&&Mathf.Abs(Movement.Body.position.x-dodgeStartX)<data.dodgeDistance&&Elapsed<data.dodgeDuration-.04f)Movement.Move(-Movement.Facing*data.dodgeDistance/Mathf.Max(.05f,data.dodgeDuration-.12f),true);else Movement.Stop();break;
                case WolfState.Knockback:Movement.Move(knockX,true);break;
                default:Movement.Stop();break;
            }
        }
        public bool ReceiveDamage(DamagePacket packet)
        {
            if(!IsAlive)return false;
            if(State==WolfState.Dodge&&Elapsed>=.08f&&Elapsed<.08f+data.dodgeInvulnerability&&dodgeLaunched)return false;
            float resist=packet.Element==ElementType.Ice?data.iceResistance:packet.Element==ElementType.Fire?data.fireResistance:0;
            bool guard=State==WolfState.Defense&&CombatQuery.Away(transform.position,packet.Origin,Movement.Facing)==Movement.Facing;
            float amount=hp.Apply(CombatQuery.Calculate(packet,data.armor,resist,guard?data.defenseReduction:0));if(amount<=0)return false;
            onHealthChanged?.Invoke(hp.Current,hp.Max);if(healthBar)healthBar.SetHealth(hp.Current,hp.Max);VFX.Play(FrostFX.Impact,transform.position+Vector3.up*.65f);
            if(!hp.Alive){Enter(WolfState.Dead);return true;}
            slow.Add(packet.Slow*(packet.Element==ElementType.Ice?1-Mathf.Clamp01(data.iceResistance):1),packet.SlowSeconds);
            if(packet.StunSeconds>0){stunTime=Mathf.Max(State==WolfState.Stun?stunTime-Elapsed:0,packet.StunSeconds*(1-data.stunResistance));Enter(WolfState.Stun);}
            else if(State==WolfState.Stun)return true;
            else if(packet.Knockback>0&&!guard){knockX=CombatQuery.Away(packet.Origin,transform.position,-Movement.Facing)*data.knockbackDistance*(1-data.knockbackResistance)/Mathf.Max(.05f,data.knockbackDuration);Enter(WolfState.Knockback);if(Movement.Grounded&&Movement.CanWalk(knockX>=0?1:-1))Movement.Launch(new Vector2(0,Mathf.Abs(Physics2D.gravity.y*Movement.Body.gravityScale)*.15f));}
            else if(!guard)Enter(WolfState.Hurt);
            return true;
        }
        public void AttackVFXEvent()=>Attack.Visual(this);
        public void AttackHitEvent()=>Attack.Hit(this);
        public void SkillLaunchEvent()=>Skill.Launch(this);
        public void SkillLandingEvent()=>Skill.RequestHit(this);
        public void DeathVFXEvent(){if(State!=WolfState.Dead||deathFx)return;deathFx=true;VFX.Play(FrostFX.Death,transform.position);}
    }
}
