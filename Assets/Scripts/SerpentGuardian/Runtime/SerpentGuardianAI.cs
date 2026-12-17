using System.Collections.Generic;
using BossUI;
using UnityEngine;

namespace SG
{
    [RequireComponent(typeof(Rigidbody2D),typeof(SGAnimation),typeof(SGVfx))]
    public sealed class SerpentGuardianAI : MonoBehaviour,ICombatReceiver
    {
        public SGSettings settings;
        public SharedWorldHealthBar healthBar;
        public LayerMask groundMask; // Assign Ground layer; zero disables probes.
        public Transform targetOverride; // Optional explicit SGPlayerBridge on root.
        public bool learn=true;
        public bool autoDestroyCorpse=false;
        public float corpseLifetime=6;
        public float Health {get;private set;}
        public ActionId State {get;private set;}
        public bool Dead=>State==ActionId.Die;
        public bool Engaged=>alerted && !Dead;
        private Rigidbody2D body;private SGAnimation anim;private SGVfx vfx;private SGPlayerBridge player;
        private PlayerBehaviorMemory memory;private float elapsed,thinkAt,readyAt,homeX,velocityX,counterUntil;
        private int frame,facing=1,patrolDir=1;private bool alerted,farContext,recordAction;private float reward;
        private float[] cooldown=new float[17];private SGVfxPlayback warning,guardEffect;
        private readonly List<ActionId> choices=new List<ActionId>(12);private readonly List<float> scores=new List<float>(12);
        private float Distance=>player?Mathf.Abs(player.transform.position.x-transform.position.x):float.PositiveInfinity;
        private bool SameHeight=>player&&Mathf.Abs(player.transform.position.y-transform.position.y)<=settings.verticalTolerance;
        private bool Guard=>State==ActionId.Defense&&frame>=3&&frame<=6;
        private bool Parrying=>State==ActionId.Parry&&frame>=3&&frame<=5;
        private bool Evading=>State==ActionId.Dodge&&frame>=3&&frame<=6;
        private void Awake()
        {
            body=GetComponent<Rigidbody2D>();anim=GetComponent<SGAnimation>();vfx=GetComponent<SGVfx>();
            if(!settings)settings=ScriptableObject.CreateInstance<SGSettings>();
            memory=PlayerBehaviorMemory.Ensure();homeX=transform.position.x;Health=settings.maxHealth;
        }
        private void Start(){if(healthBar)healthBar.ResetHealth(Health,settings.maxHealth);Begin(ActionId.Spawn);}
        private void OnDisable(){if(warning)warning.Stop();warning=null;if(guardEffect)guardEffect.Stop();guardEffect=null;if(body)body.linearVelocity=new Vector2(0,body.linearVelocity.y);velocityX=0;}
        private void Update()
        {
            if(Dead)return;
            player=targetOverride?targetOverride.GetComponentInParent<SGPlayerBridge>():SGPlayerBridge.Active;
            elapsed+=Time.deltaTime;
            if(State!=ActionId.Idle&&State!=ActionId.Move)
            {
                int next=Mathf.Min(SGAnimation.Frames(State),Mathf.FloorToInt(elapsed*SGAnimation.Fps(State))+1);
                while(frame<next&&!Dead){frame++;OnFrame(State,frame);}
                if(elapsed>=SGAnimation.Duration(State)){Finish(true);readyAt=Time.time+settings.recovery;Begin(ActionId.Idle);}
                return;
            }
            if(Time.time<readyAt){velocityX=0;return;}
            if(Time.time<thinkAt)return;thinkAt=Time.time+settings.thinkInterval;
            Think();
        }
        private void FixedUpdate()
        {
            if(!body)return;
            float x=Dead?0:velocityX;
            if(Mathf.Abs(x)>.01f&&groundMask.value!=0)
            {
                float dir=Mathf.Sign(x);Vector2 p=body.position;
                bool ledge=!Physics2D.Raycast(p+new Vector2(dir*.8f,.25f),Vector2.down,1.1f,groundMask);
                bool wall=Physics2D.Raycast(p+new Vector2(0,.75f),Vector2.right*dir, .85f,groundMask);
                if(ledge||wall){x=0;if(!alerted)patrolDir=-patrolDir;}
            }
            body.linearVelocity=new Vector2(x,body.linearVelocity.y);
        }
        private void Think()
        {
            bool valid=player&&player.Alive&&SameHeight;
            if(!valid||Distance>(alerted?settings.loseRange:settings.aggroRange))alerted=false;else alerted=true;
            if(!alerted){Patrol();return;}
            Face(player.transform.position.x-transform.position.x);
            float dist=Distance;bool far=dist>settings.attackRange;
            if(dist>settings.skillRange){Move(facing*settings.chaseSpeed);return;}
            if(counterUntil>Time.time&&!far){counterUntil=0;Begin(ActionId.CounterAttack);return;}
            var response=AdaptiveBrain.For(this).EvaluateDecision(player.transform,dist,
                Health/Mathf.Max(1f,settings.maxHealth),settings.attackRange,
                Time.time>=cooldown[(int)ActionId.Dodge] && groundMask.value!=0,
                !far && Time.time>=cooldown[(int)ActionId.CounterAttack],false);
            if(response==LearnedAction.Dodge){Begin(ActionId.Dodge);return;}
            if(response==LearnedAction.Counter){Begin(ActionId.CounterAttack);return;}
            choices.Clear();scores.Clear();
            float melee=learn?memory.Habit(PlayerHabit.Melee):0,ranged=learn?memory.Habit(PlayerHabit.Ranged):0,
                dodge=learn?memory.Habit(PlayerHabit.Dodge):0,block=learn?memory.Habit(PlayerHabit.Block):0,jump=learn?memory.Habit(PlayerHabit.Jump):0;
            bool threat=player.AttackWindup||Time.time-player.LastAttackTime<.28f;
            if(!far){Offer(ActionId.Attack,1.15f,far);Offer(ActionId.SweepAttack,.72f+jump*.5f+dodge*.3f,far);Offer(ActionId.HeavyAttack,.64f+block*.9f,far);Offer(ActionId.ComboAttack,.52f+dodge*.45f,far);}
            Offer(ActionId.Skill,far?1.15f+ranged*.6f:.42f,far);
            if(!far&&Health/settings.maxHealth<=settings.specialHealthThreshold)Offer(ActionId.SpecialAttack,.82f+block*.5f,far);
            if(!far||threat){Offer(ActionId.Defense,.22f+melee*.8f+(threat?.85f:0),far);Offer(ActionId.Parry,.12f+melee*.8f+(threat&&!player.LastAttackRanged?1f:0),far);Offer(ActionId.Dodge,.17f+ranged*.6f+(threat?.65f:0),far);}
            // Chance to close distance instead of firing every time it is available.
            if(far&&(!threat&&Random.value<.48f||choices.Count==0)){Move(facing*settings.chaseSpeed);return;}
            if(choices.Count==0){BeginIdle();return;}
            int selected=0;
            if(Random.value<settings.exploration)selected=Random.Range(0,choices.Count);
            else{float total=0;foreach(float score in scores)total+=score;float pick=Random.value*total;for(int i=0;i<scores.Count;i++){pick-=scores[i];if(pick<=0||i==scores.Count-1){selected=i;break;}}}
            Begin(choices[selected]);
        }
        private void Offer(ActionId id,float score,bool far)
        {if(Time.time<cooldown[(int)id])return;choices.Add(id);scores.Add(Mathf.Max(.05f,score+(learn?memory.LearnedBonus(id,far):0)));}
        private void Patrol(){if(settings.patrolRadius<=0){BeginIdle();return;}if(transform.position.x>=homeX+settings.patrolRadius)patrolDir=-1;else if(transform.position.x<=homeX-settings.patrolRadius)patrolDir=1;Face(patrolDir);Move(patrolDir*settings.patrolSpeed);}
        private void Face(float dx){if(Mathf.Abs(dx)>.05f){facing=dx>0?1:-1;anim.Face(facing);}}
        private void Move(float x){if(State!=ActionId.Move)Begin(ActionId.Move);velocityX=x;}
        private void BeginIdle(){if(State!=ActionId.Idle)Begin(ActionId.Idle);velocityX=0;}
        private bool IsLearnable(ActionId id)=>(int)id>=(int)ActionId.Attack&&(int)id<=(int)ActionId.Dodge||id==ActionId.Skill||id==ActionId.SpecialAttack;
        private void Begin(ActionId id)
        {
            if(warning)warning.Stop();warning=null;if(guardEffect)guardEffect.Stop();guardEffect=null;
            State=id;elapsed=0;frame=1;velocityX=0;anim.Play(id);
            farContext=Distance>settings.attackRange;reward=0;recordAction=learn&&IsLearnable(id);
            float cd=id==ActionId.HeavyAttack?settings.heavyCooldown:id==ActionId.ComboAttack?settings.comboCooldown:id==ActionId.Skill?settings.skillCooldown:id==ActionId.SpecialAttack?settings.specialCooldown:id==ActionId.Dodge?settings.dodgeCooldown:id==ActionId.Defense||id==ActionId.Parry?settings.guardCooldown:1.1f;
            if(IsLearnable(id))cooldown[(int)id]=Time.time+cd;
            if(id==ActionId.HeavyAttack||id==ActionId.SpecialAttack)warning=vfx.Spawn(21,transform.position+Vector3.right*facing*1.5f,facing,(id==ActionId.HeavyAttack?7f:12f)/SGAnimation.Fps(id));
        }
        private void Finish(bool completed)
        {
            if(recordAction&&memory){if(reward==0)reward=completed?-.25f:-.12f;memory.Record(State,farContext,reward);}recordAction=false;
            if(warning)warning.Stop();warning=null;if(guardEffect)guardEffect.Stop();guardEffect=null;velocityX=0;
        }
        private void OnFrame(ActionId id,int f)
        {
            switch(id)
            {
                case ActionId.Attack: if(f==4)velocityX=facing*1.6f;if(f==5){Strike(settings.attackDamage,settings.attackRange,18);velocityX=0;}break;
                case ActionId.SweepAttack:if(f==5)Strike(settings.sweepDamage,settings.attackRange*1.2f,17);break;
                case ActionId.HeavyAttack:if(f==8)Strike(settings.heavyDamage,settings.attackRange*1.12f,20,true);break;
                case ActionId.ComboAttack:if(f==5)Strike(settings.comboDamage,settings.attackRange,18);if(f==8)Strike(settings.comboDamage,settings.attackRange*1.2f,17);if(f==13)Strike(settings.comboDamage*1.5f,settings.attackRange,20,true);break;
                case ActionId.Defense:if(f==3)guardEffect=vfx.Spawn(19,transform.position+new Vector3(facing*.65f,1.45f,0),facing);break;
                case ActionId.Parry:if(f==4)guardEffect=vfx.Spawn(19,transform.position+new Vector3(facing*.7f,1.45f,0),facing,.35f);break;
                case ActionId.CounterAttack:if(f==5)velocityX=facing*1.6f;if(f==6){Strike(settings.counterDamage,settings.attackRange,18);velocityX=0;}if(f==9)Strike(settings.counterDamage*.65f,settings.attackRange,17);break;
                case ActionId.Dodge:if(f==3)velocityX=-facing*settings.retreatSpeed;if(f==7)velocityX=0;break;
                case ActionId.Knockback:if(f==6)velocityX=0;break;
                case ActionId.Skill:if(f==9)Strike(settings.skillDamage,settings.skillRange,18,false,true);break;
                case ActionId.SpecialAttack:if(f==8)Strike(settings.specialDamage*.65f,settings.attackRange*1.35f,17);if(f==13)Strike(settings.specialDamage,settings.attackRange*1.4f,20,true);break;
            }
        }
        private void Strike(float damage,float range,int effect,bool unblockable=false,bool ranged=false)
        {
            Vector3 p=transform.position+new Vector3(facing*(ranged?range*.5f:1.25f),effect==20?.65f:1.35f,0);
            vfx.Spawn(effect,p,facing);
            if(!player||!player.Alive||!SameHeight||Distance>range)return;
            float dx=player.transform.position.x-transform.position.x;
            if(dx*facing<-.2f)return;
            // Obstacle test uses Ground layer only; do not assign Player/Enemy layers to this mask.
            if(groundMask.value!=0&&Physics2D.Linecast(transform.position+Vector3.up*.8f,player.transform.position+Vector3.up*.8f,groundMask))return;
            HitResult result=player.ReceiveHit(new CombatHit(damage,transform.position,0,unblockable,ranged));
            if(result==HitResult.Hit||result==HitResult.Killed){reward=Mathf.Clamp(reward+.55f,-1,1);if(effect!=20)vfx.Spawn(20,player.transform.position+Vector3.up*.8f,facing);}
            else if(result==HitResult.Blocked)reward=Mathf.Clamp(reward+.1f,-1,1);else if(result==HitResult.Evaded)reward=Mathf.Clamp(reward-.35f,-1,1);
        }
        public HitResult ReceiveHit(CombatHit hit)
        {
            if(Dead||Health<=0||hit.damage<=0||float.IsNaN(hit.damage)||float.IsInfinity(hit.damage))return HitResult.Miss;
            if(Evading){reward=.8f;return HitResult.Evaded;}
            bool front=(hit.origin.x-transform.position.x)*facing>=-.15f;
            if(front&&!hit.unblockable&&Parrying&&!hit.ranged){reward=1;counterUntil=Time.time+settings.counterWindow;vfx.Spawn(20,transform.position+new Vector3(facing*.8f,1.4f,0),facing);return HitResult.Parried;}
            bool blocked=front&&!hit.unblockable&&Guard;
            Health=Mathf.Max(0,Health-hit.damage*(blocked?settings.blockDamageMultiplier:1));if(healthBar)healthBar.SetHealth(Health,settings.maxHealth);
            if(Health<=0){reward=Mathf.Min(reward,-.5f);Finish(false);Begin(ActionId.Die);body.linearVelocity=new Vector2(0,body.linearVelocity.y);if(autoDestroyCorpse)Destroy(gameObject,Mathf.Max(corpseLifetime,SGAnimation.Duration(ActionId.Die)));return HitResult.Killed;}
            if(blocked){reward=Mathf.Max(reward,.65f);counterUntil=Time.time+settings.counterWindow;return HitResult.Blocked;}
            // Heavy/special gain poise, but a sufficiently strong knockback still interrupts them.
            if(State==ActionId.HeavyAttack||State==ActionId.SpecialAttack){if(hit.knockback<settings.knockbackThreshold)return HitResult.Hit;}
            Finish(false);counterUntil=0;Face(hit.origin.x-transform.position.x);
            if(hit.knockback>=settings.knockbackThreshold){Begin(ActionId.Knockback);velocityX=-facing*Mathf.Min(hit.knockback,8);}
            else Begin(ActionId.Hurt);
            return HitResult.Hit;
        }
        public void Heal(float amount){if(Dead||amount<=0)return;Health=Mathf.Min(settings.maxHealth,Health+amount);if(healthBar)healthBar.SetHealth(Health,settings.maxHealth);}
        public void Respawn(Vector3 position){Finish(false);transform.position=position;body.position=position;body.linearVelocity=Vector2.zero;homeX=position.x;Health=settings.maxHealth;alerted=false;counterUntil=readyAt=thinkAt=0;System.Array.Clear(cooldown,0,cooldown.Length);if(healthBar)healthBar.ResetHealth(Health,settings.maxHealth);Begin(ActionId.Spawn);}
        [ContextMenu("Test / Take 50 Damage")]
        private void TestDamage(){if(Application.isPlaying)ReceiveHit(new CombatHit(50,transform.position+Vector3.right*facing));}
        [ContextMenu("Test / Knockback")]
        private void TestKnockback(){if(Application.isPlaying)ReceiveHit(new CombatHit(20,transform.position+Vector3.right*facing,5,true));}
        [ContextMenu("Test / Kill")]
        private void TestKill(){if(Application.isPlaying)ReceiveHit(new CombatHit(999999,transform.position+Vector3.right*facing,0,true));}
    }
}
