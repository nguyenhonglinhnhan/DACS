using System;
using UnityEngine;
namespace TaotieBoss {
    public class TaotieHealth : MonoBehaviour {
        [SerializeField] Collider2D chestWeakPoint;
        // Vùng ngực chỉ tính thưởng lúc miệng ngực mở và thực sự chạm đòn của Player.
        public void ReceivePlayerHit(int damage, int combo, bool air, Vector2 origin, Collider2D playerAttack) {
            bool chest = WeakOpen && chestWeakPoint && playerAttack && chestWeakPoint.Distance(playerAttack).isOverlapped;
            bool heavy = air || combo >= 3;
            TakeDamage(damage, heavy ? 100f : combo == 2 ? 50f : 25f, origin, chest, heavy);
        }
        public int HP {get;private set;}
        public int MaxHP=>config!=null?config.maxHP:0;
        public float Ratio=> MaxHP>0?(float)HP/MaxHP:0;
        public bool Red {get;private set;}
        public bool Transitioning {get;private set;}
        public bool Dead=>HP<=0;
        public bool Invincible, Defending, WeakOpen, Stunned;
        public bool EncounterActive {get;set;}
        TaotieConfig config; TaotieMovement movement;
        public event Action Changed, EnrageRequested, Died;
        public event Action<int,float,bool> Damaged; // accepted HP loss, poise, heavy
        public void Initialize(TaotieConfig c,TaotieMovement m) { config=c; movement=m; ResetHealth(); }
        public void ResetHealth() {
            HP=config.maxHP; Red=Transitioning=Invincible=Defending=WeakOpen=Stunned=EncounterActive=false;
            Changed?.Invoke();
        }
        // Pass attack origin, poise damage and whether the chest hurtbox was actually hit.
        public int TakeDamage(int amount,float poise,Vector2 origin,bool chest=false,bool heavy=false) {
            if(config==null || !EncounterActive || Dead || Transitioning || Invincible || amount<=0) return 0;
            bool front=(origin.x-transform.position.x)*movement.Facing>=0;
            float reduction=Red?config.armorRed:config.armorBase;
            float raw=amount*(1-reduction);
            if(Defending && front) raw*=1-config.defenseReduction;
            if(Stunned || (chest && WeakOpen)) raw*=config.weakBonus;
            int old=HP;
            HP=Mathf.Max(0,HP-Mathf.Max(1,Mathf.FloorToInt(raw+.5f)));
            bool rage=!Red && HP<=config.Threshold;
            if(rage) { HP=config.Threshold; Transitioning=true; }
            int actual=old-HP;
            Changed?.Invoke();
            if(rage) EnrageRequested?.Invoke();
            else if(Dead) Died?.Invoke();
            else Damaged?.Invoke(actual,Mathf.Max(0,poise),heavy);
            return actual;
        }
        public bool CommitEnrage() {
            if(!Transitioning || Red || Dead) return false;
            Red=true; Transitioning=false; Changed?.Invoke(); return true;
        }
        public int Heal(int amount) {
            if(Dead || Transitioning || amount<=0) return 0;
            int old=HP; HP=Mathf.Min(MaxHP,HP+amount); Changed?.Invoke(); return HP-old;
        }
    }
}
