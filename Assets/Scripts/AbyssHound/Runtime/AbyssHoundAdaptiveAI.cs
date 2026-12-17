using UnityEngine;
public sealed class AbyssHoundAdaptiveAI : MonoBehaviour {
    public bool adaptive=true;
    [Range(0,.35f)] public float maxBias=.35f;
    public float Weight(HoundState state){var p=PlayerBehaviorProfile.Instance;if(!adaptive||!p||p.Samples<20)return 1;
        float rate=0;switch(state){case HoundState.Dodge:rate=p.Rate(PlayerAction.Melee);break;case HoundState.BloodRush:rate=p.Rate(PlayerAction.Ranged)+p.Rate(PlayerAction.Retreat);break;case HoundState.PounceAttack:rate=p.Rate(PlayerAction.Jump);break;case HoundState.ClawAttack:rate=p.Rate(PlayerAction.Dodge);break;default:return 1;}
        return 1+maxBias*Mathf.Clamp01(rate); }
}
