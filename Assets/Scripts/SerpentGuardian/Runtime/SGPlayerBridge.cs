using UnityEngine;
using UnityEngine.Events;
using System;

namespace SG
{
    // Attach to the Player root. Call Report... from real player actions, once per action.
    public sealed class SGPlayerBridge : MonoBehaviour, ICombatReceiver
    {
        public static SGPlayerBridge Active {get;private set;}
        [SerializeField] private bool useDemoHealth=true;
        [SerializeField, Min(1)] private float demoMaxHealth=200;
        [SerializeField] private UnityEvent<float> onDamage=new UnityEvent<float>();
        public event Action<float> Damaged;
        public float DemoHealth {get;private set;}
        public bool Alive {get;private set;}=true;
        public float LastAttackTime {get;private set;}=-100;
        public bool LastAttackRanged {get;private set;}
        public bool Blocking {get;private set;}
        public bool Dodging {get;private set;}
        public bool AttackWindup {get;private set;}
        private void Awake(){DemoHealth=demoMaxHealth;}
        private void OnEnable(){Active=this;}
        private void OnDisable(){if(Active==this)Active=null;}
        public void ReportMelee()=>Attack(false);
        public void ReportRanged()=>Attack(true);
        private void Attack(bool ranged){LastAttackTime=Time.time;LastAttackRanged=ranged;AttackWindup=false;PlayerBehaviorMemory.Ensure().Observe(ranged?PlayerHabit.Ranged:PlayerHabit.Melee);}
        public void ReportJump()=>PlayerBehaviorMemory.Ensure().Observe(PlayerHabit.Jump);
        public void SetAttackWindup(bool active)=>AttackWindup=active;
        public void SetBlocking(bool active){if(active&&!Blocking)PlayerBehaviorMemory.Ensure().Observe(PlayerHabit.Block);Blocking=active;}
        public void SetDodging(bool active){if(active&&!Dodging)PlayerBehaviorMemory.Ensure().Observe(PlayerHabit.Dodge);Dodging=active;}
        public void SetAlive(bool alive)=>Alive=alive;
        public HitResult ReceiveHit(CombatHit hit)
        {
            if(!Alive||hit.damage<=0)return HitResult.Miss;
            if(Dodging)return HitResult.Evaded;
            float amount=hit.damage*(Blocking&&!hit.unblockable?.25f:1f);
            if(useDemoHealth){DemoHealth=Mathf.Max(0,DemoHealth-amount);if(DemoHealth==0)Alive=false;}
            onDamage.Invoke(amount);
            Damaged?.Invoke(amount);
            return !Alive?HitResult.Killed:Blocking&&!hit.unblockable?HitResult.Blocked:HitResult.Hit;
        }
        public void ResetDemo(){DemoHealth=demoMaxHealth;Alive=true;Blocking=Dodging=AttackWindup=false;}
    }
}
