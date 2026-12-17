using System.Collections.Generic;
using UnityEngine;
namespace TaotieBoss {
    public class TaotieCombat : MonoBehaviour {
        [SerializeField] TaotieHitbox biteHitbox,clawHitbox,dashHitbox;
        TaotieConfig config;TaotieHealth health;TaotieMovement movement;TaotieVFX vfx;
        readonly Dictionary<TaotieAction,float> readyAt=new Dictionary<TaotieAction,float>();
        readonly Queue<TaotieAction> combo=new Queue<TaotieAction>();
        float rageComboReady;
        public TaotieAction? LastAction {get;private set;}
        // Thủ, né và hồi máu không xóa lịch sử đòn tấn công gần nhất.
        public TaotieAction? LastAttack {get;private set;}
        public bool HitThisAction {get;private set;}
        public bool Ready=>biteHitbox && biteHitbox.Ready && clawHitbox && clawHitbox.Ready && dashHitbox && dashHitbox.Ready;
        public void Initialize(TaotieConfig c,TaotieHealth h,TaotieMovement m,TaotieVFX v){config=c;health=h;movement=m;vfx=v;ResetCombat();}
        public void ResetCombat(){readyAt.Clear();combo.Clear();rageComboReady=0;LastAction=LastAttack=null;HitThisAction=false;}
        public bool Available(TaotieAction a)=>!readyAt.TryGetValue(a,out float t)||Time.time>=t;
        public void Begin(TaotieAction a){
            if (a != TaotieAction.Defense && a != TaotieAction.Dodge && a != TaotieAction.Heal)
                LastAttack = a;
            LastAction=a;HitThisAction=false;biteHitbox.ResetCast();clawHitbox.ResetCast();dashHitbox.ResetCast();
        }
        public void Cooldown(TaotieAction a){readyAt[a]=Time.time+config.Get(a).Cooldown(health.Red);}
        public bool Hit(TaotieAction a,ITaotieTarget t){
            var box=a==TaotieAction.Bite?biteHitbox:a==TaotieAction.Claw?clawHitbox:dashHitbox;
            float k=a==TaotieAction.Bite?2:a==TaotieAction.Claw?4:7;
            if(!box.TryHit(t,config.Damage(config.Get(a).damageMultiplier,health.Red),new Vector2(movement.Facing*k,1)))return false;
            RegisterHit(t);return true;
        }
        public void RegisterHit(ITaotieTarget t){HitThisAction=true;if(t!=null && t.Hurtbox)vfx.Impact(t.Hurtbox.bounds.center);}
        public void ClearCombo()=>combo.Clear();
        public bool TryNext(out TaotieAction a){
            if(combo.Count>0){a=combo.Dequeue();return true;}a=default;return false;
        }
        public void PlanCombo(TaotieAction opener){
            combo.Clear();if(Random.value>config.comboChance)return;
            switch(opener){
                case TaotieAction.Bite:
                    combo.Enqueue(TaotieAction.Claw);
                    combo.Enqueue(Random.value<.5f?TaotieAction.Bite:TaotieAction.Shockwave);break;
                case TaotieAction.Claw:combo.Enqueue(TaotieAction.Devour);combo.Enqueue(TaotieAction.Bite);break;
                case TaotieAction.Dash:
                    if(health.Red && Time.time>=rageComboReady){
                        rageComboReady=Time.time+config.comboCooldown;
                        combo.Enqueue(TaotieAction.Claw);combo.Enqueue(TaotieAction.Devour);combo.Enqueue(TaotieAction.Shockwave);
                    }else{combo.Enqueue(TaotieAction.Bite);combo.Enqueue(TaotieAction.Claw);}
                    break;
            }
        }
    }
}
