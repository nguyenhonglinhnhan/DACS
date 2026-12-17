using System;
using UnityEngine;
public sealed class AbyssHoundAI : MonoBehaviour {
    public HoundState Choose(float distance,bool grounded,bool safe,AbyssHoundStats s,AbyssHoundAdaptiveAI adapt,Func<HoundState,bool> ready){
        HoundState best=HoundState.Run; float score=0;
        void Consider(HoundState state,float value){if(!ready(state))return;float weight=value*(adapt?adapt.Weight(state):1)*UnityEngine.Random.Range(.85f,1.15f);if(weight>score){score=weight;best=state;}}
        if(!grounded)return best;
        if(distance<=s.biteRange)Consider(HoundState.BiteAttack,1.0f);
        if(distance<=s.clawRange)Consider(HoundState.ClawAttack,.92f);
        if(safe&&distance>=2&&distance<=s.pounceRange)Consider(HoundState.PounceAttack,1.05f);
        if(safe&&distance>=3.5f&&distance<=s.dashRange)Consider(HoundState.BloodRush,1.1f);
        // Solo intimidation: rare cosmetic action; never calls or buffs others.
        if(distance>=2f&&distance<=Mathf.Min(5f,s.detectRange)&&UnityEngine.Random.value<.12f)Consider(HoundState.Howl,.65f);
        // Dodge is a limited probabilistic reaction, not knowledge of future inputs.
        if(distance<2.3f&&UnityEngine.Random.value<.18f)Consider(HoundState.Dodge,1.2f);
        return best;
    }
}
