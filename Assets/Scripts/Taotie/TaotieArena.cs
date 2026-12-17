using UnityEngine;
using UnityEngine.Events;
namespace TaotieBoss {
    [RequireComponent(typeof(Collider2D))]
    public class TaotieArena : MonoBehaviour {
        [SerializeField] TaotieAI boss;
        [SerializeField] LayerMask playerMask;
        [SerializeField] GameObject[] gates;
        [SerializeField] UnityEvent onStart,onWin;
        bool started,won;
        void OnEnable(){if(boss)boss.Defeated+=OnDefeated;}
        void OnDisable(){if(boss)boss.Defeated-=OnDefeated;}
        void OnTriggerEnter2D(Collider2D other){
            if(started||!boss||(playerMask.value&(1<<other.gameObject.layer))==0)return;
            started=true;won=false;SetGates(true);boss.Activate();onStart?.Invoke();
        }
        void OnDefeated(){
            if(won)return;won=true;SetGates(false);onWin?.Invoke();
        }
        void SetGates(bool closed){if(gates==null)return;foreach(var gate in gates)if(gate)gate.SetActive(closed);}
        public void ResetArena(){started=won=false;SetGates(false);if(boss)boss.ResetEncounter();}
    }
}
