using System.Collections.Generic;
using UnityEngine;
namespace TaotieBoss {
    public class TaotieAdaptiveAI : MonoBehaviour {
        struct Sample { public float time; public TaotiePlayerAction type; }
        struct Outcome { public float time; public TaotieAction action; public bool hit; }
        struct PositionSample { public float time,distance; public bool behind,retreat; }
        readonly List<Sample> actions=new List<Sample>();
        readonly List<Outcome> outcomes=new List<Outcome>();
        readonly List<PositionSample> positions=new List<PositionSample>();
        [SerializeField] float window=15f;
        [Header("Phản ứng khi bị đánh liên tiếp")]
        [SerializeField, Min(2)] int pressureHits = 3;
        [SerializeField, Min(.1f)] float pressureWindow = 2.5f;
        readonly Queue<float> recentHits = new Queue<float>();

        // Chỉ ghi các đòn trúng thật. Vung hụt vẫn là quan sát lối chơi, không tính là trúng.
        public void RecordDamage() {
            recentHits.Enqueue(Time.time);
            while (recentHits.Count > Mathf.Max(2, pressureHits)) recentHits.Dequeue();
        }

        public bool UnderPressure {
            get {
                float cutoff = Time.time - pressureWindow;
                while (recentHits.Count > 0 && recentHits.Peek() < cutoff) recentHits.Dequeue();
                return recentHits.Count >= Mathf.Max(2, pressureHits);
            }
        }

        public void ClearPressure() => recentHits.Clear();

        float previousDistance, nextSample;
        public float AverageDistance {get;private set;}
        public float BehindRatio {get;private set;}
        public float RetreatRatio {get;private set;}
        public void Observe(TaotiePlayerAction type)=>actions.Add(new Sample{time=Time.time,type=type});
        public void Record(TaotieAction action,bool hit)=>outcomes.Add(new Outcome{time=Time.time,action=action,hit=hit});
        public void SamplePosition(float distance,bool behind){
            if(Time.time<nextSample)return;
            nextSample=Time.time+.25f;
            positions.Add(new PositionSample{time=Time.time,distance=distance,behind=behind,
                retreat=positions.Count>0 && distance>previousDistance+.2f});
            previousDistance=distance;Trim();
            float sum=0;int back=0,retreat=0;
            foreach(var p in positions){sum+=p.distance;if(p.behind)back++;if(p.retreat)retreat++;}
            AverageDistance=sum/positions.Count;BehindRatio=(float)back/positions.Count;RetreatRatio=(float)retreat/positions.Count;
        }
        void Trim(){
            float cutoff=Time.time-window;
            actions.RemoveAll(x=>x.time<cutoff);outcomes.RemoveAll(x=>x.time<cutoff);positions.RemoveAll(x=>x.time<cutoff);
        }
        public int Count(TaotiePlayerAction a){Trim();return actions.FindAll(x=>x.type==a).Count;}
        public float Adjustment(TaotieAction a){
            Trim();int melee=Count(TaotiePlayerAction.Melee),ranged=Count(TaotiePlayerAction.Ranged);
            int jumps=Count(TaotiePlayerAction.Jump), dodges=Count(TaotiePlayerAction.Dodge);
            float bonus=0;
            switch(a){
                case TaotieAction.Defense: bonus+=melee*4;break;
                case TaotieAction.Claw:bonus+=jumps*2;break;
                case TaotieAction.Shockwave:bonus+=melee*2-jumps*4;break;
                case TaotieAction.Dash:bonus+=ranged*3+(AverageDistance>5?8:0);break;
                case TaotieAction.Devour:bonus+=RetreatRatio*30;break;
                case TaotieAction.Heal:bonus+=melee+ranged<3?10:0;break;
            }
            // Dùng thêm thói quen đã lưu từ màn trước, vẫn giới hạn tổng điều chỉnh ở ±30.
            if (MonsterLearningDirector.PrefersAerial) {
                if (a == TaotieAction.Claw) bonus += 10;
                if (a == TaotieAction.Shockwave) bonus -= 12;
            }
            if (a == TaotieAction.Defense && MonsterLearningDirector.PrefersHeavyCombo) bonus += 12;
            int hits=0,total=0;
            foreach(var o in outcomes)if(o.action==a){total++;if(o.hit)hits++;}
            if(total>=3)bonus+=((float)hits/total-.5f)*24;
            if(dodges>=4 && total>=2 && hits==0)bonus-=8;
            return Mathf.Clamp(bonus,-30,30);
        }
        public void ResetObservations(){ClearPressure();actions.Clear();outcomes.Clear();positions.Clear();AverageDistance=BehindRatio=RetreatRatio=previousDistance=0;nextSample=0;}
    }
}
