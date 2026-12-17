using UnityEngine;

/// <summary>Animation Event relay nằm cùng GameObject với Animator của Visual.</summary>
public sealed class KunPengAnimationEvents : MonoBehaviour
{
    private KunPengAI ai;

    private void Awake() => ai = GetComponentInParent<KunPengAI>();

    public void AnimationHit()
    {
        if (ai) ai.AnimationHit();
    }
}
