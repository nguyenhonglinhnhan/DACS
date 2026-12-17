using UnityEngine;

public class DengsheActionBehaviour : StateMachineBehaviour
{
    public int actionId;
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    { if (layerIndex == 0) { var b = animator.GetComponent<DengsheAnimatorBridge>(); if (b) b.OnActionEnter(actionId); } }
    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    { if (layerIndex == 0) { var b = animator.GetComponent<DengsheAnimatorBridge>(); if (b) b.OnActionExit(actionId); } }
}
