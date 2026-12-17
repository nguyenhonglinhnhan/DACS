using UnityEngine;
namespace FrostGame.Enemies
{
    public sealed class FrostWolfAI : MonoBehaviour
    {
        public LayerMask playerMask;
        public Transform explicitTarget;
        public Transform Target {get;private set;}
        IDamageable receiver;
        float nextDecision,nextScan,patrolPauseUntil,lastSeen;
        int patrolDirection=1;
        bool returning,holdingAttackDistance;
        public void ResetAI(){Target=null;receiver=null;returning=holdingAttackDistance=false;nextDecision=nextScan=patrolPauseUntil=lastSeen=0;patrolDirection=1;}
        bool Valid()=>Target&&receiver!=null&&receiver.IsAlive;
        void Scan(FrostWolfController wolf)
        {
            if(Time.time<nextScan)return;nextScan=Time.time+.25f;var d=wolf.Data;
            if(explicitTarget){foreach(var c in explicitTarget.GetComponentsInParent<MonoBehaviour>())if(c is IDamageable r&&r.IsAlive&&Vector2.Distance(wolf.transform.position,r.DamageTransform.position)<=d.detectionRange&&wolf.Movement.ClearLine((Vector2)r.DamageTransform.position+Vector2.up*.5f)){Target=r.DamageTransform;receiver=r;return;}}
            float best=d.detectionRange;Transform chosen=null;IDamageable chosenReceiver=null;
            foreach(var col in Physics2D.OverlapCircleAll(wolf.transform.position,d.detectionRange,playerMask))
            {
                var candidate=CombatQuery.Find(col);if(candidate==null||!candidate.IsAlive||ReferenceEquals(candidate,wolf)||!candidate.DamageTransform)continue;
                var delta=(Vector2)(candidate.DamageTransform.position-wolf.transform.position);float dist=delta.magnitude;
                if(dist>best||Mathf.Abs(delta.y)>d.verticalDetection||!wolf.Movement.ClearLine(col.bounds.center))continue;
                best=dist;chosen=candidate.DamageTransform;chosenReceiver=candidate;
            }
            if(chosen){Target=chosen;receiver=chosenReceiver;}
        }
        public void Tick(FrostWolfController wolf)
        {
            var d=wolf.Data;var m=wolf.Movement;
            if(!m.Grounded){wolf.SetLocomotion(WolfState.Idle,0);return;}
            if(returning)
            {
                if(!Valid())
                {
                    Target=null;receiver=null;Scan(wolf);
                }
                if(Valid())
                {
                    returning=false;holdingAttackDistance=false;lastSeen=Time.time;
                    PlayerBehaviorTracker.RecordEncounter();wolf.Enter(WolfState.Alert);return;
                }
                float dx=wolf.Home.x-transform.position.x;
                if(Mathf.Abs(dx)<.35f){returning=false;patrolPauseUntil=Time.time+d.patrolPause;wolf.SetLocomotion(WolfState.Idle,0);return;}
                int dir=dx>0?1:-1;
                if(!m.CanWalk(dir)){returning=false;patrolPauseUntil=Time.time+d.patrolPause;wolf.SetLocomotion(WolfState.Idle,0);return;}
                m.Face(dir);wolf.SetLocomotion(WolfState.Return,dir*d.walkSpeed);return;
            }
            if(!Valid()){Target=null;receiver=null;holdingAttackDistance=false;Scan(wolf);if(Valid()){lastSeen=Time.time;PlayerBehaviorTracker.RecordEncounter();wolf.Enter(WolfState.Alert);return;}}
            if(!Valid())
            {
                if(Time.time<patrolPauseUntil){wolf.SetLocomotion(WolfState.Idle,0);return;}
                if(Mathf.Abs(transform.position.x-wolf.Home.x)>=d.patrolRange&&Mathf.Sign(transform.position.x-wolf.Home.x)==patrolDirection||!m.CanWalk(patrolDirection))
                {patrolDirection=-patrolDirection;patrolPauseUntil=Time.time+d.patrolPause;wolf.SetLocomotion(WolfState.Idle,0);return;}
                m.Face(patrolDirection);wolf.SetLocomotion(WolfState.Patrol,patrolDirection*d.walkSpeed);return;
            }
            Vector2 delta=(Vector2)(Target.position-transform.position);float dist=Mathf.Abs(delta.x);int dirTo=delta.x>=0?1:-1;
            if(delta.magnitude>d.chaseRange||Vector2.Distance(wolf.Home,transform.position)>d.chaseRange||Mathf.Abs(delta.y)>d.verticalDetection*1.5f)
            {Target=null;receiver=null;holdingAttackDistance=false;returning=true;wolf.SetLocomotion(WolfState.Idle,0);return;}
            m.Face(dirTo);bool line=m.ClearLine((Vector2)Target.position+Vector2.up*.5f);
            if(line)lastSeen=Time.time;else if(Time.time-lastSeen>d.lostSightSeconds){Target=null;receiver=null;holdingAttackDistance=false;returning=true;wolf.SetLocomotion(WolfState.Idle,0);return;}
            if(Time.time>=nextDecision)
            {
                nextDecision=Time.time+Mathf.Max(.05f,d.decisionInterval);
                var response=d.adaptiveAI ? AdaptiveBrain.For(this).EvaluateDecision(Target,dist,
                    wolf.CurrentHealth/Mathf.Max(1f,d.maxHealth),d.attackRange,
                    wolf.CanDodge && m.CanWalk(-dirTo),wolf.Attack.Ready && dist<=d.attackRange,false)
                    : LearnedAction.Default;
                if(line && Mathf.Abs(delta.y)<=d.attackHeight && response==LearnedAction.Dodge)
                {wolf.Enter(WolfState.Dodge);return;}
                if(line && Mathf.Abs(delta.y)<=d.attackHeight && response==LearnedAction.Counter && wolf.Pack.TryReserve(Target))
                {wolf.Enter(WolfState.Attack);return;}
                var p=PlayerBehaviorTracker.Profile;float a=d.adaptiveAI?d.adaptationStrength:0;
                // Bounded historical weights; no reading of current inputs or guaranteed counters.
                float skillChance=AdaptiveEnemyPolicy.PounceChance(p,a);
                if(line&&wolf.Skill.Plan(wolf,Target.position,out var landing)&&Random.value<skillChance&&wolf.Pack.TryReserve(Target))
                {wolf.BeginSkill(landing);return;}
                if(line&&dist<=d.attackRange&&Mathf.Abs(delta.y)<=d.attackHeight)
                {
                    float roll=Random.value;float defenseChance=AdaptiveEnemyPolicy.GuardChance(p,a);float dodgeChance=AdaptiveEnemyPolicy.DodgeChance(p,a);
                    if(roll<defenseChance&&wolf.CanDefend){wolf.Enter(WolfState.Defense);return;}
                    if(roll<defenseChance+dodgeChance&&wolf.CanDodge&&m.CanWalk(-dirTo)){wolf.Enter(WolfState.Dodge);return;}
                    if(wolf.Attack.Ready&&wolf.Pack.TryReserve(Target)){wolf.Enter(WolfState.Attack);return;}
                }
            }
            // Pack members not holding the attack token wait or approach without overlapping the target.
            if(dist<=d.attackRange*.8f)holdingAttackDistance=true;
            else if(dist>=d.attackRange*.95f)holdingAttackDistance=false;
            if(holdingAttackDistance||!m.CanWalk(dirTo))wolf.SetLocomotion(WolfState.Idle,0);
            else wolf.SetLocomotion(WolfState.Chase,dirTo*d.runSpeed*wolf.Pack.SpeedFactor(d.packRadius,d.packSpeedBonus));
        }
    }
}
