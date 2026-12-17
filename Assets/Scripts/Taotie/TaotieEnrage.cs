using UnityEngine;
namespace TaotieBoss {
    public class TaotieEnrage : MonoBehaviour {
        [SerializeField] Animator animator;
        [SerializeField] RuntimeAnimatorController baseController;
        [SerializeField] AnimatorOverrideController redController;
        public Animator Animator=>animator;
        public bool Valid=>animator && baseController && redController;
        public void SetBase(){
            animator.runtimeAnimatorController=baseController;
            animator.Rebind();
            animator.SetBool("IsEnraged",false);
            animator.SetBool("IsDead",false);
        }
        public void ApplyRed(){
            // Override derived from the same base graph, 20 clip overrides.
            animator.runtimeAnimatorController=redController;
            animator.SetBool("IsEnraged",true);
        }
    }
}
