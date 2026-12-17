using UnityEngine;
namespace TaotieBoss {
    public class TaotiePoise : MonoBehaviour {
        TaotieConfig config; TaotieHealth health;
        float lastHit, immuneUntil;
        public float Value {get;private set;}
        public float Limit=>config==null?1:health.Red?config.poiseRed:config.poiseBase;
        public void Initialize(TaotieConfig c,TaotieHealth h) {config=c; health=h; ResetPoise();}
        public void ResetPoise(){Value=0;lastHit=Time.time;immuneUntil=0;}
        public bool Add(float amount) {
            if(Time.time<immuneUntil || health.Stunned || amount<=0) return false;
            lastHit=Time.time; Value+=amount;
            if(Value<Limit) return false;
            Value=0; return true;
        }
        public void Recover(){Value=0;immuneUntil=Time.time+config.poiseImmunity;}
        void Update(){
            if(config!=null && Time.time-lastHit>config.poiseDelay)
                Value=Mathf.Max(0,Value-config.poiseDecay*Time.deltaTime);
        }
    }
}
